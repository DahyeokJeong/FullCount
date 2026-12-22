// Internal Worker module. Only trusted server code supplies the IP, action and guest UID.
const encoder = new TextEncoder();
async function tag(secret, ...parts) {
  if (!secret || secret.length < 32) throw Error("Missing OTP secret");
  const key = await crypto.subtle.importKey("raw", encoder.encode(secret),
    {name:"HMAC",hash:"SHA-256"}, false, ["sign"]);
  const signature = await crypto.subtle.sign("HMAC", key, encoder.encode(JSON.stringify(parts)));
  return Array.from(new Uint8Array(signature), b => b.toString(16).padStart(2,"0")).join("");
}

function sixDigits() {
  let n;
  do { n = crypto.getRandomValues(new Uint32Array(1))[0]; } while (n >= 4294000000);
  return String(n % 1000000).padStart(6,"0");
}

function normalize(value) {
  if (typeof value !== "string") throw Error("Invalid email");
  const email = value.trim().toLowerCase();
  if (email.length > 254 || !/^[a-z0-9_%+-]+(?:\.[a-z0-9_%+-]+)*@[a-z0-9.-]+\.[a-z]{2,63}$/.test(email))
    throw Error("Invalid email");
  const [local,domain] = email.split("@");
  if (local.length > 64 || domain.split(".").some(part =>
    !part || part.length > 63 || part.startsWith("-") || part.endsWith("-"))) throw Error("Invalid email");
  return email;
}

async function reserve(db, name, now, window, limit) {
  const slot = Math.floor(now / window);
  return db.prepare(`INSERT INTO quotas VALUES (?,1,?)
    ON CONFLICT(bucket) DO UPDATE SET used=used+1 WHERE used < ?
    RETURNING used`).bind(name + ":" + slot, (slot+1)*window, limit).first();
}

export async function issue(env, {email, ip, guestUid = ""}, send, now = Math.floor(Date.now()/1000)) {
  if (!ip) throw Error("Missing client address");
  email = normalize(email);
  const {DB:db, OTP_SECRET:secret} = env;
  const address = await tag(secret,"email",email);
  const network = await tag(secret,"ip",ip);
  if (!await reserve(db,network,now,3600,20)) return null;
  const id = crypto.randomUUID(), code = sixDigits();
  const proof = await tag(secret,"otp",address,id,guestUid,code);
  const accepted = await db.prepare(`INSERT INTO quotas VALUES (?,1,?)
    ON CONFLICT(bucket) DO UPDATE SET expires=excluded.expires WHERE quotas.expires<=?
    RETURNING used`).bind("cool:"+address,now+60,now).first();
  if (!accepted) return null;
  try {
    if (!await reserve(db,address,now,3600,5) || !await reserve(db,"all",now,86400,90))
      return null;
    await send(email,code);
    await db.prepare(`INSERT INTO challenges VALUES (?,?,?,?,5)
      ON CONFLICT(address) DO UPDATE SET request_id=excluded.request_id, proof=excluded.proof,
        issued=excluded.issued, remaining=5 WHERE challenges.issued<excluded.issued`)
      .bind(address,id,proof,now).run();
    return id;
  } finally {
    await db.prepare("DELETE FROM challenges WHERE issued <= ?").bind(now-300).run();
    await db.prepare("DELETE FROM quotas WHERE expires <= ?").bind(now).run();
  }
}

export async function consume(env,{email,id,code,guestUid = ""},now = Math.floor(Date.now()/1000)) {
  if (typeof code !== "string" || !/^[0-9]{6}$/.test(code) || typeof id !== "string" || id.length !== 36) return false;
  const address = await tag(env.OTP_SECRET,"email",normalize(email));
  const proof = await tag(env.OTP_SECRET,"otp",address,id,guestUid,code);
  // A single conditional write consumes the challenge or charges one failed attempt.
  const row = await env.DB.prepare(`UPDATE challenges SET
    remaining=CASE WHEN proof=? THEN 0 ELSE remaining-1 END
    WHERE address=? AND request_id=? AND issued>? AND remaining>0
    RETURNING proof=? AS valid`).bind(proof,address,id,now-300,proof).first();
  return row?.valid === 1;
}

export async function sendGoogle(env,email,code,mark=(_stage)=>{}) {
  const {MAIL_URL:url, MAIL_SECRET:secret}=env;
  if (!/^https:\/\/script\.google\.com\/macros\/s\/[\w-]+\/exec$/.test(url) ||
      typeof secret !== "string" || secret.length < 32) throw Error("Mail configuration missing");
  // ContentService redirects to a read-only result. Never forward the POST body.
  mark("mail_post");
  let res=await fetch(url,{method:"POST",redirect:"manual",
    headers:{"content-type":"application/json"},body:JSON.stringify({secret,email,code})});
  for (let hop=0; [301,302,303,307,308].includes(res.status); hop++) {
    mark("mail_redirect");
    const next=res.headers.get("location");
    if (hop>=4 || !next || !/^https:\/\/(?:script\.googleusercontent\.com|script\.google\.com)\//.test(next)) {
      console.warn("mail_redirect",next?.startsWith("https://accounts.google.com/")?"login":"unexpected");
      throw Error("Unexpected redirect");
    }
    mark("mail_result");
    await res.body?.cancel();
    res=await fetch(next,{method:"GET",redirect:"manual"});
  }
  mark("mail_response");
  const body=(await res.text()).trim();
  if (!res.ok || body !== "OK") {
    console.warn("mail_response",res.status,body==="ERROR"?"script_rejected":"unexpected");
    throw Error("Mail delivery request failed");
  }
}

const project="fullcount-5fabf";
const b64=bytes=>btoa(String.fromCharCode(...bytes)).replace(/=/g,"").replace(/\+/g,"-").replace(/\//g,"_");
async function firebaseLogin(env,email,mark) {
  mark("firebase_config");
  const sa=JSON.parse(env.FIREBASE_SERVICE_ACCOUNT);
  if (sa.project_id!==project || !sa.client_email?.endsWith("@"+project+".iam.gserviceaccount.com"))
    throw Error("Wrong project");
  mark("firebase_key");
  const der=atob(sa.private_key.replace(/-----[^-]+-----|\s/g,""));
  const key=await crypto.subtle.importKey("pkcs8",Uint8Array.from(der,c=>c.charCodeAt(0)),
    {name:"RSASSA-PKCS1-v1_5",hash:"SHA-256"},false,["sign"]);
  const now=Math.floor(Date.now()/1000);
  async function sign(payload) {
    const encode=value=>b64(encoder.encode(JSON.stringify(value)));
    const content=encode({alg:"RS256",typ:"JWT"})+"."+encode({iss:sa.client_email,iat:now,exp:now+300,...payload});
    return content+"."+b64(new Uint8Array(await crypto.subtle.sign("RSASSA-PKCS1-v1_5",key,encoder.encode(content))));
  }
  const oauth="https://oauth2.googleapis.com/token";
  const assertion=await sign({aud:oauth,scope:"https://www.googleapis.com/auth/identitytoolkit"});
  mark("firebase_oauth");
  const response=await fetch(oauth,{method:"POST",redirect:"manual",headers:{"content-type":"application/x-www-form-urlencoded"},body:new URLSearchParams({
    grant_type:"urn:ietf:params:oauth:grant-type:jwt-bearer",assertion}).toString()});
  mark("firebase_oauth_"+response.status);
  const token=(await response.json()).access_token;
  if (!response.ok || !token) throw Error("OAuth failed");
  async function accounts(suffix,data) {
    const step=suffix ? "firebase_lookup" : "firebase_create";
    mark(step);
    const res=await fetch("https://identitytoolkit.googleapis.com/v1/projects/"+project+"/accounts"+suffix,{
      method:"POST",redirect:"manual",headers:{authorization:"Bearer "+token,"content-type":"application/json"},
      body:JSON.stringify(data)});
    mark(step+"_"+res.status);
    if (!res.ok) throw Error("Account request failed");
    return res.json();
  }
  const lookup=async()=> (await accounts(":lookup",{email:[email]})).users?.[0];
  let user=await lookup();
  if (!user) {
    await accounts("",{email,emailVerified:true});
    user=await lookup();
  }
  if (!user?.localId || user.disabled || user.emailVerified!==true || user.email?.toLowerCase()!==email)
    return null;
  mark("firebase_sign");
  return sign({sub:sa.client_email,uid:user.localId,
    aud:"https://identitytoolkit.googleapis.com/google.identity.identitytoolkit.v1.IdentityToolkit"});
}

// Issue and redeem against the same normalized single-recipient address.
export default {
  async fetch(request,env) {
    let stage="configuration";
    const reply=(data,status=200)=>Response.json(data,{status,headers:{"Cache-Control":"no-store"}});
    const path=new URL(request.url).pathname;
    try {
      if (request.method==="GET" && (path==="/" || path==="/health")) {
        if (!env.DB || !(env.OTP_SECRET?.length>=32) || !(env.MAIL_SECRET?.length>=32) ||
            env.OTP_SECRET===env.MAIL_SECRET || !/^https:\/\/script\.google\.com\/macros\/s\/[\w-]+\/exec$/.test(env.MAIL_URL))
          return reply({error:"configuration"},503);
        await env.DB.prepare("SELECT request_id,proof,issued,remaining FROM challenges WHERE address=? LIMIT 0").bind("").run();
        await env.DB.prepare("SELECT used,expires FROM quotas WHERE bucket=? LIMIT 0").bind("").run();
        return reply({status:"ready",revision:6,firebaseConfigured:!!env.FIREBASE_SERVICE_ACCOUNT});
      }
      if (!["/otp/request","/otp/verify"].includes(path) || request.method!=="POST")
        return reply({error:"unavailable"},404);
      const ip=request.headers.get("CF-Connecting-IP");
      const size=Number(request.headers.get("Content-Length"));
      if (!ip || !(size>0 && size<=1024) || !request.headers.get("Content-Type")?.startsWith("application/json"))
        return reply({error:"invalid"},400);
      const data=await request.json().catch(()=>null);
      let email;
      try { email=normalize(data?.email); }
      catch { return reply({error:"invalid"},400); }
      if (!env.FIREBASE_SERVICE_ACCOUNT) return reply({error:"setup"},503);
      if (path==="/otp/verify") {
        stage="verify";
        if (!await consume(env,{email,id:data.id,code:data.code})) return reply({error:"invalid_code"},400);
        stage="firebase";
        const token=await firebaseLogin(env,email,value=>{stage=value;});
        return token ? reply({token}) : reply({error:"account_blocked"},403);
      }
      stage="quota";
      const id=await issue(env,{email,ip},async(email,code)=>{
        stage="mail";
        await sendGoogle(env,email,code,value=>{stage=value;});
        stage="save";
      });
      return id ? reply({id}) : reply({error:"limited"},429);
    } catch {
      console.error("worker_failure",stage);
      if (stage.startsWith("firebase")) return reply({error:"login_failed"},503);
      return reply({error:"service_error",stage},503);
    }
  }
};


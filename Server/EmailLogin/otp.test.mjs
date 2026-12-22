import {DatabaseSync} from "node:sqlite";
import {readFileSync} from "node:fs";
import assert from "node:assert/strict";
import test from "node:test";
import worker,{issue,consume,sendGoogle} from "./otp.mjs";
import vm from "node:vm";

test("Google relay checks secret, single recipient and quota",async t=>{
  const env={MAIL_URL:"https://script.google.com/macros/s/test/exec",MAIL_SECRET:"x".repeat(32)};
  const sent=[];
  const relay=vm.runInNewContext(readFileSync(new URL("./Code.gs",import.meta.url),"utf8")+"\ndoPost",{
    PropertiesService:{getScriptProperties:()=>({getProperty:()=>env.MAIL_SECRET})},
    ContentService:{createTextOutput:x=>x},
    MailApp:{getRemainingDailyQuota:()=>1-sent.length,sendEmail:m=>sent.push(m)}
  });
  let result;
  t.mock.method(globalThis,"fetch",async(url,options)=>{
    if(url!==env.MAIL_URL){
      assert.equal(options.body,undefined);
      assert.equal(options.method,"GET");
      if(url.endsWith("/test")) return Response.redirect("https://script.googleusercontent.com/result",303);
      return new Response(result);
    }
    result=relay({postData:{contents:options.body}});
    return Response.redirect("https://script.googleusercontent.com/test",302);
  });
  const email="test@example.com";
  await assert.rejects(sendGoogle({...env,MAIL_SECRET:"y".repeat(32)},email,"123456"));
  await assert.rejects(sendGoogle(env,email+","+email,"123456"));
  await sendGoogle(env,email,"012345");
  assert.match(sent[0].body,/012345/);
  await assert.rejects(sendGoogle(env,email,"123456"));
  assert.equal(sent.length,1);
});

function fixture() {
  const db = new DatabaseSync(":memory:");
  db.exec(readFileSync(new URL("./migrations/0001_email.sql",import.meta.url),"utf8"));
  const env = {OTP_SECRET:crypto.randomUUID(),DB:{prepare(sql) {
    const stmt = db.prepare(sql);
    return {bind:(...args)=>({first:()=>stmt.get(...args),run:()=>stmt.run(...args)})};
  }}};
  const email = "test@example.com";
  async function request(now,guestUid="",to=email) {
    let code;
    const id = await issue(env,{email:to,ip:"192.0.2.1",guestUid},async (_,c)=>{code=c;},now);
    return id ? {email:to,id,code,guestUid} : null;
  }
  return {env,request,check:(data,t)=>consume(env,data,t)};
}

test("failed delivery preserves previous challenge",async()=>{
  const {env,request,check}=fixture(),a=await request(0);
  await assert.rejects(issue(env,{email:a.email,ip:"192.0.2.1"},async()=>{throw Error()},61));
  assert.equal(await check(a,62),true);
});

test("public delivery works without TEST_EMAIL and ignores stale restrictions",async t=>{
  const {env}=fixture(), url="https://example.org/";
  const health=()=>worker.fetch(new Request(url),env);
  assert.equal((await health()).status,503);
  Object.assign(env,{MAIL_SECRET:crypto.randomUUID(),MAIL_URL:"https://script.google.com/macros/s/test/exec"});
  assert.equal((await (await health()).json()).revision,6);
  const post=email=>worker.fetch(new Request(url+"otp/request",{method:"POST",body:JSON.stringify({email}),
    headers:{"Content-Type":"application/json","Content-Length":"28","CF-Connecting-IP":"192.0.2.1"}}),env);
  const email="test@example.com";
  assert.equal((await post(email)).status,503);
  env.FIREBASE_SERVICE_ACCOUNT="mock";
  for(const bad of [null,[email],email+","+email,"a@-bad.com","x@y..com","a..b@test.com","x@y.com\r\nBcc:a@b.com"])
    assert.equal((await post(bad)).status,400);
  const sent=[];
  t.mock.method(globalThis,"fetch",async(_,opts)=>{sent.push(JSON.parse(opts.body));return new Response("OK")});
  const {id}=await (await post(email)).json();
  env.TEST_EMAIL=email;
  const other="other+game@example.com";
  const second=await (await post("  OTHER+game@Example.com ")).json();
  assert.deepEqual(sent.map(m=>m.email),[email,other]);
  assert.equal(await consume(env,{email:other,id,code:sent[0].code}),false);
  assert.equal(await consume(env,{email,id,code:sent[0].code}),true);
  assert.equal(await consume(env,{email:other,id:second.id,code:sent[1].code}),true);
  assert.equal((await post(email.toUpperCase())).status,429);
});

test("one winner for concurrent redemptions",async()=>{
  const {request,check}=fixture(), a=await request(0);
  assert.match(a.code,/^[0-9]{6}$/);
  assert.equal((await Promise.all([check(a,1),check(a,1)])).filter(Boolean).length,1);
});
test("expires after five minutes",async()=>{
  const {request,check}=fixture();
  assert.equal(await check(await request(0),300),false);
});
test("resend cooldown and replacement",async()=>{
  const {request,check}=fixture(), a=await request(0);
  assert.equal(await request(59),null);
  const b=await request(60);
  assert.equal(await check(a,61),false);
  assert.equal(await check(b,62),true);
});
test("five wrong attempts lock the code",async()=>{
  const {request,check}=fixture(), a=await request(0);
  for(let i=0;i<5;i++) assert.equal(await check({...a,code:a.code==="000000"?"111111":"000000"},1),false);
  assert.equal(await check(a,2),false);
});
test("binding to guest UID and address",async()=>{
  const {request,check}=fixture(), a=await request(0,"guest-a");
  assert.equal(await check({...a,guestUid:"guest-b"},1),false);
  assert.equal(await check({...a,email:"other@example.com"},1),false);
  assert.equal(await check(a,2),true);
});
test("hourly email and IP quotas",async()=>{
  const {request}=fixture();
  for(let i=0;i<5;i++) assert.ok(await request(i*60));
  assert.equal(await request(300),null);
  for(let i=0;i<14;i++) assert.ok(await request(301,"",i+"@example.com"));
  assert.equal(await request(302,"","more@example.com"),null);
});

test("report failure stage without returning Google response or recipient",async t=>{
  const {env}=fixture();
  Object.assign(env,{MAIL_SECRET:crypto.randomUUID(),MAIL_URL:"https://script.google.com/macros/s/test/exec",FIREBASE_SERVICE_ACCOUNT:"mock"});
  t.mock.method(globalThis,"fetch",async()=>new Response("private failure"));
  const body=JSON.stringify({email:"test@example.com"});
  const response=await worker.fetch(new Request("https://example.org/otp/request",{method:"POST",body,
    headers:{"Content-Type":"application/json","Content-Length":String(body.length),"CF-Connecting-IP":"192.0.2.1"}}),env);
  assert.equal(response.status,503);
  assert.deepEqual(await response.json(),{error:"service_error",stage:"mail_response"});
});

test("Firebase OTP redemption preserves verified UID, creates once and rejects unsafe accounts",async t=>{
  const keys=await crypto.subtle.generateKey({name:"RSASSA-PKCS1-v1_5",modulusLength:2048,publicExponent:new Uint8Array([1,0,1]),hash:"SHA-256"},true,["sign","verify"]);
  const project_id="fullcount-5fabf",email="test@example.com";
  const private_key=Buffer.from(await crypto.subtle.exportKey("pkcs8",keys.privateKey)).toString("base64");
  const sa={project_id,client_email:"test@"+project_id+".iam.gserviceaccount.com",private_key};
  let user,creates=0,failLookup=false;
  const logs=[];
  t.mock.method(console,"error",(...args)=>logs.push(args));
  t.mock.method(globalThis,"fetch",async(url,options)=>{
    if(url==="https://oauth2.googleapis.com/token")return Response.json({access_token:"test"});
    assert.equal(options.headers.authorization,"Bearer test");
    if(failLookup)return Response.json({error:"private detail"},{status:403});
    if(url.endsWith(":lookup")){
      assert.deepEqual(JSON.parse(options.body).email,[email]);
      return Response.json({users:user?[user]:[]});
    }
    assert.ok(url.endsWith("/accounts"));
    creates++;
    user={...JSON.parse(options.body),localId:"new"};
    return Response.json(user);
  });
  for(const mode of ["new","existing","disabled","unverified","lookupFailure"]){
    failLookup=mode==="lookupFailure";
    const {env,request}=fixture();
    env.TEST_EMAIL="old-recipient@example.com";
    env.FIREBASE_SERVICE_ACCOUNT=JSON.stringify(sa);
    if(mode!=="new")user={localId:"existing",email,emailVerified:mode!=="unverified",disabled:mode==="disabled"};
    const a=await request(Math.floor(Date.now()/1000));
    const body=JSON.stringify({...a,uid:"untrusted"});
    const post=(body=JSON.stringify({...a,uid:"untrusted"}))=>worker.fetch(new Request("https://example.org/otp/verify",{method:"POST",body,
      headers:{"Content-Type":"application/json","Content-Length":String(body.length),"CF-Connecting-IP":"192.0.2.1"}}),env);
    assert.equal((await post(JSON.stringify({...a,email:"other@example.com"}))).status,400);
    const res=await post(body);
    if(mode==="new"||mode==="existing"){
      const {token}=await res.json();
      const [h,p,s]=token.split(".");
      assert.equal(JSON.parse(Buffer.from(p,"base64url")).uid,mode);
      assert.ok(await crypto.subtle.verify("RSASSA-PKCS1-v1_5",keys.publicKey,Buffer.from(s,"base64url"),Buffer.from(h+"."+p)));
    } else if(failLookup){
      assert.equal(res.status,503);
      assert.deepEqual(await res.json(),{error:"login_failed"});
      assert.deepEqual(logs,[["worker_failure","firebase_lookup_403"]]);
    } else assert.equal(res.status,403);
    assert.equal((await post()).status,400);
  }
  assert.equal(creates,1);
});

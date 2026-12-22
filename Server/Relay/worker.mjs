import {createRemoteJWKSet, jwtVerify} from "jose";
import {Room} from "./room.mjs";
export {Room};

const project = "fullcount-5fabf";
const keys = createRemoteJWKSet(new URL("https://www.googleapis.com/service_accounts/v1/jwk/securetoken@system.gserviceaccount.com"));
const alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
function invite() {
  return Array.from(crypto.getRandomValues(new Uint8Array(8)), n => alphabet[n & 31]).join("");
}
export default {
  async fetch(req, env) {
    const path = new URL(req.url).pathname;
    if (path === "/health") return Response.json({service:"fullcount-relay",version:1});
    if (req.headers.get("Upgrade")?.toLowerCase() !== "websocket") return new Response(null,{status:426});
    const host = path === "/v1/host";
    if (!host && !/^\/v1\/join\/[A-HJ-NP-Z2-9]{8}$/.test(path)) return new Response(null,{status:404});
    if (!(await env.LIMIT.limit({key:req.headers.get("CF-Connecting-IP") || "local"})).success)
      return new Response(null,{status:429});
    let uid;
    try {
      const token = req.headers.get("Authorization")?.match(/^Bearer (\S+)$/)?.[1];
      const {payload} = await jwtVerify(token,keys,{algorithms:["RS256"], audience:project,
        issuer:"https://securetoken.google.com/"+project, requiredClaims:["exp","iat","sub","auth_time"]});
      const now = Date.now()/1000;
      if (!payload.sub || payload.sub.length>128 || payload.iat>now+30 || payload.auth_time>now+30)
        throw new Error();
      uid=payload.sub;
    } catch { return new Response(null,{status:401}); }
    const code = host ? invite() : path.slice(-8);
    return env.ROOMS.get(env.ROOMS.idFromName(code)).fetch("https://internal/"+code,{
      headers:{Upgrade:"websocket",role:host?"host":"guest",uid}
    });
  }
};

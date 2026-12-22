// Each invite maps to one room. No tokens, gameplay frames or player profiles are persisted.
export class Room {
  constructor(ctx) { this.ctx=ctx; this.rates=new Map(); }
  socket(role) { return this.ctx.getWebSockets(role).find(s=>s.readyState===1); }
  async fetch(req) {
    const role=req.headers.get("role"), uid=req.headers.get("uid");
    const host=this.socket("host");
    if(role==="host") {
      if(host || this.socket("guest")) return new Response(null,{status:409});
      await this.ctx.storage.setAlarm(Date.now()+90*60000);
    } else {
      if(!host) return new Response(null,{status:404});
      if(this.socket("guest") || host.deserializeAttachment().uid===uid) return new Response(null,{status:409});
    }
    const [client,server]=Object.values(new WebSocketPair());
    this.ctx.acceptWebSocket(server,[role]);
    server.serializeAttachment({role,uid});
    if(host) host.send("JOIN");
    server.send(role==="host" ? "CODE "+new URL(req.url).pathname.slice(1) : "READY");
    return new Response(null,{status:101,webSocket:client});
  }
  webSocketMessage(ws,data) {
    const {role}=ws.deserializeAttachment();
    const second=Math.floor(Date.now()/1000);
    let rate=this.rates.get(role);
    if(rate?.second!==second) this.rates.set(role,rate={second,count:0});
    if(typeof data==="string" || data.byteLength<2 || data.byteLength>16385 || ++rate.count>180) {
      ws.close(1008,"Invalid frame"); return;
    }
    const peer=this.socket(role==="host"?"guest":"host");
    if(peer) peer.send(data);
  }
  webSocketClose(ws) {
    const {role}=ws.deserializeAttachment();
    if(role==="host") this.socket("guest")?.close(1000,"Host left");
    else this.socket("host")?.close(1000,"Guest left");
  }
  webSocketError(ws) { this.webSocketClose(ws); }
  alarm() { for(const s of this.ctx.getWebSockets()) s.close(1000,"Time limit"); }
}

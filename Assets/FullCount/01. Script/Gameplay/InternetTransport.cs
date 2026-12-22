using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Mirror;
using UnityEngine;

namespace FullCount
{
    // One remote peer. Mirror's host client continues to use its local connection.
    public sealed class InternetTransport : Transport
    {
        const string Endpoint = "wss://fullcount-relay.noru2914.workers.dev/v1/";
        const int Max = 16384;
        sealed class Link
        {
            public readonly ClientWebSocket socket = new ClientWebSocket();
            public readonly CancellationTokenSource stop = new CancellationTokenSource();
            public readonly ConcurrentQueue<byte[]> outgoing = new ConcurrentQueue<byte[]>();
            public readonly SemaphoreSlim ready = new SemaphoreSlim(0);
            public readonly ConcurrentQueue<Action> events = new ConcurrentQueue<Action>();
            public bool host, paired;
            public float deadline;
        }
        Link link;
        public string Code { get; private set; }
        public static bool IsCode(string text) => text != null && text.Length == 8 &&
            System.Text.RegularExpressions.Regex.IsMatch(text,"^[A-HJ-NP-Z2-9]{8}$");
        public override bool Available() => Application.platform != RuntimePlatform.WebGLPlayer;
        public override bool ClientConnected() => link != null && !link.host && link.paired;
        public override bool ServerActive() => link != null && link.host;
        public override Uri ServerUri() => new Uri(Endpoint+"host");
        public override string ServerGetClientAddress(int id) => "relay";
        public override int GetMaxPacketSize(int channelId=0) => Max;
        public override int GetBatchThreshold(int channelId=0) => 1200;
        public override void ServerStart() => StartLink(true,"");
        public override void ClientConnect(string address) => StartLink(false,address);
        public override void ServerStop() => Shutdown();
        public override void ServerDisconnect(int id) { if(ServerActive() && link.paired) End(link); }
        public override void ClientDisconnect()
        {
            if(link==null || link.host) return;
            Shutdown();
            OnClientDisconnected?.Invoke();
        }
        public override void Shutdown()
        {
            var old=link;
            link=null;
            Code=null;
            if(old==null) return;
            old.stop.Cancel();
            try { old.socket.Abort(); } catch(ObjectDisposedException) { }
        }
        void StartLink(bool host,string code)
        {
            Shutdown();
            link=new Link{host=host,deadline=Time.realtimeSinceStartup+20};
            _=Connect(link,code);
        }
        async Task Connect(Link l,string code)
        {
            try
            {
                var user=FirebaseBootstrap.Auth?.CurrentUser;
                if(user==null) { Fail(l,"인터넷 친선전은 로그인 후 이용하세요."); return; }
                string token=await user.TokenAsync(false);
                if(l.stop.IsCancellationRequested) return;
                l.socket.Options.SetRequestHeader("Authorization","Bearer "+token);
                l.socket.Options.KeepAliveInterval=TimeSpan.FromSeconds(15);
                await l.socket.ConnectAsync(new Uri(Endpoint+(l.host?"host":"join/"+code)),l.stop.Token).ConfigureAwait(false);
                _=SendLoop(l);
                var buf=new byte[Max+1];
                while(!l.stop.IsCancellationRequested)
                {
                    int size=0;
                    WebSocketReceiveResult part;
                    do {
                        if(size==buf.Length) throw new InvalidOperationException();
                        part=await l.socket.ReceiveAsync(new ArraySegment<byte>(buf,size,buf.Length-size),l.stop.Token).ConfigureAwait(false);
                        if(part.MessageType==WebSocketMessageType.Close) { End(l); return; }
                        size+=part.Count;
                    } while(!part.EndOfMessage);
                    if(l.events.Count>=256) throw new InvalidOperationException();
                    if(part.MessageType==WebSocketMessageType.Text)
                    {
                        string msg=System.Text.Encoding.UTF8.GetString(buf,0,size);
                        l.events.Enqueue(()=>Control(l,msg));
                        continue;
                    }
                    if(size<2 || buf[0]>1) throw new InvalidOperationException();
                    byte[] packet=new byte[size];
                    Buffer.BlockCopy(buf,0,packet,0,size);
                    l.events.Enqueue(()=>{
                        if(!l.paired) return;
                        var data=new ArraySegment<byte>(packet,1,packet.Length-1);
                        if(l.host) OnServerDataReceived?.Invoke(1,data,packet[0]);
                        else OnClientDataReceived?.Invoke(data,packet[0]);
                    });
                }
            }
            catch(Exception) { Fail(l,"인터넷 연결 실패 · 로그인, 초대 코드와 방 상태를 확인하세요."); }
            finally { l.socket.Dispose(); }
        }
        void Control(Link l,string msg)
        {
            if(l.host && msg.StartsWith("CODE ") && IsCode(msg.Substring(5)))
            {
                Code=msg.Substring(5);
                l.deadline=0;
            }
            else if(!l.paired && msg==(l.host?"JOIN":"READY"))
            {
                l.paired=true;
                l.deadline=0;
                if(l.host) OnServerConnectedWithAddress?.Invoke(1,"relay");
                else OnClientConnected?.Invoke();
            }
        }
        void End(Link l) => Fail(l,null);
        void Fail(Link l,string reason)
        {
            if(l.stop.IsCancellationRequested) return;
            l.events.Enqueue(()=>{
                Shutdown();
                if(l.host)
                {
                    if(l.paired) OnServerDisconnected?.Invoke(1);
                    GetComponent<NetworkConnectionController>()?.RelayClosed(reason);
                }
                else
                {
                    if(reason!=null) OnClientError?.Invoke(TransportError.Unexpected,reason);
                    OnClientDisconnected?.Invoke();
                }
            });
        }
        void Pump()
        {
            var l=link;
            if(l==null) return;
            if(l.deadline>0 && Time.realtimeSinceStartup>l.deadline) Fail(l,"중계 서버 연결 시간이 초과됐습니다.");
            while(enabled && link==l && l.events.TryDequeue(out var action)) action();
        }
        public override void ServerEarlyUpdate() { if(ServerActive()) Pump(); }
        public override void ClientEarlyUpdate() { if(!ServerActive()) Pump(); }
        public override void ServerSend(int id,ArraySegment<byte> data,int channelId=0) => Queue(data,channelId);
        public override void ClientSend(ArraySegment<byte> data,int channelId=0) => Queue(data,channelId);
        void Queue(ArraySegment<byte> data,int channel)
        {
            var l=link;
            if(l==null || !l.paired) return;
            if(l.outgoing.Count>=128) { Fail(l,"네트워크가 불안정합니다."); return; }
            if(channel==Channels.Unreliable && l.outgoing.Count>4) return;
            var packet=new byte[data.Count+1];
            packet[0]=(byte)channel;
            Buffer.BlockCopy(data.Array,data.Offset,packet,1,data.Count);
            l.outgoing.Enqueue(packet);
            l.ready.Release();
        }
        async Task SendLoop(Link l)
        {
            try {
                while(true) {
                    await l.ready.WaitAsync(l.stop.Token).ConfigureAwait(false);
                    if(l.outgoing.TryDequeue(out var packet))
                        await l.socket.SendAsync(new ArraySegment<byte>(packet),WebSocketMessageType.Binary,true,l.stop.Token).ConfigureAwait(false);
                }
            } catch(Exception) { Fail(l,"인터넷 연결이 끊겼습니다."); }
        }
    }
}

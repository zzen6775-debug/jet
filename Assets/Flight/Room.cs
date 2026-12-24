using UnityEngine;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Linq;
using Random=UnityEngine.Random;

public partial class Sortie {
 [Serializable] public class Plane {
    public Vector3 p,rot,person; public bool foot,ground,dead;public int model,life;public float hp=100,face;public bool walking,jump;
 }
 [Serializable] public class World {
    public int[] seats={1,0,0,0,0,0};
    public int[] victories=new int[6],losses=new int[6];
    public int[] formation=new int[6],cleared={-1,-1};
    public int blue,red,diff=1,phase;
    public float time;
    public Plane[] jets=Enumerable.Range(0,6).Select(x=>new Plane()).ToArray();
    public Vector3[] balls=new Vector3[2];
    public float[] change={60,60};
 }
 [Serializable] class Msg {public string cmd,key;public int a,b,c;public Plane pose;public World state;}
 class Peer {
    public TcpClient tcp;public int id;public float born;public string buffer="";
    public Peer(TcpClient t){tcp=t;t.NoDelay=true;t.SendTimeout=100;born=Time.realtimeSinceStartup;}
    public void Send(Msg m){
        try{var data=Encoding.UTF8.GetBytes(JsonUtility.ToJson(m)+"\n");tcp.GetStream().Write(data,0,data.Length);}
        catch{tcp.Close();}
    }
 }
 List<Peer> peers=new List<Peer>();
 TcpListener listener;
 Peer server;
 bool Host=>server==null;
 int id=1,seq=1;
 int Me=>Array.IndexOf(world.seats,id);
 int Home=>Me>=3?14000:0;
 string invite="",entered="",status="";
 float netTime;
 TcpClient pending;
 IAsyncResult connecting;
 float deadline;
 string secret;
 const int port=38761;
 static bool Local(IPAddress addr){
    var b=addr.GetAddressBytes();return b.Length==4 && (b[0]==10 || b[0]==127 || b[0]==192&&b[1]==168 || b[0]==172&&b[1]>=16&&b[1]<=31);
 }
 void Invite(){
    try{
        var ip=Dns.GetHostAddresses(Dns.GetHostName()).FirstOrDefault(a=>Local(a)&&!IPAddress.IsLoopback(a))??IPAddress.Loopback;
        if(test)ip=IPAddress.Loopback;
        if(listener==null){var l=new TcpListener(ip,port);l.Start(6);listener=l;}
        secret=Guid.NewGuid().ToString("N").Substring(0,12).ToUpperInvariant();
        invite=ip+"-"+secret;if(!test)GUIUtility.systemCopyBuffer=invite;status="邀请码已复制 · 新码会替换旧码";
    }catch{status="无法创建房间，请检查端口 38761";}
 }
 void Join(){
    if(pending!=null || peers.Any(p=>p.id>0))return;
    var v=entered.Trim().Split('-');
    if(v.Length!=2 || !IPAddress.TryParse(v[0],out var ip)||!Local(ip)||v[1].Length!=12){status="请输入完整的局域网邀请码";return;}
    try{
        listener?.Stop();listener=null;invite=secret="";
        pending=new TcpClient();connecting=pending.BeginConnect(ip,port,null,null);
        deadline=Time.realtimeSinceStartup+5;status="连接中…";secret=v[1].ToUpperInvariant();
    }catch{pending?.Close();pending=null;status="连接失败";}
 }
 void Shutdown(){
    listener?.Stop();listener=null;pending?.Close();pending=null;
    foreach(var p in peers)p.tcp.Close();peers.Clear();server=null;
 }
 void OnDestroy(){Shutdown();CleanUp();if(Instance==this)Instance=null;}
 void Snapshot(){
    var m=new Msg{cmd="world",state=world};
    foreach(var p in peers)if(p.id>0)p.Send(m);
 }
 void Seat(int who,int n){
    int old=Array.IndexOf(world.seats,who);
    if(world.phase!=0||old<0||n<0||n>=6||world.seats[n]!=0)return;
    world.seats[old]=0;world.seats[n]=who;Snapshot();
 }
 void Receive(Peer p,Msg m){
    if(p==server){
        if(m.cmd=="welcome"){id=m.a;p.id=id;status="已加入 · 等待房主开始";}
        if(m.cmd=="world" && p.id>0){
            world=m.state;
            if(world.phase>0 && page==1)Begin();
            if(world.phase==2)End();
        }
        if(m.cmd=="burst"||m.cmd=="fire")Effect(m.cmd,m.a,m.b);
        if(m.cmd=="alert")w.Warn();
        if(m.cmd=="aam")w.BotLaunch(m.a,world.jets[m.a].p);
        if(m.cmd=="pay")Reward(m.a);
        if(m.cmd=="damage")Damage(m.a,m.b);
        if(m.cmd=="bonus")Bonus();
        return;
    }
    if(p.id==0){
        var free=Enumerable.Range(0,6).Where(i=>world.seats[i]==0).ToArray();
        if(world.phase!=0||m.cmd!="hello"||free.Length==0||string.IsNullOrEmpty(secret)||m.key!=secret){p.tcp.Close();return;}
        invite=secret="";status="玩家已加入 · 可生成新邀请码";
        p.id=++seq;world.seats[free[Random.Range(0,free.Length)]]=p.id;
        p.Send(new Msg{cmd="welcome",a=p.id});Snapshot();return;
    }
    int seat=Array.IndexOf(world.seats,p.id);
    if(seat<0)return;
    if(m.cmd=="seat")Seat(p.id,m.a);
    if(world.phase!=1)return;
    if(m.cmd=="pose" && m.pose!=null && m.pose.model>=0 && m.pose.model<=4 && m.pose.p.sqrMagnitude<1e10f){
        var old=world.jets[seat];m.pose.hp=Mathf.Min(m.pose.hp,old.hp);m.pose.life=old.life;
        if(old.dead && !m.pose.dead){if(!m.pose.ground)return;m.pose.hp=100;m.pose.life++;}
        world.jets[seat]=m.pose;
    }
    if(m.cmd=="botHit" && m.a>=0&&m.a<6&&world.seats[m.a]==0)Strike(m.a,seat,100);
    if(m.cmd=="burst")BroadcastEffect("burst",seat,Mathf.Clamp(m.b,0,5));
    if(m.cmd=="alert"&&m.a>=0&&m.a<6)Event(m.a,"alert");
    if(m.cmd=="pick")Pick(seat,m.a);
    if(m.cmd=="hit" && m.a>=0 && m.a<6 && m.a!=seat && (m.b==100||m.b==20) && world.jets[m.a].life==m.c &&
        Vector3.Distance(world.jets[seat].p,world.jets[m.a].p)<3500)Strike(seat,m.a,m.b);
 }
 void Network(){
    if(pending!=null && (connecting.IsCompleted || Time.realtimeSinceStartup>deadline)){
        try{
            if(!connecting.IsCompleted)throw new Exception();
            pending.EndConnect(connecting);server=new Peer(pending);peers.Add(server);
            server.Send(new Msg{cmd="hello",key=secret});
        }catch{pending.Close();status="连接失败，请确认在同一局域网内";}
        pending=null;
    }
    if(listener!=null && listener.Pending()){
        var t=listener.AcceptTcpClient();
        if(peers.Count>=12||!Local(((IPEndPoint)t.Client.RemoteEndPoint).Address))t.Close();
        else peers.Add(new Peer(t));
    }
    for(int i=peers.Count-1;i>=0;i--){
        var p=peers[i];var t=p.tcp;
        try{
            if(p.id==0 && Time.realtimeSinceStartup-p.born>6)throw new Exception();
            if(t.Client.Poll(0,SelectMode.SelectRead)&&t.Available==0)throw new Exception();
            if(t.Available>0){
                var bytes=new byte[Math.Min(t.Available,65536)];
                p.buffer+=Encoding.UTF8.GetString(bytes,0,t.GetStream().Read(bytes,0,bytes.Length));
                int n;while((n=p.buffer.IndexOf('\n'))>=0){
                    var line=p.buffer.Substring(0,n);p.buffer=p.buffer.Substring(n+1);
                    Receive(p,JsonUtility.FromJson<Msg>(line));
                }
                if(p.buffer.Length>65536)throw new Exception();
            }
        }catch{
            t.Close();peers.RemoveAt(i);
            if(p==server){server=null;status="邀请码失效或房主断开";if(page>=2){End();return;}id=1;world=new World();}
            else if(p.id>0){int k=Array.IndexOf(world.seats,p.id);if(k>=0){world.seats[k]=0;if(world.phase==1)Spawn(k);}Snapshot();}
        }
    }
    if((netTime-=Time.unscaledDeltaTime)<=0){
        netTime=page==2?.05f:.4f;
        if(Host)Snapshot();
        else if(page==2)server.Send(new Msg{cmd="pose",pose=Self()});
    }
 }
}

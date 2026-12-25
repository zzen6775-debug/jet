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
    public Vector3 p,rot,person; public bool foot,ground,dead;public int model,life,wing,engine,tank,roll;public int lastModule=-1;public float hp=JetSpec.Fleet[0].hp,face;public bool walking,jump;
 }
 [Serializable] public class World {
    public int[] seats={1,0,0,0,0,0,0,0,0,0};
    public string[] names=new string[10];
    public int[] victories=new int[10],losses=new int[10];
    public int[] formation=new int[10],cleared={-1,-1};
    public int blue,red,diff=1,phase,timeOfDay=1,map=0;
    public float time;
    public Plane[] jets=Enumerable.Range(0,10).Select(x=>new Plane()).ToArray();
    public Vector3[] balls=new Vector3[2];
    public float[] change={60,60};
 }
 [Serializable] class Msg {public string cmd,key,name;public int a,b,c,d,wing,engine,tank,lastModule,ver;public float f;public Plane pose;public World state;}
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
 int Home=>Me>=TeamSize?(int)WorldLayout.HomeRed:(int)WorldLayout.HomeBlue;
 string invite="",entered="",status="";
 float netTime;
 TcpClient pending;
 IAsyncResult connecting;
 float deadline;
 string secret;
 string myNickname="";
 const int ProtocolVersion=3;
 bool lostHost,runwaysFlipped;
 const int port=38761;
 static string SanitizeName(string s){
    if(string.IsNullOrEmpty(s))return "";
    var b=new StringBuilder(12);
    foreach(char c in s){if(b.Length>=12)break;if(char.IsLetterOrDigit(c)||c=='_'||c=='-')b.Append(c);}
    return b.ToString();
 }
 string PlayerLabel(int seat){
    if(seat==Me)return SignedIn==null?"我":ShortName(5);
    if(world.seats[seat]==0)return "人机";
    string nick=world.names!=null&&seat<world.names.Length?world.names[seat]:"";
    return string.IsNullOrEmpty(nick)?"玩家 "+world.seats[seat]:nick;
 }
 static string FitName(string s,int max)=>string.IsNullOrEmpty(s)||s.Length<=max?s:s.Substring(0,max-1)+"…";
 static bool Local(IPAddress addr){
    var b=addr.GetAddressBytes();return b.Length==4 && (b[0]==10 || b[0]==127 || b[0]==192&&b[1]==168 || b[0]==172&&b[1]>=16&&b[1]<=31);
 }
 void Invite(){
    try{
        var ip=Dns.GetHostAddresses(Dns.GetHostName()).FirstOrDefault(a=>Local(a)&&!IPAddress.IsLoopback(a))??IPAddress.Loopback;
        if(test)ip=IPAddress.Loopback;
        if(listener==null){var l=new TcpListener(ip,port);l.Start(16);listener=l;}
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
        lostHost=false;
        pending=new TcpClient();connecting=pending.BeginConnect(ip,port,null,null);
        deadline=Time.realtimeSinceStartup+5;status="连接中…";secret=v[1].ToUpperInvariant();
    }catch{pending?.Close();pending=null;status="连接失败";}
 }
 void Shutdown(){
    listener?.Stop();listener=null;pending?.Close();pending=null;
    foreach(var p in peers)p.tcp.Close();peers.Clear();server=null;
 }
 public bool Rematch(){
    if(!Host||lostHost||page!=3||world.phase!=2)return false;
    var seats=(int[])world.seats.Clone();
    var names=world.names!=null?(string[])world.names.Clone():new string[TotalPilots];
    int keepDiff=world.diff,keepTime=world.timeOfDay,keepMap=world.map;
    var previous=world;
    world=new World{seats=seats,names=names,diff=keepDiff,timeOfDay=keepTime,map=keepMap};
    for(int i=0;i<TotalPilots;i++)if(previous.jets!=null&&i<previous.jets.Length)world.jets[i].life=previous.jets[i].life;
    for(int i=0;i<TotalPilots;i++)bots[i]=new Pilot();
    Begin();
    return true;
 }
 void OnDestroy(){Shutdown();CleanUp();if(Instance==this)Instance=null;}
 void Snapshot(){
    var m=new Msg{cmd="world",state=world};
    foreach(var p in peers)if(p.id>0)p.Send(m);
 }
 void Seat(int who,int n){
    int old=Array.IndexOf(world.seats,who);
    if(world.phase!=0||old<0||n<0||n>=TotalPilots||world.seats[n]!=0)return;
    string carried=world.names!=null&&old<world.names.Length?world.names[old]:"";
    if(world.names!=null){if(old<world.names.Length)world.names[old]="";if(n<world.names.Length)world.names[n]=carried;}
    world.seats[old]=0;world.seats[n]=who;Snapshot();
 }
 void Receive(Peer p,Msg m){
    if(p==server){
        if(m.cmd=="welcome"){
            if(m.ver!=ProtocolVersion){status="版本不一致 · 请双方更新到同一版本";lostHost=true;server.tcp.Close();server=null;return;}
            id=m.a;p.id=id;status="已加入 · 等待房主开始";
        }
        if(m.cmd=="reject"){status="版本不一致 · 对方拒绝连接";lostHost=true;server.tcp.Close();server=null;return;}
        if(m.cmd=="world" && p.id>0){
            if(m.state==null)return;
            world=m.state;
            if(world.phase==1 && page!=2)Begin();
            if(world.phase==2)End();
            if(page==3)return;
        }
        if(m.cmd=="burst"||m.cmd=="fire")Effect(m.cmd,m.a,m.b);
        if(m.cmd=="alert")w.Warn();
        if(m.cmd=="aam")w.BotLaunch(m.a,world.jets[m.a].p);
        if(m.cmd=="pay")Reward(m.a,PayReason(m.a));
        if(m.cmd=="damage")ApplyDamage(m.a,m.b!=0,m.f,m.c,m.wing,m.engine,m.tank,m.lastModule);
        if(m.cmd=="bonus")Bonus();
        if(m.cmd=="assist")GrantAssistCredit();
        return;
    }
    if(p.id==0){
        var free=Enumerable.Range(0,TotalPilots).Where(i=>world.seats[i]==0).ToArray();
        if(world.phase!=0||m.cmd!="hello"||free.Length==0||string.IsNullOrEmpty(secret)||m.key!=secret){p.tcp.Close();return;}
        if(m.ver!=ProtocolVersion){try{p.Send(new Msg{cmd="reject",ver=ProtocolVersion});}catch{}p.tcp.Close();return;}
        invite=secret="";status="玩家已加入 · 可生成新邀请码";
        if(world.names==null)world.names=new string[TotalPilots];
        p.id=++seq;int place=free[Random.Range(0,free.Length)];world.seats[place]=p.id;world.names[place]=SanitizeName(m.name);
        p.Send(new Msg{cmd="welcome",a=p.id,ver=ProtocolVersion});Snapshot();return;
    }
    int seat=Array.IndexOf(world.seats,p.id);
    if(seat<0)return;
    if(m.cmd=="nick" && world.phase==0){
        if(world.names==null)world.names=new string[TotalPilots];
        world.names[seat]=SanitizeName(m.name);Snapshot();return;
    }
    if(m.cmd=="seat")Seat(p.id,m.a);
    if(world.phase!=1)return;
    if(m.cmd=="pose" && m.pose!=null && m.pose.model>=0 && m.pose.model<=4 && m.pose.p.sqrMagnitude<1e10f){
        var old=world.jets[seat];m.pose.life=old.life;
        if(old.dead){
            if(!m.pose.dead){
                if(!m.pose.ground)return;
                m.pose.hp=JetSpec.Fleet[m.pose.model].hp;m.pose.life++;m.pose.wing=m.pose.engine=m.pose.tank=0;m.pose.roll=0;m.pose.lastModule=-1;
                lastAttacker[seat]=-1;lastHitAt[seat]=0;ClearAssists(seat);
            }else{
                m.pose.hp=0;m.pose.wing=old.wing;m.pose.engine=old.engine;m.pose.tank=old.tank;m.pose.roll=old.roll;m.pose.lastModule=old.lastModule;
            }
        }else{
            float hp=old.hp;
            if(m.pose.model!=old.model){float oldMax=JetSpec.Fleet[old.model].hp,newMax=JetSpec.Fleet[m.pose.model].hp;hp=Mathf.Clamp(hp/Mathf.Max(1f,oldMax)*newMax,0f,newMax);}
            m.pose.hp=m.pose.dead?0:hp;m.pose.wing=old.wing;m.pose.engine=old.engine;m.pose.tank=old.tank;m.pose.roll=old.roll;m.pose.lastModule=old.lastModule;
        }
        world.jets[seat]=m.pose;
    }
    if(m.cmd=="env" && m.f>=0f && m.f<=1000f && m.c==world.jets[seat].life && !world.jets[seat].dead && world.jets[seat].hp>0){
        var t=world.jets[seat];t.hp=Mathf.Clamp(t.hp-m.f,0f,JetSpec.Fleet[t.model].hp);
        if(m.b!=0||t.hp<=0f){t.hp=0;t.dead=true;}
    }
    if(m.cmd=="repair" && m.c==world.jets[seat].life && !world.jets[seat].dead){
        var t=world.jets[seat];t.hp=JetSpec.Fleet[t.model].hp;t.wing=t.engine=t.tank=0;t.roll=0;t.lastModule=-1;lastAttacker[seat]=-1;lastHitAt[seat]=0;
    }
    if(m.cmd=="eject" && m.c==world.jets[seat].life)ResolveEjection(seat,m.c);
    if(m.cmd=="botflare" && m.a>=0 && m.a<TotalPilots && world.seats[m.a]==0 && bots[m.a].flares>0 && world.time>=botFlareWait[m.a]){
        bots[m.a].flares--;botFlareWait[m.a]=world.time+1.2f;
        BroadcastEffect("burst",m.a,5);
    }
    if(m.cmd=="botHit" && m.a>=0&&m.a<TotalPilots&&world.seats[m.a]==0&&m.b==world.jets[seat].life&&m.d>0){
        int md=MissileDamageOf(world.jets[m.a].model);
        if(md>0)Strike(m.a,seat,md,"missile",m.b,"bot:"+seat+":"+m.d);
    }
    if(m.cmd=="burst")BroadcastEffect("burst",seat,Mathf.Clamp(m.b,0,5));
    if(m.cmd=="alert"&&m.a>=0&&m.a<TotalPilots)Event(m.a,"alert");
    if(m.cmd=="pick")Pick(seat,m.a);
    if(m.cmd=="hit" && m.a>=0 && m.a<TotalPilots && m.a!=seat && world.jets[m.a].life==m.c && m.d>0 &&
        Vector3.Distance(world.jets[seat].p,world.jets[m.a].p)<3500)
        Strike(seat,m.a,m.b,m.key,m.c,"p"+seat+":"+m.d);
 }
 void Network(){
    if(pending!=null && (connecting.IsCompleted || Time.realtimeSinceStartup>deadline)){
        try{
            if(!connecting.IsCompleted)throw new Exception();
            pending.EndConnect(connecting);server=new Peer(pending);peers.Add(server);
            server.Send(new Msg{cmd="hello",key=secret,name=myNickname,ver=ProtocolVersion});
        }catch{pending.Close();status="连接失败，请确认在同一局域网内";}
        pending=null;
    }
    if(listener!=null && listener.Pending()){
        var t=listener.AcceptTcpClient();
        if(peers.Count>=16||!Local(((IPEndPoint)t.Client.RemoteEndPoint).Address))t.Close();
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
            if(p==server){server=null;lostHost=true;status="邀请码失效或房主断开";if(page>=2){End();return;}id=1;world=new World{timeOfDay=Mathf.Clamp(PlayerPrefs.GetInt("JET_TimeOfDay",1),0,2),map=Mathf.Clamp(PlayerPrefs.GetInt("JET_Map",0),0,2)};}
            else if(p.id>0){int k=Array.IndexOf(world.seats,p.id);if(k>=0){world.seats[k]=0;if(world.names!=null)world.names[k]="";if(world.phase==1)Spawn(k);}Snapshot();}
        }
    }
    if((netTime-=Time.unscaledDeltaTime)<=0){
        netTime=page==2?.05f:.4f;
        if(Host)Snapshot();
        else if(page==2)server.Send(new Msg{cmd="pose",pose=Self()});
    }
 }
}

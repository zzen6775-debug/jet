using UnityEngine;
using System.Linq;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
[DefaultExecutionOrder(100)]
public partial class Sortie:MonoBehaviour {
 public const int Duration=20*60;
 public static Sortie Instance;
 public static bool Block=>Instance && (Instance.page!=2 || Instance.panel!=0);
 public static bool Live=>Instance && Instance.page==2;
 public static int Level(int i)=>Instance?Instance.lv[i]:0;
 public static int BaseZ=>Instance?Instance.Home:0;

 [System.NonSerialized] public World world=new World();
 public int[] lv=new int[6];
 int page,panel;
 bool wasDesk;
 JetFlight jet;JetWeapons w;FleetDesk desk;GroundCrew crew;
 Transform[] visual=new Transform[6],orb=new Transform[2],people=new Transform[6];
 int[] type={-1,-1,-1,-1,-1,-1};
 float[] cooldown=new float[6],respawn=new float[6];
 float death,toast;
 string info="";
 public int Wallet=>w.Score;
 void Awake(){Instance=this;Application.runInBackground=true;Application.targetFrameRate=90;}
 #if JET_QA
 bool test;
 [System.NonSerialized] public bool ReviewFlight;
 #else
 bool test=>false;
 #endif
 void Start(){
    jet=GetComponent<JetFlight>();w=GetComponent<JetWeapons>();crew=GetComponent<GroundCrew>();desk=GetComponent<FleetDesk>();
    BuildSites();SetupInterface();PilotSetup();StartSound();Cursor.lockState=CursorLockMode.None;
    #if JET_QA
    var args=System.Environment.GetCommandLineArgs();
    test=args.Contains("--room-test")||args.Contains("--peer-test");
    if(args.Contains("--pilot-test"))StartCoroutine(ProfilesTest());
    if(args.Contains("--beacon-test"))StartCoroutine(BeaconTest());
    if(args.Contains("--menu-test"))StartCoroutine(MenuTest());
    if(args.Contains("--room-test")){page=1;Invite();System.IO.File.WriteAllText(Application.temporaryCachePath+"/jet-test.txt",invite);}
    if(args.Contains("--peer-test")){page=1;entered=System.IO.File.ReadAllText(Application.temporaryCachePath+"/jet-test.txt");Join();}
    #endif
 }
 #if JET_QA

 System.Collections.IEnumerator MenuTest(){
    for(int j=0;j<9;j++){
        if(j==1){Probe(205,455);Debug.Log("TEST click lobby "+(page==1));}
        if(j==2){Probe(975,634);Debug.Log("TEST click begin "+(page==2));panel=1;world.time=1.2f;Probe(946,190);Debug.Log("TEST shop "+(lv[0]==1 && Wallet==150));}
        if(j==3)panel=2;
        if(j==4)panel=0;
        if(j==5)desk.Preview();
        if(j==6){Probe(958,614);Debug.Log("TEST hangar "+(!desk.Open&&desk.Current==1&&Wallet==0));desk.Close();crew.JumpCheck();crew.SwimCheck();crew.FlyCheck();ReviewFlight=true;}
        if(j==7){ReviewFlight=false;panel=3;}
        if(j==8){panel=0;world.time=Duration-.05f;}
        yield return new WaitForSecondsRealtime(.75f);
        yield return new WaitForEndOfFrame();
        var cam=Camera.main;
        Debug.Log("TEST gui "+nt+" "+Screen.width+"x"+Screen.height+" "+cam);
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        void Capture(string name){
            tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tex.Apply();
            System.IO.File.WriteAllBytes("D:/Apps/FlightSetup/coast-"+name+".png",tex.EncodeToPNG());
        }
        var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
        cam.targetTexture=rt;uiCam.targetTexture=rt;
        if(j==4){
            var pos=cam.transform.position;var rot=cam.transform.rotation;var fov=cam.fieldOfView;
            void Shot(int index,Vector3 p,Vector3 point,float angle){
                cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(point-p));cam.fieldOfView=angle;
                cam.Render();RenderTexture.active=rt;Capture("Card"+index);
            }
            cam.Render();RenderTexture.active=rt;Capture("Card1");
            Shot(2,new Vector3(-9,13,-20),new Vector3(0,10.6f,0),36);
            Shot(4,new Vector3(15,12,9),new Vector3(40,12,1),41);
            Shot(5,new Vector3(-745,710,-1280),new Vector3(0,8,0),44);
            cam.transform.SetPositionAndRotation(pos,rot);cam.fieldOfView=fov;RenderTexture.active=null;
        }
        Canvas.ForceUpdateCanvases();cam.Render();
        if(j==6){RenderTexture.active=rt;Capture("Card3");RenderTexture.active=null;}
        uiCam.Render();
        RenderTexture.active=rt;Capture(j.ToString());
        uiCam.targetTexture=null;cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
        Destroy(tex);
    }

    yield return new WaitForSecondsRealtime(.5f);
    Debug.Log("TEST end "+(page==3));
    Application.Quit();
 }
 #endif
 void Begin(){
    deck.gameObject.SetActive(false);view.fieldOfView=originalFov;
    page=2;world.phase=1;listener?.Stop();listener=null;invite=secret="";
    bool red=Home>0;
    var depots=FindObjectsOfType<Transform>().Where(o=>o.name=="Depot" && ((o.position.z>7000)==red)).ToArray();
    crew.armories=depots;desk.home=depots.OrderBy(o=>Mathf.Abs(o.position.z-Home)).First();
    crew.ChangeBase(red);
    if(red)foreach(var c in FindObjectsOfType<BoxCollider>()){
        if(c.name=="HostileRunway")c.name="Runway";else if(c.name=="Runway")c.name="HostileRunway";
    }
    if(Host)LineUp();
    desk.ReturnHome();w.Score=StartingCash;
    if(Host){world.jets[Me]=Self();Snapshot();}
    Debug.Log("MATCH started seat "+Me);
 }
 void End(){
    foreach(var ball in orb)if(ball)ball.gameObject.SetActive(false);
    ResetProfiles();page=3;world.phase=2;panel=0;Cursor.lockState=CursorLockMode.None;
 }
 void Tell(string s){info=s;toast=3;}
 void Reward(int n){w.Score=(int)System.Math.Min(int.MaxValue,System.Math.Max(0L,(long)w.Score+n));Tell((n>0?"+":"")+n+" 积分");}
 void Bonus(){
    var choices=Enumerable.Range(0,6).Where(i=>lv[i]<5).ToArray();
    if(choices.Length==0){Reward(200);return;}
    int k=choices[Random.Range(0,choices.Length)];lv[k]++;Tell(names[k]+"  Lv."+lv[k]);
 }
 void Event(int i,string cmd,int a=0,int b=0){
    if(i==Me){if(cmd=="alert")w.Warn();
        if(cmd=="aam")w.BotLaunch(a,world.jets[a].p);
        if(cmd=="pay")Reward(a);if(cmd=="bonus")Bonus();if(cmd=="damage")Damage(a,b);}
    else if(world.seats[i]==0 && cmd=="pay")bots[i].cash=Mathf.Max(0,bots[i].cash+a);
    else if(world.seats[i]>0)peers.Find(p=>p.id==world.seats[i])?.Send(new Msg{cmd=cmd,a=a,b=b});
 }
 float[] alertAt=new float[6],launchAt=new float[6];
 public void Alert(Transform goal){
    int k=System.Array.IndexOf(visual,goal);
    if(k<0||world.seats[k]==0||alertAt[k]>world.time)return;
    alertAt[k]=world.time+.18f;
    if(Host)Event(k,"alert");else server.Send(new Msg{cmd="alert",a=k});
 }
 public void BotHit(int attacker){
    if(Host)Strike(attacker,Me,100);else server.Send(new Msg{cmd="botHit",a=attacker});
 }
 public void Burst(){
    if(Host)BroadcastEffect("burst",Me,Level(5));else server.Send(new Msg{cmd="burst",b=Level(5)});
 }
 void BroadcastEffect(string cmd,int i,int n){
    Effect(cmd,i,n);
    foreach(var p in peers)if(p.id>0)p.Send(new Msg{cmd=cmd,a=i,b=n});
 }
 void Effect(string cmd,int i,int n){
    if(cmd=="burst" && i!=Me)w.RemoteBurst(visual[i],n);
    if(cmd=="fire")w.Tracer(world.jets[i].p,world.jets[n].p);
 }
 void Damage(int amount,int lethal){jet.HitBy(amount,lethal!=0);}
 void Strike(int from,int to,int amount){
    var t=world.jets[to];if(t.dead||t.ground||t.foot||t.hp<=0)return;
    t.hp-=amount;bool kill=t.hp<=0;
    Event(to,"damage",amount,kill?1:0);
    if(!kill)return;
    t.dead=true;respawn[to]=7;
    bool ally=from/3==to/3;
    if(!ally){world.victories[from]++;world.losses[to]++;if(from<3)world.blue+=100;else world.red+=100;}
    Event(from,"pay",ally?-100:250);
 }
 public bool Enemy(Transform v)=>System.Array.IndexOf(visual,v)/3!=Me/3;
 public void Impact(Transform victim,int damage){
    int k=System.Array.IndexOf(visual,victim);if(k<0)return;
    if(Host)Strike(Me,k,damage);
    else server.Send(new Msg{cmd="hit",a=k,b=damage,c=world.jets[k].life});
 }
 Plane Self()=>new Plane{p=transform.position,rot=transform.eulerAngles,person=crew.Position,jump=crew.Airborne,face=crew.Facing,walking=crew.Active && (Input.GetAxisRaw("Vertical")!=0||Input.GetAxisRaw("Horizontal")!=0),foot=crew.Active,dead=jet.Crashed,ground=jet.Grounded,model=desk.Current,hp=jet.Health};
 readonly bool[] botCut=new bool[6];
 void Bot(int i,float dt){
    var a=world.jets[i];
    if(a.dead){if((respawn[i]-=dt)<=0)Spawn(i);return;}
    if(GroundDuty(i,a,dt))return;
    var pilot=bots[i];
    var spec=JetSpec.Fleet[a.model];
    int target=-1;float d=1e6f;
    for(int j=0;j<6;j++){
        var b=world.jets[j];if(j/3==i/3 || b.dead || b.ground || b.foot)continue;
        float dist=(b.p-a.p).magnitude;if(dist<d){d=dist;target=j;}
    }
    var q=Quaternion.Euler(a.rot);
    Vector3 aim=target<0?new Vector3(Mathf.Sin(world.time*.1f+i)*1250,230,7000+900*Mathf.Cos(world.time*.1f+i)):world.jets[target].p;
    Vector3 delta=aim-a.p;
    if(a.p.y<=Airspace.RestartHeight)botCut[i]=false;
    if(a.p.y<90)delta.y=Mathf.Max(200,delta.magnitude);
    if(delta.sqrMagnitude>1)q=Quaternion.RotateTowards(q,Quaternion.LookRotation(delta),dt*spec.turn*(.78f+.16f*world.diff)*(1+.04f*pilot.parts[2]));
    if(botCut[i])q=Quaternion.Euler(32,q.eulerAngles.y,0);
    float goalSpeed=target>=0 && d>650?spec.boost*(1+.02f*pilot.parts[0]):spec.cruise;
    pilot.speed=Mathf.MoveTowards(pilot.speed,goalSpeed,dt*spec.accel);
    a.p+=q*Vector3.forward*dt*pilot.speed;
    if(a.p.y>=Airspace.Ceiling){a.p.y=Airspace.Ceiling;botCut[i]=true;}
    if(Airspace.Limit(ref a.p,out float inward))q=Quaternion.Euler(q.eulerAngles.x,inward,0);
    a.rot=q.eulerAngles;
    cooldown[i]-=dt;
    if(target>=0 && d<470 && Vector3.Angle(q*Vector3.forward,delta)<9 && cooldown[i]<=0){
        if(world.seats[target]!=0 && pilot.missiles!=0 && world.time>=launchAt[i] && d>270){
            if(pilot.missiles>0)pilot.missiles--;
            launchAt[i]=world.time+28-5*world.diff;
            Event(target,"aam",i);
        }else if(pilot.gun!=0){
            if(pilot.gun>0)pilot.gun--;
            BroadcastEffect("fire",i,target);
            if(Random.value<.28f+.19f*world.diff+.035f*pilot.parts[1])Strike(i,target,20);
        }
        cooldown[i]=.72f-.17f*world.diff;

    }
 }
 void Paint(Transform t,int index){
    Polish(t);
    foreach(var r in t.GetComponentsInChildren<MeshRenderer>()){
        var slots=r.sharedMaterials;
        for(int k=0;k<slots.Length;k++){
            string m=slots[k].name;
            if(m!="Blue")continue;
            var b=new MaterialPropertyBlock();
            b.SetColor("_Color",m=="Snow"?(index<3?Color.white:Color.gray):(index<3?new Color(.035f,.45f,.76f):new Color(.86f,.095f,.034f)));r.SetPropertyBlock(b,k);
        }
    }
 }
 void Show(int i){
    var a=world.jets[i];
    if(type[i]!=a.model){
        if(visual[i]){w.Forget(visual[i]);Destroy(visual[i].gameObject);}
        visual[i]=Instantiate(desk.airframes[a.model]).transform;type[i]=a.model;Paint(visual[i],i);
        if(a.model<2)foreach(var r in visual[i].GetComponentsInChildren<MeshRenderer>())if(r.name.StartsWith("Missile"))r.enabled=false;
    }
    var v=visual[i];
    if(v.gameObject.activeSelf && a.dead)w.DistantExplosion(a.p);
    v.gameObject.SetActive(!a.dead);
    float blend=Host || !v.gameObject.activeSelf || (v.position-a.p).sqrMagnitude>900?1:1-Mathf.Exp(-Time.deltaTime*34);
    v.SetPositionAndRotation(Vector3.Lerp(v.position,a.p,blend),Quaternion.Slerp(v.rotation,Quaternion.Euler(a.rot),blend));
    if(a.foot && !people[i]){people[i]=Instantiate(crew.pilotArt);people[i].Find("Nozzle").gameObject.SetActive(false);}
    if(people[i])AnimatePilot(people[i],a);
    w.Register(v,!a.dead&&!a.ground&&!a.foot);
 }
 public static void OrbClock(World s,int i,Vector3 point){
    if(s.time<s.change[i])return;
    bool spawn=s.balls[i]==Vector3.zero;s.balls[i]=spawn?point:Vector3.zero;s.change[i]=s.time+(spawn?60:90);
 }
 Vector3 Location(int i){
    int k=Random.Range(0,4);
    Vector3 center=i==0?new Vector3(-3300+2200*k,8,7000):new Vector3(k%2==0?-1190:1190,8,k<2?4080:9920);
    for(int n=0;n<80;n++){
        var p=center+new Vector3(Random.Range(-184,185),1.6f,Random.Range(-290,291));
        if(Physics.Raycast(p+Vector3.up*20,Vector3.down,out var h,25) && h.collider.name=="Field" && !Physics.CheckSphere(p,1.35f,~0))return p;
    }
    return center+new Vector3(18,2,35);
 }
 void Pick(int seat,int i){
    if(i<0||i>1||world.balls[i]==Vector3.zero)return;
    var a=world.jets[seat];
    if(!a.foot || Vector3.Distance(a.person,world.balls[i])>4)return;
    world.balls[i]=Vector3.zero;world.change[i]=world.time+90;
    if(orb[i])orb[i].gameObject.SetActive(false);
    Event(seat,i==0?"pay":"bonus",200);
 }
 void Balls(){
    for(int i=0;i<2;i++){
        if(Host && world.time>=world.change[i])OrbClock(world,i,Location(i));
        var p=world.balls[i];
        if(p==Vector3.zero){
            if(orb[i] && orb[i].gameObject.activeSelf)orb[i].gameObject.SetActive(false);
            continue;
        }
        if(!orb[i]){
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.GetComponent<Collider>().enabled=false;
            var m=new Material(Resources.Load<Shader>("Tracer"));m.color=i==0?new Color(1,.72f,.05f):new Color(.65f,.16f,1);
            o.GetComponent<Renderer>().sharedMaterial=m;orb[i]=o.transform;
            o.AddComponent<OrbBeacon>().Init(i,m);
            for(int j=0;j<3;j++){var ring=GameObject.CreatePrimitive(PrimitiveType.Cube);ring.GetComponent<Collider>().enabled=false;ring.transform.SetParent(o.transform,false);ring.transform.localScale=new Vector3(.16f,.16f,.16f);ring.transform.localPosition=Quaternion.Euler(0,j*120,0)*Vector3.right*.9f;ring.GetComponent<Renderer>().sharedMaterial=m;}
        }
        orb[i].gameObject.SetActive(true);orb[i].position=p+Vector3.up*.24f*Mathf.Sin(world.time*3);orb[i].Rotate(0,90*Time.deltaTime,0);
        if(crew.Active && Vector3.Distance(crew.Position,p)<4){
            hint=i==0?"E   拾取积分球   +200":"E   拾取升级球";
            if(Input.GetKeyDown(KeyCode.E)){if(Host)Pick(Me,i);else server.Send(new Msg{cmd="pick",a=i});}
        }
    }
 }
 void LateUpdate(){Scenery();Soundscape();DrawDisplay();}
 void Update(){
    if(page==0 && panel==3 && Input.GetKeyDown(KeyCode.Escape))BackSettings();
    if(page==1||page==2)Network();
    if(page==2 && Input.GetKeyDown(KeyCode.Escape) && !desk.Open && !wasDesk && panel==0){panel=3;Cursor.lockState=CursorLockMode.None;return;}
    wasDesk=desk.Open;
    #if JET_QA
    if(test){
        if(page==1 && Host && peers.Any(p=>p.id>0)){Seat(1,Enumerable.Range(3,3).First(j=>world.seats[j]==0));Begin();}
        if(page==2 && world.time>(Host?4:2)){
            bool ok=desk.Available && !desk.Equip(2) && desk.Equip(1) && Wallet==50 && desk.Equip(0) && desk.Equip(1) && Wallet==50;
            Debug.Log("TEST equip "+ok+" spawn "+transform.position+" seats "+string.Join(",",world.seats));
            var ball=Location(0);
            world.jets[Me]=Self();world.jets[Me].person=ball;world.balls[0]=ball;
            Pick(Me,0);Pick(Me,0);
            Debug.Log("TEST pickup "+(Wallet==250)+" "+ball);
            crew.JumpCheck(); CheckSquad();
            if(Host){
                world.time=Duration-.01f;
                Debug.Log("TEST bots "+world.jets.Count(a=>a.hp>0));
            }
            test=false;Application.Quit();
        }
        if(Time.realtimeSinceStartup>32)Application.Quit();
    }
    #endif
    if(page!=2){Cursor.lockState=CursorLockMode.None;return;}
    if(InMenu && crew.Active)crew.Walk(Vector2.zero,false,Time.deltaTime);
    float dt=Time.deltaTime;toast-=dt;
    if(Host){
        world.time+=dt;world.jets[Me]=Self();
        if(world.time>=Duration){End();Snapshot();return;}
        Dispatch();
        for(int i=0;i<6;i++)if(world.seats[i]==0)Bot(i,dt);
    }
    if(type[Me]!=desk.Current){Paint(transform.GetChild(0),Me);type[Me]=desk.Current;}
    for(int i=0;i<6;i++)if(i!=Me)Show(i);
    if(jet.Crashed){death+=dt;if(death>6){desk.ReturnHome();death=0;}}else death=0;
    hint="";Balls();Sites();
 }
}

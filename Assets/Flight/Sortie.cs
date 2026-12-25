using UnityEngine;
using System.Linq;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
[DefaultExecutionOrder(100)]
public partial class Sortie:MonoBehaviour {
 public const int Duration=20*60,TeamSize=5,TotalPilots=TeamSize*2;
 public static Sortie Instance;
 public static bool Block=>Instance && (Instance.page!=2 || Instance.panel!=0);
 public static bool Live=>Instance && Instance.page==2;
 public static int Level(int i)=>Instance?Instance.lv[i]:0;
 public static int BaseZ=>Instance?Instance.Home:0;

 [System.NonSerialized] public World world=new World();
 public int[] lv=new int[6];
 int page,panel,wagerId,activeWager;
 bool qaBattleReport,rookieCoach,guestGuideReturn;
 public static int MaxHpOf(int model)=>JetSpec.Fleet[Mathf.Clamp(model,0,JetSpec.Fleet.Length-1)].hp;
 public static int GunDamageOf(int model)=>JetSpec.Fleet[Mathf.Clamp(model,0,JetSpec.Fleet.Length-1)].gunDamage;
 public static int MissileDamageOf(int model)=>JetSpec.Fleet[Mathf.Clamp(model,0,JetSpec.Fleet.Length-1)].missileDamage;
 int attackSeq,envSeq;
 readonly HashSet<string> resolvedHits=new HashSet<string>();
 bool wasDesk;
 JetFlight jet;JetWeapons w;FleetDesk desk;GroundCrew crew;
 Transform[] visual=new Transform[TotalPilots],orb=new Transform[2],people=new Transform[TotalPilots];
 int[] type=Enumerable.Repeat(-1,TotalPilots).ToArray();
 float[] cooldown=new float[TotalPilots],respawn=new float[TotalPilots];
 float death,toast;
 string info="";
 float damageNoticeUntil;
 string damageNotice="";
 float damageFlash;
 public float DamageFlash=>damageFlash;
 public int DamageFlashTriggers{get;private set;}
 public int DamageFlashDraws{get;private set;}
 public const float MinEjectHeight=70f,EjectHoldSeconds=.45f,EjectCreditWindow=15f;
 public bool Ejected {get;private set;}
 public bool Parachuting {get;private set;}
 public bool TrainingMatch {get;private set;}
 public int TrainingKind {get;private set;}=-1;
 public bool FinalThreeMinutesActive=>world.time>=Duration-180f;
 int trainingPending=-1;float trainingTimer;
 public int AbandonedModel {get;private set;}=-1;
 public bool HasAvailableAircraft=>!jet.Crashed&&jet.Grounded;
 public bool RescuePending {get;private set;}
 public float RescueWait {get;private set;}
 public float RescueHold {get;private set;}
 public const float RescueHoldSeconds=2f,RescueWaitSeconds=8f;
 public bool CanClaimBackup=>Live&&Ejected&&crew.Active&&!Parachuting&&crew.AtArmory!=null&&!HasAvailableAircraft;
 float ejectHold;
 readonly int[] lastAttacker=Enumerable.Repeat(-1,TotalPilots).ToArray();
 readonly float[] lastHitAt=new float[TotalPilots];
 readonly float[] assistAt=new float[TotalPilots*TotalPilots],lastTargetAt=new float[TotalPilots];
 readonly int[] lastTarget=Enumerable.Repeat(-1,TotalPilots).ToArray();
 public const int AssistReward=40,SafeReturnReward=60,SelfReturnReward=80;
 public const float LowFuelReturn=.15f;
 int matchAssists,matchReturns,matchProtections,matchMedals;
 bool returnAwardedThisDamage,selfReturnEligible,landedInWater;
 public int Wallet=>w.Score;
 void Awake(){Instance=this;Application.runInBackground=true;Application.targetFrameRate=90;world.timeOfDay=Mathf.Clamp(PlayerPrefs.GetInt("JET_TimeOfDay",1),0,2);world.map=Mathf.Clamp(PlayerPrefs.GetInt("JET_Map",0),0,2);}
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
    qaBattleReport=args.Contains("--battlelog-test");
    if(args.Contains("--pilot-test"))StartCoroutine(ProfilesTest());
    if(args.Contains("--beacon-test"))StartCoroutine(BeaconTest());
    if(args.Contains("--menu-test"))StartCoroutine(MenuTest());
    if(args.Contains("--room-test")){page=1;Invite();System.IO.File.WriteAllText(Application.temporaryCachePath+"/jet-test.txt",invite);}
    if(args.Contains("--peer-test")){page=1;entered=System.IO.File.ReadAllText(Application.temporaryCachePath+"/jet-test.txt");Join();}
    if(args.Contains("--settings-test"))StartCoroutine(SettingsSoloTest());
    if(args.Contains("--settings-room-host"))StartCoroutine(SettingsRoomHostTest());
    if(args.Contains("--settings-room-peer"))StartCoroutine(SettingsRoomPeerTest());
    if(qaBattleReport)StartCoroutine(BattleReportTest());
    if(args.Contains("--onboarding-test"))StartCoroutine(OnboardingTest());
    if(args.Contains("--step04-test"))StartCoroutine(Step04Test());
    if(args.Contains("--balance-matrix-test"))StartCoroutine(BalanceMatrixTest());
    if(args.Contains("--damage-flash-test"))StartCoroutine(DamageFlashTest());
    if(args.Contains("--step05-test"))StartCoroutine(Step05Test());
    if(args.Contains("--step06-test"))StartCoroutine(Step06Test());
    if(args.Contains("--step07-test"))StartCoroutine(Step07Test());
    if(args.Contains("--step07-room-host"))StartCoroutine(Step07RoomHostTest());
    if(args.Contains("--step07-room-peer"))StartCoroutine(Step07RoomPeerTest());
    if(args.Contains("--step08-test"))StartCoroutine(Step08Test());
    if(args.Contains("--step09-test"))StartCoroutine(Step09Test());
    if(args.Contains("--step09-room-host"))StartCoroutine(Step09RoomHostTest());
    if(args.Contains("--step09-room-peer"))StartCoroutine(Step09RoomPeerTest());
    if(args.Contains("--step10-test"))StartCoroutine(Step10Test());
    if(args.Contains("--step10-room-host"))StartCoroutine(Step10RoomHostTest());
    if(args.Contains("--step10-room-peer"))StartCoroutine(Step10RoomPeerTest());
    if(args.Contains("--step11-test"))StartCoroutine(Step11Test());
    if(args.Contains("--step12-test"))StartCoroutine(Step12Test());
    if(args.Contains("--step12-room-host"))StartCoroutine(Step12RoomHostTest());
    if(args.Contains("--step12-room-peer"))StartCoroutine(Step12RoomPeerTest());
    if(args.Contains("--step13-test"))StartCoroutine(Step13Test());
    if(args.Contains("--step14-test"))StartCoroutine(Step14Test());
    if(args.Contains("--step15-room-host"))StartCoroutine(Step15RoomHostTest());
    if(args.Contains("--step15-room-peer"))StartCoroutine(Step15RoomPeerTest());
    if(args.Contains("--visual-capture"))StartCoroutine(VisualCapture());
    if(args.Contains("--flicker-capture"))StartCoroutine(FlickerCapture());
    if(args.Contains("--time-capture"))StartCoroutine(TimeCapture());
    if(args.Contains("--map-capture"))StartCoroutine(MapCapture());
    if(args.Contains("--map-test"))StartCoroutine(MapSanityTest());
    if(args.Contains("--map-red-test"))StartCoroutine(MapRedTest());
    if(args.Contains("--map-beauty"))StartCoroutine(MapBeautyCapture());
    if(args.Contains("--minimap-capture"))StartCoroutine(MinimapCapture());
    if(args.Contains("--minimap-test"))StartCoroutine(MinimapTest());
    if(args.Contains("--pilot-capture"))StartCoroutine(PilotCapture());
    if(args.Contains("--pilot-anim-test"))StartCoroutine(PilotAnimTest());
    if(args.Contains("--chute-test"))StartCoroutine(ChuteMotionTest());
    if(args.Contains("--ui-audit"))StartCoroutine(UiAuditCapture());
    if(args.Contains("--five-test"))StartCoroutine(FiveVFiveTest());
    if(args.Contains("--display-test"))StartCoroutine(DisplayTest());
    if(args.Contains("--display-smoke"))StartCoroutine(DisplaySmokeTest());
    if(args.Contains("--missile-test"))StartCoroutine(MissileFlightTest());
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
    damageFlash=0f;DamageFlashTriggers=0;
    ApplyWorldMap();
    int requestedTraining=trainingPending;trainingPending=-1;TrainingMatch=false;TrainingKind=-1;
    desk.ResetMatch();for(int i=0;i<6;i++)lv[i]=0;
    deck.gameObject.SetActive(false);view.fieldOfView=originalFov;
    page=2;world.phase=1;world.time=0;minimapOpen=false;minimapBuildingMap=-1;listener?.Stop();listener=null;invite=secret="";
    bool red=Home>WorldLayout.CenterZ;
    var depots=FindObjectsOfType<Transform>().Where(o=>o.name=="Depot" && ((o.position.z>7000)==red)).ToArray();
    crew.armories=depots;desk.home=depots.OrderBy(o=>Mathf.Abs(o.position.z-Home)).First();
    crew.ChangeBase(red);
    if(red!=runwaysFlipped){
        foreach(var c in FindObjectsOfType<BoxCollider>()){
            if(c.name=="HostileRunway")c.name="Runway";else if(c.name=="Runway")c.name="HostileRunway";
        }
        runwaysFlipped=red;
    }
    if(Host)LineUp();
    desk.ReturnHome();w.Score=StartingCash;
    if(Host){var self=Self();self.life=world.jets[Me].life;world.jets[Me]=self;Snapshot();}
    wagerId=activeWager=0;attackSeq=envSeq=0;resolvedHits.Clear();
    Ejected=Parachuting=false;ejectHold=death=0;AbandonedModel=-1;RescuePending=false;RescueWait=RescueHold=0;
    for(int i=0;i<TotalPilots;i++){lastAttacker[i]=-1;lastHitAt[i]=0;lastTarget[i]=-1;lastTargetAt[i]=0;}
    for(int i=0;i<assistAt.Length;i++)assistAt[i]=0;
    matchAssists=matchReturns=matchProtections=matchMedals=0;returnAwardedThisDamage=selfReturnEligible=landedInWater=false;
    for(int i=0;i<TotalPilots;i++){
        cooldown[i]=respawn[i]=alertAt[i]=launchAt[i]=botHeat[i]=botAamWait[i]=botFlareWait[i]=clientFlareAt[i]=0;
        botCut[i]=botOverheated[i]=false;
    }
    releaseAt[0]=releaseAt[1]=expiry[0]=expiry[1]=0;
    for(int i=0;i<TotalPilots;i++)skipUntil[i]=0;
    BattleReport.Begin(world,Host,Me,w.Score,qaBattleReport,qaBattleReport?System.IO.Path.Combine(Application.temporaryCachePath,"jet-battle-report-test"):null);
    if(requestedTraining>=0){TrainingMatch=true;TrainingKind=requestedTraining;ApplyTraining(requestedTraining);}
    Debug.Log("MATCH started seat "+Me);
  }
 void StartTraining(int kind){
    if(!Host||page!=1||pending!=null)return;
    trainingPending=kind;Begin();
 }
 void ApplyTraining(int kind){
    world.time=0;trainingTimer=1.2f;
    if(kind==0){
        crew.TrainingAirborne(WorldLayout.ScalePoint(new Vector3(0,260,700)));
        var old=world.jets[TeamSize];
        world.jets[TeamSize]=new Plane{p=transform.position+transform.forward*560+transform.right*120,rot=Vector3.zero,model=0,life=old.life+1,hp=JetSpec.Fleet[0].hp};
        bots[TeamSize].duty=Duty.Patrol;bots[TeamSize].airTime=0;bots[TeamSize].speed=JetSpec.Fleet[0].cruise;
        bots[TeamSize].gun=0;bots[TeamSize].missiles=0;bots[TeamSize].fuel=1;botHeat[TeamSize]=0;botOverheated[TeamSize]=false;botCut[TeamSize]=false;
        info="训练 · 提前量：击落移动靶机（不计分）";toast=6f;
    }else if(kind==1){
        crew.TrainingAirborne(WorldLayout.ScalePoint(new Vector3(0,260,700)));
        info="训练 · 热诱弹：导弹来袭时按 C 释放热诱弹（不计分）";toast=6f;
    }else if(kind==2){
        crew.TrainingAirborne(WorldLayout.ScalePoint(new Vector3(0,95,-400)));
        jet.SyncDamage(40,false,1,2,1,1);
        info="训练 · 迫降：重型引擎黑烟，减速对正跑道着陆（不计分）";toast=6f;
    }else{
        crew.TrainingAirborne(WorldLayout.ScalePoint(new Vector3(0,340,1000)));
        info="训练 · 弹射：高于 70m 长按 "+EjectKeyName+" 弹射并控伞（不计分）";toast=6f;
    }
 }
 void UpdateTraining(float dt){
    if(TrainingKind==0){
        var target=world.jets[TeamSize];
        if(target.dead||target.hp<=0){
        world.jets[TeamSize]=new Plane{p=transform.position+transform.forward*620+transform.right*110,rot=Vector3.zero,model=0,life=target.life+1,hp=JetSpec.Fleet[0].hp};
            bots[TeamSize].duty=Duty.Patrol;bots[TeamSize].airTime=0;bots[TeamSize].speed=JetSpec.Fleet[0].cruise;bots[TeamSize].gun=0;bots[TeamSize].missiles=0;bots[TeamSize].fuel=1;botHeat[TeamSize]=0;botOverheated[TeamSize]=false;botCut[TeamSize]=false;
        }else Bot(TeamSize,dt);
    }else if(TrainingKind==1&&world.time>=trainingTimer&&!w.Incoming&&!jet.Crashed&&!jet.Grounded){
        w.BotLaunch(TeamSize,transform.position+transform.forward*280+transform.right*36+Vector3.up*16);
        trainingTimer=world.time+6f;
    }
 }
 void End(){
    if(page==3)return;
    damageFlash=0f;
    RecordMatchCareer();
    BattleReport.Finish(world,w.Score);
    foreach(var ball in orb)if(ball)ball.gameObject.SetActive(false);
    RescuePending=false;RescueWait=RescueHold=0;ejectHold=0;Parachuting=false;Ejected=false;AbandonedModel=-1;
    if(crew)crew.CleanupTransient();
    ResetProfiles();page=3;world.phase=2;panel=0;minimapOpen=false;Cursor.lockState=CursorLockMode.None;
 }
 void Tell(string s){info=s;toast=3;}
 void ClearAssists(int victim){for(int k=0;k<TotalPilots;k++)assistAt[victim*TotalPilots+k]=0;}
 public void GrantAssistCredit(){if(TrainingMatch)return;matchAssists++;Reward(AssistReward,"assist");}
 void GrantAssist(int attacker,int victim,int killer){
    if(TrainingMatch||attacker<0||attacker>=TotalPilots||attacker==victim||attacker==killer||attacker/TeamSize==victim/TeamSize)return;
    BattleReport.Assist(attacker,victim,killer,world.time);
    if(attacker==Me)GrantAssistCredit();
    else if(world.seats[attacker]>0)peers.Find(p=>p.id==world.seats[attacker])?.Send(new Msg{cmd="assist"});
 }
 public void OnLocalTouchdown(){
    if(TrainingMatch||Ejected||jet.Crashed||!jet.OnRunway||crew.Active)return;
    if(jet.Fuel<=LowFuelReturn)matchMedals|=1;
    if(jet.EngineDamage>=2)matchMedals|=2;
    bool damaged=jet.Health<jet.MaxHealth-.01f||jet.WingDamage>0||jet.EngineDamage>0||jet.TankDamage>0;
    if(damaged&&!returnAwardedThisDamage){
        returnAwardedThisDamage=true;matchReturns++;
        Reward(SafeReturnReward,"safe_return");
    }
 }
 void RecordMatchCareer(){
    if(TrainingMatch||PilotStore.Current==null)return;
    var rec=new PilotStore.SortieRecord{
        when=System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
        score=Wallet,kills=world.victories[Me],assists=matchAssists,returns=matchReturns,medals=matchMedals,duration=world.time
    };
    PilotStore.RecordSortie(rec);
 }
 static string PayReason(int n)=>n==250?"kill":n==-100?"teamkill":n==200?"gold_orb":n>0?"reward":"penalty";
 void Reward(int n,string reason="other"){
    if(TrainingMatch)return;
    w.Score=(int)System.Math.Min(int.MaxValue,System.Math.Max(0L,(long)w.Score+n));
    if(n!=0)BattleReport.Money(reason,n,w.Score,world.time);
    Tell((n>0?"+":"")+n+" 积分");
 }
 void Bonus(){
    var choices=Enumerable.Range(0,6).Where(i=>lv[i]<5).ToArray();
    if(choices.Length==0){Reward(200,"maxed_orb");return;}
    int k=choices[Random.Range(0,choices.Length)];lv[k]++;Tell(names[k]+"  Lv."+lv[k]);
    BattleReport.BonusPart(k,lv[k],world.time);
 }
 void Event(int i,string cmd,int a=0,int b=0){
    if(i==Me){if(cmd=="alert")w.Warn();
        if(cmd=="aam")w.BotLaunch(a,world.jets[a].p);
        if(cmd=="pay")Reward(a,PayReason(a));if(cmd=="bonus")Bonus();}
    else if(world.seats[i]==0 && cmd=="pay")bots[i].cash=Mathf.Max(0,bots[i].cash+a);
    else if(world.seats[i]>0)peers.Find(p=>p.id==world.seats[i])?.Send(new Msg{cmd=cmd,a=a,b=b});
 }
 float[] alertAt=new float[TotalPilots],launchAt=new float[TotalPilots];
 public void Alert(Transform goal){
    int k=System.Array.IndexOf(visual,goal);
    if(k<0||world.seats[k]==0||alertAt[k]>world.time)return;
    alertAt[k]=world.time+.18f;
    if(Host)Event(k,"alert");else server.Send(new Msg{cmd="alert",a=k});
 }
 public void BotHit(int attacker){
    int life=world.jets[Me].life;
    int attackerModel=world.jets[attacker].model,md=MissileDamageOf(attackerModel);
    if(md<=0)return;
    if(Host)Strike(attacker,Me,md,"missile",life);
    else server.Send(new Msg{cmd="botHit",a=attacker,b=life,d=++attackSeq});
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
 int ApplyModuleDamage(Plane t,string weapon){
    t.roll++;
    bool apply=weapon=="missile"||(weapon=="gun"&&t.roll%4==0);
    if(!apply){t.lastModule=-1;return -1;}
    int chosen=-1;
    for(int n=0;n<3;n++){
        int j=(t.roll-1+n)%3;
        int level=j==0?t.wing:j==1?t.engine:t.tank;
        if(level<2){chosen=j;break;}
    }
    if(chosen<0){t.lastModule=-1;return -1;}
    if(chosen==0)t.wing++;else if(chosen==1)t.engine++;else t.tank++;
    t.lastModule=chosen;return chosen;
 }
 void ShowModuleNotice(int module,int level){
    if(module<0)return;
    if(module==0)damageNotice=level>=2?"翼面重伤 · 转向变弱":"翼面受损 · 操纵变弱";
    else if(module==1)damageNotice=level>=2?"引擎重伤 · 无法加力":"引擎受损 · 推力下降";
    else damageNotice=level>=2?"油箱重伤 · 漏油加快":"油箱受损 · 燃油泄漏";
    damageNoticeUntil=Time.time+3.5f;
 }
 void ApplyDamage(int amount,bool lethal,float authoritativeHp,int life,int wing,int engine,int tank,int lastModule){
    #if JET_QA
    Debug.Log("DAMAGE_RECV amount="+amount+" lethal="+lethal+" hp="+authoritativeHp+" life="+life+" localLife="+world.jets[Me].life+" crashed="+jet.Crashed+" me="+Me);
    #endif
    if(jet.Crashed||life!=world.jets[Me].life)return;
    var me=world.jets[Me];me.hp=authoritativeHp;me.wing=wing;me.engine=engine;me.tank=tank;me.lastModule=lastModule;
    BattleReport.DamageTaken(amount,lethal,authoritativeHp,world.time);
    if(amount>0||lethal)returnAwardedThisDamage=false;
    if(amount>0)TriggerDamageFlash(amount);
    jet.SyncDamage(authoritativeHp,lethal,wing,engine,tank,lastModule);
    if(!lethal)ShowModuleNotice(lastModule,lastModule==0?wing:lastModule==1?engine:tank);
 }
 void DeliverDamage(int to,int amount,bool lethal,int life,float remaining,int wing,int engine,int tank,int lastModule){
    #if JET_QA
    Debug.Log("DAMAGE_SEND to="+to+" me="+Me+" seat="+world.seats[to]+" meId="+id+" peerMatch="+peers.Any(p=>p.id==world.seats[to]));
    #endif
    if(to==Me){ApplyDamage(amount,lethal,remaining,life,wing,engine,tank,lastModule);return;}
    if(world.seats[to]>0)peers.Find(p=>p.id==world.seats[to])?.Send(new Msg{cmd="damage",a=amount,b=lethal?1:0,c=life,f=remaining,wing=wing,engine=engine,tank=tank,lastModule=lastModule});
 }
 bool Strike(int from,int to,int amount,string weapon=null,int targetLife=-1,string eventKey=null){
    if(from<0||from>=TotalPilots||to<0||to>=TotalPilots||from==to)return false;
    var attacker=JetSpec.Fleet[Mathf.Clamp(world.jets[from].model,0,JetSpec.Fleet.Length-1)];
    if(weapon==null)weapon=amount==attacker.gunDamage?"gun":amount==attacker.missileDamage&&attacker.missileDamage>0?"missile":"";
    if(weapon=="gun"){if(amount!=attacker.gunDamage)return false;}
    else if(weapon=="missile"){if(attacker.missileDamage<=0||amount!=attacker.missileDamage)return false;}
    else return false;
    var t=world.jets[to];if(t.dead||t.ground||t.foot||t.hp<=0)return false;
    int life=targetLife>=0?targetLife:t.life;if(t.life!=life)return false;
    if(eventKey!=null&&!resolvedHits.Add(eventKey))return false;
    bool hostile=from/TeamSize!=to/TeamSize;
    if(hostile){
        if(lastTarget[to]>=0&&lastTarget[to]/TeamSize==from/TeamSize&&world.time-lastTargetAt[to]<=10f){
            if(from==Me)matchProtections++;
            BattleReport.Protect(from,to,lastTarget[to],world.time);
        }
        lastTarget[from]=to;lastTargetAt[from]=world.time;
        lastAttacker[to]=from;lastHitAt[to]=world.time;
    }
    t.hp-=amount;bool kill=t.hp<=0;
    int changed=ApplyModuleDamage(t,weapon);
    BattleReport.Hit(from,to,amount,t.hp,t.life,world.time,weapon);
    DeliverDamage(to,amount,kill,t.life,t.hp,t.wing,t.engine,t.tank,changed);
    if(!kill){if(hostile)assistAt[to*TotalPilots+from]=world.time;return true;}
    if(hostile){
        for(int k=0;k<TotalPilots;k++)if(k!=from&&k/TeamSize!=to/TeamSize&&assistAt[to*TotalPilots+k]>0f&&world.time-assistAt[to*TotalPilots+k]<=10f)
            GrantAssist(k,to,from);
    }
    ClearAssists(to);
    t.dead=true;respawn[to]=7;
    if(!TrainingMatch){
        bool ally=from/TeamSize==to/TeamSize;
        if(!ally){world.victories[from]++;world.losses[to]++;if(from<TeamSize)world.blue+=100;else world.red+=100;}
        Event(from,"pay",ally?-100:250);
        BattleReport.Kill(from,to,t.life,world.time);
    }
    return true;
 }
 public bool Enemy(Transform v)=>System.Array.IndexOf(visual,v)/TeamSize!=Me/TeamSize;
 public void Impact(Transform victim,int damage,string weapon){
    int k=System.Array.IndexOf(visual,victim);if(k<0)return;
    int life=world.jets[k].life;
    if(Host)Strike(Me,k,damage,weapon,life);
    else server.Send(new Msg{cmd="hit",a=k,b=damage,c=life,key=weapon,d=++attackSeq});
 }
 public void ReportEnvironmentLoss(float amount,bool lethal){
    if(!Live)return;
    if(amount>0||lethal)returnAwardedThisDamage=false;
    if(amount>0)TriggerDamageFlash(amount);
    if(Host){world.jets[Me].hp=jet.Health;world.jets[Me].dead=jet.Crashed;return;}
    server.Send(new Msg{cmd="env",f=Mathf.Max(0,amount),b=lethal?1:0,c=world.jets[Me].life,d=++envSeq});
 }
 public void PlayerRepaired(){
    if(!Live)return;
    if(Host){
        var t=world.jets[Me];t.model=desk.Current;t.hp=MaxHpOf(desk.Current);t.wing=t.engine=t.tank=0;t.roll=0;t.lastModule=-1;lastAttacker[Me]=-1;lastHitAt[Me]=0;
    }else server.Send(new Msg{cmd="repair",c=world.jets[Me].life});
 }
 public bool CanEject=>Live&&!Ejected&&!jet.OnFoot&&!jet.Grounded&&!jet.Crashed&&transform.position.y>=MinEjectHeight;
 void ResolveEjection(int seat,int life){
    var t=world.jets[seat];if(t.dead||t.life!=life)return;
    int from=lastAttacker[seat];
    if(from>=0&&from<TotalPilots&&from!=seat&&from/TeamSize!=seat/TeamSize&&world.time-lastHitAt[seat]<=EjectCreditWindow){
        world.victories[from]++;world.losses[seat]++;if(from<TeamSize)world.blue+=100;else world.red+=100;
        Event(from,"pay",250);BattleReport.Kill(from,seat,life,world.time);
    }
    t.dead=true;t.hp=0;lastAttacker[seat]=-1;lastHitAt[seat]=0;ClearAssists(seat);
 }
 public bool TryEject(){
    if(!CanEject)return false;
    int life=world.jets[Me].life;
    selfReturnEligible=jet.Health<jet.MaxHealth-.01f||jet.WingDamage>0||jet.EngineDamage>0||jet.TankDamage>0||(lastAttacker[Me]>=0&&world.time-lastHitAt[Me]<=30f);
    landedInWater=false;
    if(Host)ResolveEjection(Me,life);else server.Send(new Msg{cmd="eject",c=life});
    AbandonedModel=desk.Current;
    Ejected=true;Parachuting=true;ejectHold=0;death=0;
    Vector3 start=transform.position+Vector3.up*.35f;
    jet.EjectWreck();jet.OnFoot=true;
    crew.BeginParachute(start);
    info="已弹射 · 控伞落向陆地或海面";toast=2.2f;
    return true;
 }
 public void PilotLanded(bool water=false){Parachuting=false;landedInWater=water;}
 public void OnHomeReturn(){
    Ejected=false;Parachuting=false;ejectHold=0;RescuePending=false;RescueWait=RescueHold=0;AbandonedModel=-1;
    selfReturnEligible=false;landedInWater=false;returnAwardedThisDamage=false;
    if(crew)crew.CleanupTransient();
 }
 public bool CanStartRescue=>Live&&Ejected&&crew.Active&&!Parachuting&&!crew.AtFriendlyBase&&!RescuePending;
 public bool TryStartRescue(){
    if(!CanStartRescue)return false;
    RescuePending=true;RescueWait=RescueWaitSeconds;RescueHold=0;
    info="救援已呼叫 · 等待返回主场（不获归航奖励）";toast=2.5f;
    return true;
 }
 void HandleRescue(float dt){
    if(!Ejected||!crew.Active||Parachuting||InMenu){RescueHold=0;return;}
    if(RescuePending){
        RescueWait-=dt;
        if(RescueWait<=0){
            RescuePending=false;RescueWait=RescueHold=0;desk.ReturnHome();
            info="救援抵达 · 已返回主场";toast=2.5f;
        }
        return;
    }
    if(crew.AtFriendlyBase){RescueHold=0;return;}
    if(Input.GetKey(KeyCode.R)){
        RescueHold+=dt;
        if(RescueHold>=RescueHoldSeconds){RescueHold=0;TryStartRescue();}
    }else RescueHold=0;
 }
 public bool ClaimBackup(){
    if(!CanClaimBackup)return false;
    var depot=crew.AtArmory;if(!depot)return false;
    Vector3 parking=new Vector3(depot.position.x+48f,10.15f,depot.position.z);
    if(!desk.RestoreBackup(AbandonedModel,parking,Home>WorldLayout.CenterZ?180f:0f))return false;
    if(selfReturnEligible){matchReturns++;Reward(SelfReturnReward,"self_return");}
    if(landedInWater)matchMedals|=4;
    Ejected=false;Parachuting=false;RescuePending=false;RescueWait=RescueHold=0;ejectHold=0;
    selfReturnEligible=false;landedInWater=false;returnAwardedThisDamage=false;
    Tell("已领取 JET 0"+(AbandonedModel+1)+" 同型备用机");
    return true;
 }
 void HandleEjectInput(){
    if(Ejected||jet.OnFoot||jet.Grounded||jet.Crashed||InMenu||panel!=0||desk.Open){ejectHold=0;return;}
    if(Input.GetKey(EjectKey)&&transform.position.y>=MinEjectHeight){
        ejectHold+=Time.deltaTime;
        if(ejectHold>=EjectHoldSeconds){ejectHold=0;TryEject();}
    }else ejectHold=0;
 }
 Plane Self()=>new Plane{p=transform.position,rot=transform.eulerAngles,person=crew.Position,jump=crew.Airborne,face=crew.Facing,walking=crew.Active && (Input.GetAxisRaw("Vertical")!=0||Input.GetAxisRaw("Horizontal")!=0),foot=crew.Active,dead=jet.Crashed,ground=jet.Grounded,model=desk.Current,hp=jet.Health,wing=jet.WingDamage,engine=jet.EngineDamage,tank=jet.TankDamage,roll=world.jets[Me].roll,lastModule=world.jets[Me].lastModule};
 readonly bool[] botCut=new bool[TotalPilots],botOverheated=new bool[TotalPilots];
 readonly float[] botHeat=new float[TotalPilots],botAamWait=new float[TotalPilots];
 readonly float[] botFlareWait=new float[TotalPilots],clientFlareAt=new float[TotalPilots];
 void Bot(int i,float dt){
    var a=world.jets[i];
    if(a.dead){if((respawn[i]-=dt)<=0)Spawn(i);return;}
    if(GroundDuty(i,a,dt))return;
    var pilot=bots[i];
    var spec=JetSpec.Fleet[a.model];
    int target=-1;float d=1e6f;
    for(int j=0;j<TotalPilots;j++){
        var b=world.jets[j];if(j/TeamSize==i/TeamSize || b.dead || b.ground || b.foot)continue;
        float dist=(b.p-a.p).magnitude;if(dist<d){d=dist;target=j;}
    }
    var q=Quaternion.Euler(a.rot);
    Vector3 aim=target<0?new Vector3(Mathf.Sin(world.time*.1f+i)*625,230,7000+450*Mathf.Cos(world.time*.1f+i)):world.jets[target].p;
    Vector3 delta=aim-a.p;
    if(a.p.y<=Airspace.RestartHeight)botCut[i]=false;
    float terrain=0f;if(Physics.Raycast(a.p+Vector3.up*30,Vector3.down,out var groundHit,3000f))terrain=groundHit.point.y;
    if(a.p.y-terrain<120f)delta.y=Mathf.Max(200f,delta.magnitude);
    if(a.p.y<90)delta.y=Mathf.Max(200,delta.magnitude);
    float wingFactor=a.wing>=2?.65f:a.wing==1?.82f:1f;
    if(delta.sqrMagnitude>1)q=Quaternion.RotateTowards(q,Quaternion.LookRotation(delta),dt*spec.turn*(.78f+.16f*world.diff)*(1+.04f*pilot.parts[2])*wingFactor);
    if(botCut[i])q=Quaternion.Euler(32,q.eulerAngles.y,0);
    float engineFactor=a.engine>=2?.55f:a.engine==1?.80f:1f;
    float goalSpeed=(target>=0 && d>650 && a.engine<2?spec.boost*(1+.02f*pilot.parts[0]):spec.cruise)*engineFactor;
    if(pilot.fuel<=0f)goalSpeed=0f;
    pilot.speed=Mathf.MoveTowards(pilot.speed,goalSpeed,dt*spec.accel);
    a.p+=q*Vector3.forward*dt*pilot.speed;
    float fuelUse=dt*(pilot.speed>spec.cruise*1.05f?1/180f:1/300f)+(a.tank>0?dt*(a.tank>=2?JetFlight.TankHeavyLeak:JetFlight.TankLightLeak):0f);
    pilot.fuel=Mathf.Max(0f,pilot.fuel-fuelUse);
    if(a.p.y>=Airspace.Ceiling){a.p.y=Airspace.Ceiling;botCut[i]=true;}
    if(Airspace.Limit(ref a.p,out float inward))q=Quaternion.Euler(q.eulerAngles.x,inward,0);
    a.rot=q.eulerAngles;
    if(pilot.flares>0 && world.time>=botFlareWait[i] && visual[i] && w.IsGuidedAt(visual[i])){
        pilot.flares--;botFlareWait[i]=world.time+1.2f;
        BroadcastEffect("burst",i,5);
    }
    cooldown[i]-=dt;
    float angle=target>=0?Vector3.Angle(q*Vector3.forward,delta):180f;
    float heatRate=JetWeapons.GunHeatRate(a.model),coolRate=JetWeapons.GunCoolRate(a.model);
    bool wantsGun=target>=0&&d<470&&angle<9&&pilot.gun!=0&&!(heatRate>0&&botOverheated[i]);
    if(heatRate>0){
        if(wantsGun){
            botHeat[i]=Mathf.Min(1,botHeat[i]+heatRate*dt);
            if(botHeat[i]>=1)botOverheated[i]=true;
        }else{
            botHeat[i]=Mathf.Max(0,botHeat[i]-coolRate*dt);
            if(botOverheated[i]&&botHeat[i]<=JetWeapons.OverheatRecovery)botOverheated[i]=false;
        }
    }
    if(target>=0 && d<470 && angle<9 && cooldown[i]<=0){
        bool fired=false;
        if(world.seats[target]!=0 && pilot.missiles!=0 && world.time>=launchAt[i] && world.time>=botAamWait[i] && d>270){
            if(pilot.missiles>0)pilot.missiles--;
            launchAt[i]=world.time+28-5*world.diff;
            botAamWait[i]=world.time+(spec.aam<0?JetWeapons.UnlimitedMissileCooldown:0f);
            Event(target,"aam",i);
            fired=true;
        }else if(wantsGun&&!(heatRate>0&&botOverheated[i])){
            if(pilot.gun>0)pilot.gun--;
            BroadcastEffect("fire",i,target);
            if(Random.value<.28f+.19f*world.diff+.035f*pilot.parts[1])Strike(i,target,JetSpec.Fleet[a.model].gunDamage,"gun");
            fired=true;
        }
        if(fired)cooldown[i]=.72f-.17f*world.diff;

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
            b.SetColor("_Color",m=="Snow"?(index<TeamSize?Color.white:Color.gray):(index<TeamSize?new Color(.035f,.45f,.76f):new Color(.86f,.095f,.034f)));r.SetPropertyBlock(b,k);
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
    Vector2 pad=i==0?WorldLayout.Fuels[k]:WorldLayout.Smalls[k];
    Vector3 center=new Vector3(pad.x,8,pad.y);
    for(int n=0;n<80;n++){
        var p=center+new Vector3(Random.Range(-92f,92.5f),1.6f,Random.Range(-145f,145.5f));
        if(Physics.Raycast(p+Vector3.up*20,Vector3.down,out var h,25) && h.collider.name=="Field" && !Physics.CheckSphere(p,1.35f,~0))return p;
    }
    return center+new Vector3(9,2,17.5f);
 }
 void Pick(int seat,int i){
    if(i<0||i>1||world.balls[i]==Vector3.zero)return;
    var a=world.jets[seat];
    if(!a.foot || Vector3.Distance(a.person,world.balls[i])>4)return;
    world.balls[i]=Vector3.zero;world.change[i]=world.time+90;
    if(orb[i])orb[i].gameObject.SetActive(false);
    BattleReport.Orb(seat,i,world.time);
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
    if(damageFlash>0f)damageFlash=Mathf.Max(0f,damageFlash-Time.unscaledDeltaTime*1.55f);
    if(page==0 && panel==3 && Input.GetKeyDown(KeyCode.Escape))BackSettings();
    if(page==1||page==2||page==3)Network();
    if(page==2 && Input.GetKeyDown(KeyCode.Escape) && !desk.Open && !wasDesk && panel==0){
        if(minimapOpen){minimapOpen=false;return;}
        panel=3;Cursor.lockState=CursorLockMode.None;return;
    }
    if(page==2 && Input.GetKeyDown(KeyCode.M) && panel==0 && !desk.Open && world.time>1.1f)ToggleMinimap();
    wasDesk=desk.Open;
    #if JET_QA
    if(test){
        if(page==1 && Host && peers.Any(p=>p.id>0)){Seat(1,Enumerable.Range(TeamSize,TeamSize).First(j=>world.seats[j]==0));Begin();}
        if(page==2 && world.time>(Host?4:2)){
            bool firstBlocked=desk.Available && !desk.Equip(1) && Wallet==StartingCash;
            w.Score=500; // QA-only top-up after checking the real starting balance
            bool ok=firstBlocked && desk.Equip(1) && Wallet==500-FleetDesk.cost[1] && desk.Equip(0) && desk.Equip(1) && Wallet==500-FleetDesk.cost[1];
            Debug.Log("TEST equip "+ok+" firstBlocked "+firstBlocked+" spawn "+transform.position+" seats "+string.Join(",",world.seats));
            var ball=Location(0);
            world.jets[Me]=Self();world.jets[Me].person=ball;world.balls[0]=ball;
            Pick(Me,0);Pick(Me,0);
            Debug.Log("TEST pickup "+(Wallet==500-FleetDesk.cost[1]+200)+" "+ball);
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
    if(page!=2){minimapOpen=false;Cursor.lockState=CursorLockMode.None;return;}
    if(InMenu && crew.Active){
        if(Parachuting)crew.Chute(Vector2.zero,Time.deltaTime);else crew.Walk(Vector2.zero,false,Time.deltaTime);
    }
    float dt=Time.deltaTime;toast-=dt;
    if(Host){
        world.time+=dt;
        var previous=world.jets[Me];var meNow=Self();
        if(previous.dead&&!meNow.dead&&meNow.ground){
            meNow.life=previous.life+1;meNow.roll=0;meNow.lastModule=-1;meNow.wing=meNow.engine=meNow.tank=0;
            lastAttacker[Me]=-1;lastHitAt[Me]=0;ClearAssists(Me);returnAwardedThisDamage=false;
        }else{
            meNow.life=previous.life;meNow.roll=previous.roll;meNow.lastModule=previous.lastModule;
        }
        world.jets[Me]=meNow;
        if(world.time>=Duration){End();Snapshot();return;}
        Dispatch();
        if(TrainingMatch)UpdateTraining(dt);else for(int i=0;i<TotalPilots;i++)if(world.seats[i]==0)Bot(i,dt);
    }
    if(type[Me]!=desk.Current){Paint(transform.GetChild(0),Me);type[Me]=desk.Current;}
    for(int i=0;i<TotalPilots;i++)if(i!=Me)Show(i);
    if(jet.Crashed){if(!Ejected){death+=dt;if(death>6){desk.ReturnHome();death=0;}}}else death=0;
    if(!Ejected)HandleEjectInput();
    if(Ejected)HandleRescue(dt);
    if(!Host)ClientBotFlares();
    if(rookieCoach&&!jet.Grounded&&!jet.OnFoot)rookieCoach=false;
    hint="";Balls();Sites();
    if(minimapOpen&&(panel!=0||desk.Open))minimapOpen=false;
    BattleReport.Observe(world);
 }
 void ClientBotFlares(){
    for(int i=0;i<TotalPilots;i++)if(world.seats[i]==0&&visual[i]&&world.time>=clientFlareAt[i]&&w.IsGuidedAt(visual[i])){
        clientFlareAt[i]=world.time+1.2f;server.Send(new Msg{cmd="botflare",a=i});
    }
 }
}

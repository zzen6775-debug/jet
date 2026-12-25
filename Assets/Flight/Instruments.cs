using UnityEngine;
public partial class Sortie {
 ChaseView chase;
 void TriggerDamageFlash(float amount){
    if(amount<=0f)return;
    float ratio=amount/Mathf.Max(1f,jet.MaxHealth);
    damageFlash=Mathf.Max(damageFlash,Mathf.Clamp(.55f+.55f*Mathf.Clamp01(ratio*3.5f),.55f,1f));
    DamageFlashTriggers++;
 }
 void DrawDamageFlash(){
    if(damageFlash<=0f)return;
    float pulse=.88f+.12f*Mathf.Sin(Time.unscaledTime*48f);
    Pic(damageVignette,0,0,1280,720,new Color(1f,.18f,.12f,Mathf.Clamp01(damageFlash)*pulse));
    DamageFlashDraws++;
 }
 void ClockBar(){
    int secs=Mathf.Max(0,Mathf.CeilToInt(Duration-world.time));
    bool last=secs<=180;
    RoundBox(458,25,370,47,new Color(0,0,0,.20f));
    RoundBox(455,20,370,47,Alpha(deep,.90f));
    Box(455,20,5,47,aqua);Box(820,20,5,47,coral);
    Txt(514,30,"蓝   "+world.blue,18,true,aqua,true);
    Txt(766,30,world.red+"   红",18,true,coral,true);
    Txt(640,last?18:22,$"{secs/60:00}:{secs%60:00}",last?29:25,true,last?gold:ivory,true);
    Box(460,65,360*Mathf.Clamp01(1-world.time/Duration),2,Alpha(ivory,.52f));
    if(last){
        Box(455,20,370,3,gold);Box(455,64,370,3,gold);
        int diff=Mathf.Abs(world.blue-world.red);
        Txt(640,68,"最后 3 分钟   ·   分差 "+diff,15,true,gold,true);
    }
 }
 void Gauge(float x,float y,string title,float v,Color accent){
    Txt(x,y,title,15,false,mist);
    Txt(x+167,y,Mathf.CeilToInt(v*100)+"%",15,true,v<.2f?coral:ivory,true);
    Box(x,y+31,191,6,blue);Box(x,y+31,191*Mathf.Clamp01(v),6,v<.2f?coral:accent);
    for(int i=1;i<5;i++)Box(x+i*38,y+31,2,6,deep);
 }
 void Prompt(string msg,float y,Color? c=null){
    if(string.IsNullOrEmpty(msg))return;
    float width=Mathf.Clamp(msg.Length*18+60,245,595);
    RoundBox(640-width/2+3,y+5,width,43,new Color(0,0,0,.22f));
    RoundBox(640-width/2,y,width,43,Alpha(deep,.91f));
    Box(640-width/2+5,y+8,3,27,c??gold);
    Txt(640,y+4,msg,17,true,c??ivory,true);
 }
 string GroundHint(){
    if(Live&&CanClaimBackup)return "E    领取 "+"JET 0"+(AbandonedModel+1)+" 同型备用机";
    if(Live&&RescuePending)return "救援请求中    ·    等待 "+Mathf.CeilToInt(RescueWait)+" 秒返回主场";
    if(crew.Position.y<=0)return "游泳中    /    Shift  快速游泳";
    if(crew.Carrying){
        if(crew.AtPort)return jet.Fuel>=1?"已加满    /    Q  收起油枪":"按住 E 加油    /    Q  收起油枪";
        return "靠近座舱旁的金色油口    /    Q  收起油枪";
    }
    if(crew.CanRepair)return crew.Repairing?$"抢修中 {Mathf.RoundToInt(crew.RepairProgress*100)}%    /    松开 E 中止":"按住 E 抢修机体与模块    /    约 6 秒";
    if(Live&&Ejected&&!Parachuting){
        if(crew.AtFriendlyBase)return "前往友方武器库    按 E 领取同型备用机";
        return "长按 R 呼救    /    等待救援返回主场";
    }
    if(desk.Available)return w.Full?"H    机库  ·  购买或换装":"H    进入机库      /      按住 E 补弹";
    if(crew.AtDepot)return w.Full?"弹药已满":"按住 E 补弹";
    if(crew.ByPump)return "E    取下油枪";
    if(crew.NearJet)return "F    登机";
    return "";
 }
 static string DamageWord(int d)=>d>=2?"重伤":d==1?"轻损":"完好";
 Color DamageTone(int d)=>d>=2?coral:d==1?gold:aqua;
 void Instruments(){
    if(!chase)chase=view.GetComponent<ChaseView>();
    if(!jet.Crashed)FlightOverlay(unit);
    var friend=Me<TeamSize?aqua:coral;
    Card(28,22,231,53,friend,.90f,42f);
    Txt(46,29,"PILOT  0"+(Me%TeamSize+1)+"   /   "+(Me<TeamSize?"ALPHA":"BRAVO"),10,false,friend,true);
    Txt(46,43,roles[desk.Current]+"   /   JET 0"+(desk.Current+1),17,false,ivory,true);
    Card(1027,22,225,53,gold,.90f,42f);
    Txt(1047,29,"SCORE",10,false,gold,true);Txt(1047,44,"个人积分",12,false,mist);
    Txt(1196,27,Wallet.ToString(),24,true,ivory,true);
    if(jet.Crashed&&!Ejected){
        Pic(vertical,-800,270,2880,750,Alpha(deep,.83f));
        Txt(640,303,"战机损毁",37,true,ivory,true);Prompt("返回基地   "+Mathf.CeilToInt(6-death)+" s",382,gold);
        return;
    }
    if(toast>0)Prompt(info,122,gold);
    if(Time.time<damageNoticeUntil)Prompt(damageNotice,166,(jet.WingDamage>=2||jet.EngineDamage>=2||jet.TankDamage>=2)?coral:gold);
    if(Ejected){
        if(Parachuting){
            Card(28,526,231,165,aqua,.91f,40f);
            Txt(47,539,"伞降中",24,false,ivory,true);
            Txt(47,581,"高度    "+Mathf.Max(0,crew.Position.y).ToString("0")+" m",17,false,aqua,true);
            Gauge(47,625,"体力",crew.Stamina/100,aqua);
            Prompt("A/D 转向    ·    W 俯冲加速    ·    S 拉平缓降",563);
            return;
        }
        Card(28,552,231,139,aqua,.91f,40f);
        Gauge(47,562,"体力",crew.Stamina/100,aqua);
        Txt(47,614,"已弃机  ·  飞行员存活",16,false,ivory,true);
        string line=RescuePending?"等待救援  "+Mathf.CeilToInt(RescueWait)+" s":CanClaimBackup?"按 E 领取同型备用机":crew.AtFriendlyBase?"前往友方武器库领备用机":crew.Position.y<=0?"游泳中  ·  长按 R 呼救":"长按 R 呼救  ·  等待回主场";
        Txt(47,647,line,15,false,aqua);
        return;
    }
    if(crew.Active){
        Card(28,552,231,139,aqua,.91f,40f);
        Gauge(47,562,"体力",crew.Stamina/100,aqua);Gauge(47,611,"燃油",jet.Fuel,gold);
        Txt(47,655,"机体完整度    "+Mathf.CeilToInt(100f*jet.Health/Mathf.Max(1f,jet.MaxHealth))+"%",14,false,ivory);
        string groundTip=hint;if(string.IsNullOrEmpty(groundTip))groundTip=RookieGroundTip();
        Prompt(!string.IsNullOrEmpty(groundTip)?groundTip:GroundHint(),563);
        if(crew.RepairProgress>0)Box(518,604,244*crew.RepairProgress,4,aqua);
        if(w.RearmProgress>0)Box(518,604,244*w.RearmProgress,4,gold);
        return;
    }
    Card(28,526,231,177,aqua,.91f,40f);
    Txt(47,536,$"{jet.Speed*3.6f:0}",32,false,ivory,true);
    Txt(121,550,"km/h",14,false,mist);Txt(197,545,jet.PowerCut?"熄火":jet.Braking?"制动":jet.Boosting?"加力":jet.Grounded?"滑行":"巡航",16,true,gold,true);
    Gauge(47,587,"机体",jet.Health/Mathf.Max(1f,jet.MaxHealth),aqua);Gauge(47,635,"燃油",jet.Fuel,gold);
    Txt(47,672,"翼 "+DamageWord(jet.WingDamage),13,false,DamageTone(jet.WingDamage));
    Txt(111,672,"发 "+DamageWord(jet.EngineDamage),13,false,DamageTone(jet.EngineDamage));
    Txt(175,672,"油 "+DamageWord(jet.TankDamage),13,false,DamageTone(jet.TankDamage));
    Card(1027,526,225,165,gold,.91f,40f);
    Txt(1047,538,"机枪",16,false,mist);Txt(1183,534,Count(w.Gun),21,true,w.Gun==0?coral:ivory,true);
    if(w.MaxGun<0){
        Txt(1047,558,w.Overheated?"过热 · 冷却中":"机炮热量",13,false,w.Overheated?coral:mist);
        Box(1147,563,85,5,blue);Box(1147,563,85*Mathf.Clamp01(w.Heat),5,w.Overheated?coral:gold);
    }
    bool cooling=w.MissileCooldown>0.01f;
    Txt(1047,579,"导弹",16,false,mist);Txt(1183,576,w.MaxMissiles==0?"未搭载":cooling?$"冷却 {w.MissileCooldown:0.0}s":Count(w.Missiles),18,true,w.MaxMissiles==0?mist:cooling?coral:ivory,true);
    Box(1047,615,184,3,blue);Box(1047,615,184*w.Lock,3,gold);
    Txt(1047,634,"热诱弹  C",15,false,mist);
    for(int i=0;i<5;i++)Box(1152+i*16,641,10,17,i<w.Flares?gold:blue,16);
    Card(28,81,231,43,mist,.82f,32f);Txt(46,85,$"海拔     {transform.position.y:0} m",18,false,ivory,true);
    if(jet.Grounded && jet.LandingLoss>0)Prompt($"重着陆   −{jet.LandingLoss:0} HP",177,coral);
    if(!jet.Grounded && transform.position.y<130){
        bool unsafeLanding=jet.LandingAngle>jet.safeAngle||jet.Speed*3.6f>jet.safeKmh;
        Card(28,130,231,79,unsafeLanding?coral:aqua,.86f,34f);
        Txt(46,136,$"下降角   {jet.LandingAngle:0.0}°  /  {jet.safeAngle:0}°",16,false,unsafeLanding?gold:aqua);
        Txt(46,169,$"着陆速度   ≤ {jet.safeKmh:0} km/h",15,false,ivory);
    }
    if(chase.Aiming){
        for(int i=-1;i<=1;i+=2){Box(634+i*19,359,12,2,ivory);Box(639,354+i*19,2,12,ivory);}
        void Marker(Vector3 p,float r,Color c){
            var v=view.WorldToScreenPoint(p);
            if(v.z<=0)return;
            float x=640+(v.x-Screen.width*.5f)/unit,y=360-(v.y-Screen.height*.5f)/unit;
            if(r==0){Box(x-4,y-4,8,8,deep);Box(x-2,y-2,4,4,gold);if(w.Hit<=0)return;r=9;}
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                Box(x+i*r-(i>0?9:0),y+j*r,10,2,c);Box(x+i*r,y+j*r-(j>0?9:0),2,10,c);
            }
        }
        Marker(transform.position+transform.forward*JetWeapons.SightRange,0,gold);
        if(w.Target)Marker(w.Target.position,Mathf.Lerp(42,18,w.Lock),w.Lock>=1?coral:aqua);
    }
    if(w.Incoming||w.RemoteWarning)Prompt("导弹来袭    /    C  释放热诱弹",76,coral);
    else if(w.Diverted)Prompt("已诱骗来袭导弹",76,aqua);
    else if(w.Target)Prompt(w.Lock>=1?"已锁定   ·   松开右键发射":"锁定中",76,gold);
    if(Holding)Prompt("等待放行  ·  可按住 Shift 预加速",506);
    if(jet.Fuel<=0)Prompt("燃油耗尽  ·  发动机熄火",563,coral);
    else if(jet.Grounded)Prompt(jet.LiftReady?"W    抬头起飞      /      空格  刹车":$"按住 Shift 加速至 {jet.takeoffKmh:0} km/h   /   然后按 W 抬头",567);
    else if(w.Empty)Prompt("弹药不足    /    返回己方武器库补给",566);
    bool hotBar=jet.Grounded||world.time<60;
    RoundBox(258,649,764,42,Alpha(deep,hotBar?.86f:.61f));
    Txt(640,655,"左键 机枪  ·  右键 锁定  ·  中键 环视  ·  C 热诱弹  ·  "+EjectKeyName+" 弹射  ·  M 地图  ·  Tab 战况  ·  Esc 菜单",13,true,Alpha(ivory,hotBar?1f:.82f),true);
 }
}

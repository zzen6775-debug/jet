using UnityEngine;
public partial class Sortie {
 ChaseView chase;
 void ClockBar(){
    int secs=Mathf.Max(0,Mathf.CeilToInt(Duration-world.time));
    Box(455,20,370,47,Alpha(deep,.91f));
    Box(455,20,5,47,aqua);Box(820,20,5,47,coral);
    Txt(514,26,"蓝   "+world.blue,18,true,aqua,true);
    Txt(766,26,world.red+"   红",18,true,coral,true);
    Txt(640,23,$"{secs/60:00}:{secs%60:00}",24,true,secs>60?ivory:gold,true);
    Box(460,65,360*Mathf.Clamp01(1-world.time/Duration),2,Alpha(ivory,.52f));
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
    Box(640-width/2,y,width,43,Alpha(deep,.94f));
    Box(640-width/2,y,4,43,c??gold);
    Txt(640,y+4,msg,17,true,c??ivory,true);
 }
 string GroundHint(){
    if(crew.Position.y<=0)return "游泳中    /    Shift  快速游泳";
    if(crew.Carrying){
        if(crew.AtPort)return jet.Fuel>=1?"已加满    /    Q  收起油枪":"按住 E 加油    /    Q  收起油枪";
        return "靠近座舱旁的金色油口    /    Q  收起油枪";
    }
    if(desk.Available)return w.Full?"H    机库  ·  购买或换装":"H    进入机库      /      按住 E 补弹";
    if(crew.AtDepot)return w.Full?"弹药已满":"按住 E 补弹";
    if(crew.ByPump)return "E    取下油枪";
    if(crew.NearJet)return "F    登机";
    return "";
 }
 void Instruments(){
    if(!chase)chase=view.GetComponent<ChaseView>();
    if(!jet.Crashed)FlightOverlay(unit);
    var friend=Me<3?aqua:coral;
    Box(28,22,231,53,Alpha(deep,.9f));Box(28,22,4,53,friend);
    Txt(46,32,"0"+(Me%3+1)+"   /   "+(Me<3?"蓝方":"红方")+"    "+roles[desk.Current],18,false,ivory,true);
    Box(1027,22,225,53,Alpha(deep,.9f));Txt(1047,34,"积分",16,false,gold,true);
    Txt(1176,29,Wallet.ToString(),22,true,ivory,true);
    if(jet.Crashed){
        Pic(vertical,-800,270,2880,750,Alpha(deep,.83f));
        Txt(640,303,"战机损毁",37,true,ivory,true);Prompt("返回基地   "+Mathf.CeilToInt(6-death)+" s",382,gold);
        return;
    }
    if(toast>0)Prompt(info,122,gold);
    if(crew.Active){
        Box(28,552,231,139,Alpha(deep,.91f));
        Gauge(47,562,"体力",crew.Stamina/100,aqua);Gauge(47,611,"燃油",jet.Fuel,gold);
        Txt(47,655,"机体完整度    "+Mathf.CeilToInt(jet.Health)+"%",14,false,ivory);
        Prompt(hint!=""?hint:GroundHint(),563);
        if(w.RearmProgress>0)Box(518,604,244*w.RearmProgress,4,gold);
        return;
    }
    Box(28,526,231,165,Alpha(deep,.91f));
    Txt(47,536,$"{jet.Speed*3.6f:0}",32,false,ivory,true);
    Txt(121,550,"km/h",14,false,mist);Txt(197,545,jet.PowerCut?"熄火":jet.Braking?"制动":jet.Boosting?"加力":jet.Grounded?"滑行":"巡航",16,true,gold,true);
    Gauge(47,587,"机体",jet.Health/100,aqua);Gauge(47,635,"燃油",jet.Fuel,gold);
    Box(1027,526,225,165,Alpha(deep,.91f));
    Txt(1047,538,"机枪",16,false,mist);Txt(1183,534,Count(w.Gun),21,true,w.Gun==0?coral:ivory,true);
    Txt(1047,579,"导弹",16,false,mist);Txt(1183,576,w.MaxMissiles==0?"未搭载":Count(w.Missiles),18,true,w.MaxMissiles==0?mist:ivory,true);
    Box(1047,615,184,3,blue);Box(1047,615,184*w.Lock,3,gold);
    Txt(1047,634,"热诱弹  C",15,false,mist);
    for(int i=0;i<5;i++)Box(1152+i*16,641,10,17,i<w.Flares?gold:blue,16);
    Box(28,81,231,43,Alpha(deep,.8f));Txt(46,85,$"海拔     {transform.position.y:0} m",18,false,ivory,true);
    if(jet.Grounded && jet.LandingLoss>0)Prompt($"重着陆   −{jet.LandingLoss:0} HP",177,coral);
    if(!jet.Grounded && transform.position.y<130){
        bool unsafeLanding=jet.LandingAngle>jet.safeAngle||jet.Speed*3.6f>jet.safeKmh;
        Box(28,130,231,79,Alpha(deep,.85f));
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
    if(Holding)Prompt("等待前机起飞  ·  可按住 Shift",506);
    if(jet.Fuel<=0)Prompt("燃油耗尽  ·  发动机熄火",563,coral);
    else if(jet.Grounded)Prompt(jet.LiftReady?"W    抬头起飞      /      空格  刹车":$"Shift  加速至 {jet.takeoffKmh:0} km/h    /    停稳后 F 下机",567);
    else if(w.Empty)Prompt("弹药不足    /    返回己方武器库补给",566);
    if(jet.Grounded||world.time<60){
        Box(310,649,660,42,Alpha(deep,.86f));
        Txt(640,655,"左键  机枪      右键  锁定      中键  环视      空格  减速      Tab  战况      Esc  菜单",15,true,ivory);
    }
 }
}

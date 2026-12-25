using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
public partial class Sortie {
 readonly string[] names={"引擎","机枪","舵面","油箱","制动","热诱弹"};
 readonly string[] effects={"加速极速 +2%","微调弹道 +0.8°/秒","转向响应 +4%","耗油量 −6%","制动力 +8%","诱骗概率 +4%"};
 int mode,first=1,second=2,result;
 #if JET_QA
 [System.NonSerialized] public bool auditTab;
 #endif
 float spin,angle,startAngle,goal;
 string stake="50",hint="",outcome="";
 Font font;

 Texture2D wheel;
 Color ink=new Color(.023f,.065f,.108f,.97f),blue=Hex("1A3951"),gold=new Color(1,.71f,.19f),aqua=new Color(.34f,.9f,.93f);
 public static int Odds(int bet,int a,int b,int n){
    if(bet==0)return n==a?10:0;
    if(bet==3)return n==a||n==b?5:0;
    return n%2==(bet==1?1:0)?2:0;
 }
 public const int StakeCap=200, CloseBettingSeconds=180;
 public static int MaxStake(int wallet)=>Mathf.Min(StakeCap,Mathf.Max(0,wallet/4));
 void BuildSites(){
    WorldArt();
 }
 void Sites(){
    float dist=999,luck=999;
    if(crew.Active)foreach(var d in crew.armories){
        dist=Mathf.Min(dist,Vector3.Distance(crew.Position,d.position+new Vector3(86,0,-23)));
        luck=Mathf.Min(luck,Vector3.Distance(crew.Position,d.position+new Vector3(86,0,23)));
    }
    if(panel==0 && !crew.Carrying && Mathf.Min(dist,luck)<6){
        hint=dist<6?"E   配件商店":"E   幸运转盘";
        if(Input.GetKeyDown(KeyCode.E)){panel=dist<6?1:2;Cursor.lockState=CursorLockMode.None;}
    }
    if(panel!=0){
        Cursor.lockState=CursorLockMode.None;
        if(spin>0){
            spin=Mathf.Max(0,spin-Time.deltaTime);
            angle=Mathf.Lerp(startAngle,goal,1-Mathf.Pow(spin/3,3));
            if(spin==0){
                int prize=Odds(mode,first,second,result)*int.Parse(stake);
                w.Score=(int)System.Math.Min(int.MaxValue,(long)w.Score+prize);
                BattleReport.WagerSettled(activeWager,result,prize,w.Score,world.time);activeWager=0;
                outcome="开出 "+result+"    返还 "+prize+" 积分";
            }
        }else if(Input.GetKeyDown(KeyCode.Escape)){
            if(panel==3)BackSettings();else panel=0;
        }
    }
 }
 void Wheel(){
    if(!wheel){
        wheel=new Texture2D(440,440,TextureFormat.RGBA32,false);
        for(int i=0;i<440;i++)for(int j=0;j<440;j++){
            float dx=i-220,dy=j-220,r=Mathf.Sqrt(dx*dx+dy*dy);
            int k=Mathf.FloorToInt((Mathf.Atan2(dx,dy)*Mathf.Rad2Deg+378)/36);
            wheel.SetPixel(i,j,r>219?Color.clear:r>215||r<31&&r>24?gold:r>196||r<=24?deep:r>191?aqua:k%2==0?blue:new Color(.73f,.18f,.23f));
        }
        wheel.Apply();
    }
    Pic(wheel,198,181,384,384,Color.white,angle);
    for(int i=0;i<10;i++){float a=(i*36+angle)*Mathf.Deg2Rad;Txt(390+143*Mathf.Sin(a),354-143*Mathf.Cos(a),(i+1).ToString(),26,true);}
    for(int n=0;n<40;n++){
        float a=(n*9+angle)*Mathf.Deg2Rad;
        Box(387+179*Mathf.Sin(a),370-179*Mathf.Cos(a),6,6,n%4==0?gold:ivory,45);
    }
    Box(383,366,14,14,gold,45);
    Txt(390,146,"▼",33,true,gold);
    string[] bets={"单号 ×10","单数 ×2","双数 ×2","两号 ×5"};
    bool idle=spin<=0;
    for(int i=0;i<4;i++)if(Btn(633+i%2*180,185+i/2*56,169,bets[i],mode==i,idle))mode=i;
    if(mode==0||mode==3)for(int i=1;i<=10;i++){
        if(Btn(633+(i-1)%5*70,315+(i-1)/5*49,63,i.ToString(),i==first||mode==3&&i==second,idle,43)){
            if(mode==0){first=i;second=i%10+1;}else if(i!=first&&i!=second){first=second;second=i;}
        }
    }
    Txt(635,423,"投入积分");if(idle)stake=Field(756,419,225,stake,9);else Txt(760,423,stake);
    int cap=MaxStake(Wallet);
    bool closing=world.time>=Duration-CloseBettingSeconds;
    bool valid=int.TryParse(stake,out int amount)&&amount>0&&amount<=cap&&(long)Wallet+9L*amount<=int.MaxValue;
    if(Btn(633,481,350,idle?"转动":"转动中…",true,idle&&valid&&!closing)){
        w.Score-=amount;stake=amount.ToString();result=Random.Range(1,11);startAngle=angle%360;
        goal=1800-(result-1)*36;spin=3;outcome="";wagerId++;activeWager=wagerId;
        BattleReport.WagerPlaced(activeWager,mode,amount,w.Score,world.time);
    }
    string msg=outcome!=""?outcome:closing?"最后 3 分钟已封盘":valid?$"单注上限 {cap} 积分（余额 25%，最高 200）":"请输入 1–"+cap+" 的整数积分";
    Txt(635,544,msg,18,false,gold);
    Txt(635,581,"倍率包含本金 · 仅使用本局积分",15,false,aqua);
 }
 void Interface(){
    if(page==2 && panel==0 && !desk.Open && !minimapOpen && damageFlash>0f)DrawDamageFlash();
    if(page!=2 || panel!=0 || desk.Open)Box(-2000,-1000,5280,2720,new Color(.01f,.04f,.08f,page==0&&panel==0?0:page==1?.91f:.8f));
    if(page==0 && panel==3)Settings();
    else if(page==0)Title();
    else if(page==1)Lobby();
    else if(page==3)Results(true);
    else if(panel==3)Settings();
    else if(panel!=0){
        Card(128,79,1024,579,gold,.97f);Stripes(166,111,gold);
        Txt(213,96,panel==1?"配件商店":"幸运转盘",26,false,ivory,true);
        Txt(731,100,"积分   "+Wallet,20,false,gold,true);
        if(Btn(976,99,132,"关闭",false,spin<=0,42)){panel=0;return;}
        if(panel==2)Wheel();else Workshop();
    }else if(desk.Open)Hangar();
    else if(minimapOpen)MinimapOverlay();
    else if(Input.GetKey(KeyCode.Tab)
    #if JET_QA
        ||auditTab
    #endif
        )Results(false);
    else Instruments();
    if(page==2 && !desk.Open && !minimapOpen)ClockBar();
    if(page==2 && world.time<1.1f){
        float a=1-Mathf.SmoothStep(0,1,world.time/1.1f);
        Box(-2000,-2000,5500,5000,Alpha(deep,a));
        Box(-2000,0,5500,360*a,deep);Box(-2000,720-360*a,5500,360*a,deep);
        Txt(640,312,new[]{"群 岛 战 区","山 区 战 区","城 市 战 区"}[Mathf.Clamp(world.map,0,2)],35,true,Alpha(ivory,a),true);
        Txt(640,371,Me<TeamSize?"蓝方   /   主机场":"红方   /   主机场",19,true,Alpha(gold,a));
    }
 }
 Camera view;
 public int LastScreenAllies{get;private set;}
 public int LastScreenEnemies{get;private set;}
 void FlightOverlay(float scale){
    if(!view)view=FindObjectOfType<ChaseView>().GetComponent<Camera>();
    Vector2 center=new Vector2(640,360);
    Vector2 limits=new Vector2(Mathf.Min(Screen.width/(2*scale)-86f,310f),Screen.height/(2*scale)-91);
    Vector2[] markers=new Vector2[TotalPilots],dirs=new Vector2[TotalPilots],spots=new Vector2[TotalPilots];
    float[] meters=new float[TotalPilots];int[] seats=new int[TotalPilots];bool[] outs=new bool[TotalPilots];int count=0,allyCount=0,enemyCount=0;
    for(int i=0;i<TotalPilots;i++){
        var a=world.jets[i];
        if(i==Me || a.dead || !visual[i])continue;
        if(i/TeamSize!=Me/TeamSize)enemyCount++;else allyCount++;
        Vector3 target=a.foot?a.person+Vector3.up*2:a.p;
        var local=view.transform.InverseTransformPoint(target);
        Vector2 d=new Vector2(local.x,-local.y);
        d*=Screen.height/(2*scale*Mathf.Tan(view.fieldOfView*.5f*Mathf.Deg2Rad)*Mathf.Max(.01f,local.z));
        if(d.sqrMagnitude<.001f && local.z<=0)d=Vector2.down;
        float edge=Mathf.Max(Mathf.Abs(d.x)/limits.x,Mathf.Abs(d.y)/limits.y);
        bool outside=local.z<=0 || edge>1;
        Vector2 pt=center+(outside?d/edge:d);
        markers[count]=pt;dirs[count]=d;outs[count]=outside;seats[count]=i;
        meters[count]=Vector3.Distance(crew.Active?crew.Position:transform.position,target);count++;
    }
    LastScreenAllies=allyCount;LastScreenEnemies=enemyCount;
    int placed=0;
    for(int t=0;t<count;t++){
        Vector2 pt=markers[t],d=dirs[t];int i=seats[t];
        bool enemy=i/TeamSize!=Me/TeamSize;Color tone=enemy?coral:aqua;
        float range=meters[t];string dist=range>=1000?$"{range/1000:0.0} km":$"{range:0} m";
        float y=Mathf.Clamp(pt.y-45,84,622),baseY=y;
        // Up to nine other aircraft can be close together on screen; stack labels
        // upward and avoid both placed labels and every marker cross/arrow.
        for(int attempt=0;attempt<16;attempt++){
            float candidate=baseY-32f*attempt;
            if(candidate<84f)break;
            bool clash=false;
            for(int p=0;p<placed;p++)if(Mathf.Abs(pt.x-spots[p].x)<140f&&Mathf.Abs(candidate-spots[p].y)<30f){clash=true;break;}
            for(int p=0;p<count&&!clash;p++)if(Mathf.Abs(pt.x-markers[p].x)<82f&&markers[p].y>candidate-12f&&markers[p].y<candidate+38f){clash=true;break;}
            y=candidate;if(!clash)break;
        }
        spots[placed++]=new Vector2(pt.x,y);
        RoundBox(pt.x-66,y,132,26,Alpha(deep,.78f));
        Txt(pt.x,y-2,$"{(enemy?"敌":"友")} {i%TeamSize+1}   {dist}",15,true,tone);
        if(outs[t]){
            Txt(pt.x,pt.y-19,"▲",22,true,tone,false,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg+90);
        }else if(enemy){
            Box(pt.x-5,pt.y-5,10,10,tone,45f);Box(pt.x-3,pt.y-3,6,6,deep,45f);
        }else{
            for(int side=-1;side<=1;side+=2){
                Box(pt.x-6+side*4,pt.y-5,12,2,tone,side*45);
                Box(pt.x-6+side*4,pt.y+3,12,2,tone,-side*45);
            }
        }
    }
    if(crew.Active && jet.Grounded){
        var spot=view.WorldToScreenPoint(transform.position+Vector3.up*3);
        if(spot.z>0){
            var pt=center+(new Vector2(spot.x-Screen.width*.5f,Screen.height*.5f-spot.y))/scale;
            if(Mathf.Abs(pt.x-640)<limits.x&&Mathf.Abs(pt.y-360)<limits.y){
                Box(pt.x-68,pt.y-27,136,28,ink);
                Txt(pt.x,pt.y-29,$"我的飞机  {Vector3.Distance(crew.Position,transform.position):0} m",15,true,gold);
            }
        }
    }
    if(crew.Active||jet.Grounded)return;
    float margin=Airspace.Margin(transform.position);
    string status=jet.PowerCut?$"超高 · 动力中断   /   降至 {Airspace.RestartHeight} m 恢复":
        transform.position.y>Airspace.Ceiling-200?$"接近限高   {Airspace.Ceiling} m":"";
    string wall=jet.TurningBack?"已触及边界 · 自动掉头":margin<225?$"距边界 {margin:0} m":"";
    if(status!=""){Box(420,180,440,34,ink);Txt(640,180,status,18,true,gold);}
    if(wall!=""){Box(465,218,350,34,ink);Txt(640,218,wall,18,true,gold);}
 }
 void Reload(){Shutdown();SceneManager.LoadScene(SceneManager.GetActiveScene().name);}
}

using System.Linq;
using UnityEngine;

public partial class Sortie {
 readonly string[] roles={"先锋","游隼","海矛","重锤","极光"};
 void Stripes(float x,float y,Color c,int count=3){
    for(int i=0;i<count;i++)Box(x+10*i,y,6,17,c,22);
 }
 void Title(){
    float left=640-Screen.width*.5f/unit,top=360-Screen.height*.5f/unit;
    float elapsed=Time.unscaledTime-arrive;
    float x=91-44*Mathf.Pow(1-Mathf.Clamp01(elapsed*1.8f),3);
    Box(left,top,138-left,720-2*top,Alpha(deep,.94f));
    Pic(shade,138,top,600,720-2*top,Alpha(deep,.94f));
    Pic(vertical,left,470,1280-2*left,250-top,Alpha(deep,.69f));
    Box(left,top+34,1,720-2*top-68,Alpha(ivory,.09f));
    Stripes(x+3,80,gold);Txt(x+45,74,new[]{"ISLAND   AIR   GROUP","ALPINE   AIR   GROUP","METRO   AIR   GROUP"}[Mathf.Clamp(world.map,0,2)],14,false,ivory,true);
    Txt(x+45,98,"SORTIE COMMAND  /  "+new[]{"ARCHIPELAGO THEATRE","ALPINE THEATRE","METRO THEATRE"}[Mathf.Clamp(world.map,0,2)],10,false,mist);
    Pic(logo,x-7,170,381,118,Alpha(deep,.7f));
    Pic(logo,x-7,162,381,118,ivory);
    Box(x+1,301,51,4,gold);Txt(x+69,279,new[]{"群  岛  空  战","山  地  空  战","城  市  空  战"}[Mathf.Clamp(world.map,0,2)],29,false,ivory,true);
    Txt(x+69,328,new[]{"ARCHIPELAGO COMBAT WING","ALPINE COMBAT WING","METRO COMBAT WING"}[Mathf.Clamp(world.map,0,2)],11,false,gold,true);
    Txt(x,353,"5 v 5     /     20:00     /     TEAM SORTIE",15,false,ivory);
    for(int j=0;j<2;j++){
        float y=429+76*j;
        var rect=new Rect(x,y,296,61);bool hot=rect.Contains(pointer);
        if(j==0){
            RoundBox(x+4,y+7,296,61,new Color(0,0,0,.30f));
            RoundBox(x,y,296,61,hot?Hex("FFD46A"):gold);
            Box(x+22,y+15,2,31,Alpha(deep,.48f));
            Txt(x+39,y+11,"开始",22,false,ink,true);
            Txt(x+110,y+20,"BEGIN SORTIE",12,false,Alpha(ink,.60f),true);
            float p=x+253+(hot?6:0);
            for(int sign=-1;sign<=1;sign+=2)Box(p,y+29+sign*4,13,3,deep,-sign*45);
        }else{
            RoundBox(x+4,y+7,296,61,new Color(0,0,0,.22f));
            RoundBox(x,y,296,61,hot?Alpha(blue,.96f):Alpha(deep,.62f));
            if(hot)Box(x+22,y+3,70,1,Alpha(aqua,.55f));
            Txt(x+30,y+11,"退出",22,false,ivory,true);
            Txt(x+103,y+20,"EXIT",11,false,mist,true);
        }
        if(Click(rect)){if(j==0)EnterLobbyFromTitle();else Application.Quit();}
    }
    SettingsButton();
    Box(x,639,1100,1,Alpha(ivory,.35f));
    Txt(x,650,new[]{"ARCHIPELAGO  /  本地单人  ·  局域网联机","ALPINE RANGE  /  本地单人  ·  局域网联机","METRO CITY  /  本地单人  ·  局域网联机"}[Mathf.Clamp(world.map,0,2)],13,false,ivory);
    Txt(1116,650,"JET 05  /  AURORA",13,false,ivory,true);
  }
 void Lobby(){
    Txt(70,25,"SORTIE BRIEFING   /   "+new[]{"ARCHIPELAGO THEATRE","ALPINE THEATRE","METRO THEATRE"}[Mathf.Clamp(world.map,0,2)],11,false,gold,true);
    Stripes(70,62,gold);
    Txt(118,39,"作战准备",35,false,ivory,true);
    Txt(388,50,"5 v 5    /    20:00",15,false,mist);
    Txt(590,16,"THEATRE   /   地图",10,false,mist,true);
    for(int i=0;i<3;i++)
        if(Btn(590+i*92,43,84,new[]{"群岛","山区","城市"}[i],world.map==i,Host||world.map==i,34)&&Host){
            world.map=i;PlayerPrefs.SetInt("JET_Map",i);PlayerPrefs.Save();Snapshot();
        }
    Txt(882,16,"TIME OF DAY   /   时段",10,false,mist,true);
    for(int i=0;i<3;i++)
        if(Btn(882+i*100,43,92,new[]{"白天","黄昏","夜晚"}[i],world.timeOfDay==i,Host||world.timeOfDay==i,34)&&Host){
            world.timeOfDay=i;PlayerPrefs.SetInt("JET_TimeOfDay",i);PlayerPrefs.Save();Snapshot();
        }
    Box(68,108,1144,1,Alpha(mist,.32f));
    Txt(69,118,"01",12,false,gold,true);
    Txt(99,115,"选择席位",20,false,ivory,true);
    Txt(410,123,"空缺席位将由 AI 飞行员补齐",14,false,mist);
    for(int team=0;team<2;team++){
        float x=69+team*313;var c=team==0?aqua:coral;
        RoundBox(x,173,298,46,Alpha(deep,.88f));Box(x+12,173,274,2,c);
        Txt(x+18,180,team==0?"蓝方    /    ALPHA":"红方    /    BRAVO",17,false,c,true);
        for(int j=0;j<TeamSize;j++){
            int slot=team*TeamSize+j,who=world.seats[slot];
            float y=222+43*j;var rect=new Rect(x,y,298,40);
            bool mine=who==id,empty=who==0,hot=empty&&rect.Contains(pointer);
            RoundBox(x,y,298,40,mine?c:hot?Hex("1D5872"):Alpha(Hex("0C2235"),.88f));
            if(!mine)Box(x+12,y+39,274,1,Alpha(ivory,.045f));
            Txt(x+18,y+7,"0"+(j+1),18,false,mine?ink:c,true);
            Box(x+65,y+9,1,22,Alpha(mine?ink:c,.37f));
            Txt(x+86,y+7,mine?(SignedIn==null?"我":ShortName(7)):empty?hot?"移至此处":"空位":FitName(PlayerLabel(slot),7),17,false,mine?ink:empty?mist:ivory,true);
            if(mine)Pic(faces[Portrait],x+253,y+5,30,30,Color.white);
            else if(empty){RoundBox(x+253,y+5,30,30,Alpha(ivory,.055f));Txt(x+268,y+2,"+",18,true,mist,true);}
            if(Click(rect,empty)){if(Host)Seat(id,slot);else server.Send(new Msg{cmd="seat",a=slot});}
        }
    }
    Txt(69,450,"02",12,false,gold,true);
    Txt(99,447,"人机难度",18,false,ivory,true);
    for(int i=0;i<3;i++){
        if(Btn(69+i*207,499,197,new[]{"简单","普通","困难"}[i],world.diff==i,Host||world.diff==i)&&Host){world.diff=i;Snapshot();}
    }
    for(int i=0;i<4;i++)if(Btn(69+i*139,558,132,new[]{"训练 · 提前量","训练 · 热诱弹","训练 · 迫降","训练 · 弹射"}[i],false,Host&&pending==null,38))
        StartTraining(i);
    Card(730,141,482,407,gold,.95f);
    Txt(763,157,"SQUAD LINK   /   LOCAL ROOM",11,false,gold,true);
    Txt(763,170,"局域网房间",22,false,ivory,true);Txt(1068,174,Host?"房主":"已加入",16,false,aqua);
    if(Host){
        if(Btn(763,228,416,"生成邀请码  ·  复制到剪贴板",true,pending==null&&world.seats.Contains(0)))Invite();
        Txt(765,287,invite==""?"每个邀请码可供一位队友加入":invite,16,false,invite==""?mist:gold);
        Box(763,332,416,1,Alpha(mist,.20f));
        Txt(764,349,"加入其他房间",16,false,ivory);
        entered=Field(763,388,282,entered,48);
        if(Btn(1059,388,120,"加入",false,pending==null&&!peers.Any(p=>p.id>0),46))Join();
        Txt(763,467,status==""?"输入房主提供的邀请码即可加入":status,15,false,aqua);
    }else{
        Txt(763,245,status,17,false,aqua);
        Txt(763,310,"可点击左侧空位更换阵营或席位",17,false,mist);
    }
    Txt(763,500,"昵称（仅本房间）",15,false,mist);
    if(!nickField.gameObject.activeSelf)nickField.text=myNickname;
    nickField.textComponent.fontSize=Mathf.RoundToInt(15*unit);
    RoundBox(905,492,274,40,nickField.isFocused?Alpha(Hex("16465F"),.97f):Alpha(Hex("0D293D"),.92f));
    Put((RectTransform)nickField.transform,905,492,274,40);
    Box(905,532,274,2,nickField.isFocused?aqua:blue);
    if(nickField.text!=myNickname){
        myNickname=nickField.text;
        if(Host){if(world.names==null)world.names=new string[TotalPilots];world.names[Me]=SanitizeName(myNickname);Snapshot();}
        else server.Send(new Msg{cmd="nick",name=myNickname});
    }
    if(Btn(69,607,177,"返回"))Reload();
    if(Btn(862,607,350,Host?"开始作战   ›":"等待房主开始",true,Host&&pending==null,56))Begin();
 }
 void Hangar(){
    Card(93,57,1094,606,gold,.97f);
    Txt(175,72,"HOME BASE   /   FLEET ARCHIVE",11,false,gold,true);
    Stripes(128,99,gold);Txt(175,82,"主基地  /  机库",26,false,ivory,true);
    Txt(849,88,"积分    "+Wallet,20,false,gold,true);
    if(Btn(1051,81,102,"关闭",false,true,44))desk.Close();
    for(int i=0;i<5;i++){
        float y=160+83*i;bool sel=desk.Selected==i;
        RoundBox(128,y,308,76,sel?Alpha(Hex("14425A"),.96f):Alpha(Hex("0C2235"),.74f));
        if(sel){Box(128,y+8,4,60,aqua);Box(148,y+74,268,1,Alpha(aqua,.4f));}
        Txt(148,y+5,"JET  0"+(i+1)+"     "+roles[i],19,false,sel?aqua:ivory,true);
        Txt(148,y+38,i==desk.Current?"当前战机":i<=desk.Owned?"已解锁":i>desk.Owned+1?"需先购买上一级":FleetDesk.cost[i]+" 积分",15,false,i==desk.Current?gold:mist);
        if(Click(new Rect(128,y,308,76)))desk.Select(i);
    }
    int k=desk.Selected;
    var spec=JetSpec.Fleet[k];
    RoundBox(471,142,660,316,Alpha(Hex("091A2A"),.36f));
    for(int i=0;i<16;i++)Box(471+i*44,150,1,300,Alpha(mist,.055f));
    for(int i=0;i<8;i++)Box(471,150+i*42,660,1,Alpha(mist,.055f));
    Pic(desk.previews[k],538,128,523,349,Color.white);
    Txt(482,456,$"巡航   {spec.cruise*3.6f:0} km/h       加力   {spec.boost*(1+.02f*lv[0])*3.6f:0} km/h       转向   {spec.turn*(1+.04f*lv[2]):0.#}°/s",18,false,ivory);
    Txt(482,490,$"机体   {spec.hp} HP       机炮   {spec.gunDamage} 伤害 / {Count(spec.gun)} 发",16,false,aqua);
    Txt(482,520,$"加速度   {spec.accel} m/s²       导弹   "+(spec.aam>0?$"{spec.missileDamage} 伤害 / {Count(spec.aam)} 枚":"未搭载"),16,false,aqua);
    Box(128,581,1026,1,Alpha(mist,.22f));
    Txt(129,600,"1 – 5   选机      /      Enter   确认      /      H   返回",16,false,mist);
    string caption=k==desk.Current?"已装备":k<=desk.Owned?"换装":k>desk.Owned+1?"需先购买上一级":desk.CanUse(k)?"购买并换装   ·   "+FleetDesk.cost[k]:"积分不足";
    if(Btn(833,595,320,caption,true,desk.CanUse(k)&&k!=desk.Current,48))desk.Equip(k);
 }
 static string Count(int n)=>n<0?"∞":n.ToString();
}

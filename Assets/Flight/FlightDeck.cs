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
    Stripes(x+3,80,gold);Txt(x+45,74,"ISLAND   AIR   GROUP",14,false,ivory,true);
    Pic(logo,x-7,170,381,118,Alpha(deep,.7f));
    Pic(logo,x-7,162,381,118,ivory);
    Box(x+1,301,51,4,gold);Txt(x+69,279,"群  岛  空  战",29,false,ivory,true);
    Txt(x,349,"3  v  3     /     计时空战     /     20 分钟",16,false,ivory);
    for(int j=0;j<2;j++){
        float y=429+76*j;
        var rect=new Rect(x,y,296,61);bool hot=rect.Contains(pointer);
        Box(x,y,296,61,j==0?(hot?Hex("FFDA7B"):gold):hot?blue:Alpha(deep,.77f));
        if(j==1)Box(x,y,4,61,hot?aqua:mist);
        Txt(x+26,y+11,j==0?"开  始":"退  出",22,false,j==0?ink:ivory,true);
        if(j==0||hot){
            float p=x+253+(hot?6:0);
            for(int sign=-1;sign<=1;sign+=2)Box(p,y+29+sign*4,13,3,j==0?deep:ivory,-sign*45);
        }
        if(Click(rect)){if(j==0)page=1;else Application.Quit();}
    }
    SettingsButton();
    Box(x,639,1100,1,Alpha(ivory,.35f));
    Txt(x,650,"群岛战区    /    本地单人  ·  局域网联机",14,false,ivory);
    Txt(1087,650,"JET   05     /     极光",14,false,ivory,true);
 }
 void Lobby(){
    Stripes(70,60,gold);
    Txt(118,38,"作战准备",35,false,ivory,true);
    Txt(865,48,"群岛战区      /      3 v 3      /      20 分钟",18,false,ivory);
    Box(68,108,1144,1,Alpha(mist,.46f));
    Txt(69,120,"选择席位",20,false,ivory,true);
    Txt(408,123,"空位将在开始时由人机补齐",15,false,ivory);
    for(int team=0;team<2;team++){
        float x=69+team*313;var c=team==0?aqua:coral;
        Box(x,173,298,50,ink);Box(x,173,298,3,c);
        Txt(x+18,182,team==0?"蓝方    /    ALPHA":"红方    /    BRAVO",17,false,c,true);
        for(int j=0;j<3;j++){
            int slot=team*3+j,who=world.seats[slot];
            float y=228+68*j;var rect=new Rect(x,y,298,63);
            bool mine=who==id,empty=who==0,hot=empty&&rect.Contains(pointer);
            Box(x,y,298,63,mine?c:hot?blue:Alpha(ink,.91f));
            Txt(x+18,y+12,"0"+(j+1),21,false,mine?ink:c,true);
            Box(x+65,y+17,1,29,Alpha(mine?ink:c,.37f));
            Txt(x+86,y+15,mine?(SignedIn==null?"我":ShortName(7)):empty?hot?"移至此处":"空位":"玩家 "+who,18,false,mine?ink:empty?mist:ivory,true);
            if(mine)Pic(faces[Portrait],x+243,y+10,42,42,Color.white);else if(empty)Txt(x+264,y+10,"+",24,true,mist);
            if(Click(rect,empty)){if(Host)Seat(id,slot);else server.Send(new Msg{cmd="seat",a=slot});}
        }
    }
    Txt(70,450,"人机难度",18,false,ivory,true);
    for(int i=0;i<3;i++){
        if(Btn(69+i*207,499,197,new[]{"简单","普通","困难"}[i],world.diff==i,Host||world.diff==i)&&Host){world.diff=i;Snapshot();}
    }
    Box(730,141,482,407,ink);Box(730,141,482,3,gold);
    Txt(763,167,"局域网房间",22,false,ivory,true);Txt(1068,172,Host?"房主":"已加入",16,false,aqua);
    if(Host){
        if(Btn(763,228,416,"生成并复制一次性邀请码",false,pending==null&&world.seats.Contains(0)))Invite();
        Txt(765,287,invite==""?"每个邀请码可供一位队友加入":invite,16,false,invite==""?mist:gold);
        Box(763,338,416,1,blue);
        Txt(764,349,"加入其他房间",16,false,ivory);
        entered=Field(763,388,282,entered,48);
        if(Btn(1059,388,120,"加入",false,pending==null&&!peers.Any(p=>p.id>0),46))Join();
        Txt(763,467,status==""?"请输入同一局域网内房主提供的邀请码":status,15,false,aqua);
    }else{
        Txt(763,245,status,17,false,aqua);
        Txt(763,310,"可点击左侧空位更换阵营或席位",17,false,mist);
    }
    if(Btn(69,607,177,"返回"))Reload();
    if(Btn(862,607,350,Host?"开始作战   ›":"等待房主开始",true,Host&&pending==null,56))Begin();
 }
 void Hangar(){
    Box(93,57,1094,606,ink);Box(93,57,1094,4,gold);
    Stripes(128,99,gold);Txt(175,83,"主基地  /  机库",26,false,ivory,true);
    Txt(849,88,"积分    "+Wallet,20,false,gold,true);
    if(Btn(1051,81,102,"关闭",false,true,44))desk.Close();
    for(int i=0;i<5;i++){
        float y=160+83*i;bool sel=desk.Selected==i;
        Box(128,y,308,76,sel?blue:Alpha(blue,.42f));
        if(sel)Box(128,y,4,76,aqua);
        Txt(148,y+5,"JET  0"+(i+1)+"     "+roles[i],19,false,sel?aqua:ivory,true);
        Txt(148,y+38,i==desk.Current?"当前战机":i<=desk.Owned?"已解锁":i>desk.Owned+1?"需先购买上一级":FleetDesk.cost[i]+" 积分",15,false,i==desk.Current?gold:mist);
        if(Click(new Rect(128,y,308,76)))desk.Select(i);
    }
    int k=desk.Selected;
    var spec=JetSpec.Fleet[k];
    for(int i=0;i<16;i++)Box(471+i*44,150,1,300,Alpha(mist,.07f));
    for(int i=0;i<8;i++)Box(471,150+i*42,660,1,Alpha(mist,.07f));
    Pic(desk.previews[k],538,128,523,349,Color.white);
    Txt(482,468,$"巡航   {spec.cruise*3.6f:0} km/h       加速   {spec.boost*(1+.02f*lv[0])*3.6f:0} km/h       转向   {spec.turn*(1+.04f*lv[2]):0.#}°/s",18,false,ivory);
    Txt(482,514,$"机枪   {Count(spec.gun)} 发            导弹   {Count(spec.aam)} 枚            加速度   {spec.accel} m/s²",18,false,aqua);
    Box(128,581,1026,1,blue);
    Txt(129,600,"1 – 5   选机      /      Enter   确认      /      H   返回",16,false,mist);
    string caption=k==desk.Current?"已装备":k<=desk.Owned?"换装":k>desk.Owned+1?"需先购买上一级":desk.CanUse(k)?"购买并换装   ·   "+FleetDesk.cost[k]:"积分不足";
    if(Btn(833,595,320,caption,true,desk.CanUse(k)&&k!=desk.Current,48))desk.Equip(k);
 }
 static string Count(int n)=>n<0?"∞":n.ToString();
}

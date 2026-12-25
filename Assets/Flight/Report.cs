using UnityEngine;

public partial class Sortie {
 void Results(bool final){
    if(!final)Box(-2000,-1000,5280,2720,Alpha(deep,.81f));
    Card(92,83,1096,554,ivory,.97f);
    Box(92,83,548,4,aqua);Box(640,83,548,4,coral);
    string msg=world.blue==world.red?"平局":world.blue>world.red?"蓝方获胜":"红方获胜";
    Txt(640,100,final?"AFTER ACTION REPORT   /   SORTIE DEBRIEF":"TACTICAL OVERVIEW   /   HOLD TAB",11,true,gold,true);
    Txt(640,118,final?msg:"战况总览",37,true,final?gold:ivory,true);
    Txt(640,173,final?"任务结束   /   个人结余   "+Wallet+" 积分":"计时空战    /    击落一架敌机得 100 分",17,true,mist);
    if(final){
        if(PilotStore.Current==null)Txt(640,201,"登录本机账号后记录最近十局、个人最佳与勋章",13,true,mist);
        else{
            var c=PilotStore.EnsureCareer();
            string badges="";
            if(c.lowFuelLandings>0)badges+="低油着陆 ";
            if(c.blackSmokeReturns>0)badges+="黑烟归航 ";
            if(c.swimReturns>0)badges+="落海游回 ";
            if(badges=="")badges="暂无";
            Txt(640,201,"最近十局 "+c.recent.Length+"/10   个人最佳 "+c.bestScore+"   勋章 "+badges,13,true,gold);
        }
    }
    for(int side=0;side<2;side++){
        int x=128+524*side;
        var team=side==0?aqua:coral;
        Txt(x,243,side==0?"蓝方    /    ALPHA":"红方    /    BRAVO",18,false,team,true);
        Txt(x+424,230,(side==0?world.blue:world.red).ToString(),32,true,team,true);
        Box(x+1,269,477,1,Alpha(team,.28f));
        Txt(x+18,274,"飞行员",14,false,mist);Txt(x+189,274,"战机",14,false,mist);
        Txt(x+341,274,"击落",14,true,mist);Txt(x+423,274,"被击落",14,true,mist);
        for(int row=0;row<TeamSize;row++){
            int i=side*TeamSize+row,y=298+45*row;
            var a=world.jets[i];
            RoundBox(x,y,477,40,i==Me?Hex("123B50"):Alpha(Hex("0B2132"),.78f));
            Box(x+10,y+6,3,28,Alpha(team,i==Me?1:.28f));
            string who=FitName(PlayerLabel(i),6);
            if(i==Me){Pic(faces[Portrait],x+23,y+5,30,30,Color.white);Txt(x+73,y+5,who,16,false,team,true);}
            else Txt(x+17,y+5,"0"+(row+1)+"    "+who,16,false,ivory,true);
            Txt(x+189,y+5,roles[a.model],16,false,ivory);
            Txt(x+341,y+4,world.victories[i].ToString(),18,true,team,true);
            Txt(x+423,y+4,world.losses[i].ToString(),18,true,ivory);
        }
    }
    if(final){
        if(Host&&!lostHost&&world.phase==2){
            if(Btn(128,548,334,"同房再来一局",true,true))Rematch();
        }else Txt(128,563,lostHost?"房主已退出 · 请返回主界面":"等待房主开始下一局…",16,false,mist);
        if(Btn(484,548,312,"返回主界面",false))Reload();
    }
    else Txt(640,530,"松开 Tab 返回作战",16,true,mist);
 }
 // One-bit silhouettes of the six items. Each group is a 9 x 9 sprite.
 static readonly int[][] glyphs={
    new[]{124,130,273,313,381,313,273,130,124},
    new[]{14,14,14,28,28,56,248,240,192},
    new[]{16,56,56,124,511,471,16,56,108},
    new[]{248,136,141,141,251,139,139,142,508},
    new[]{124,130,313,325,341,325,313,130,124},
    new[]{68,42,20,426,68,130,257,0,0}
 };
 Texture2D[] emblems=new Texture2D[6];
 void Icon(int i,float x,float y){
    if(!emblems[i]){
        var tx=new Texture2D(9,9,TextureFormat.RGBA32,false);tx.filterMode=FilterMode.Point;
        for(int v=0;v<9;v++)for(int u=0;u<9;u++)tx.SetPixel(u,8-v,(glyphs[i][v]&(1<<(8-u)))!=0?Color.white:Color.clear);
        tx.Apply();emblems[i]=tx;
    }
    Pic(emblems[i],x,y,27,27,aqua);
 }
 void Workshop(){
    for(int i=0;i<6;i++){
        int y=174+i*74,cost=PartPrice(lv[i]);
        Box(163,y-9,948,63,Alpha(blue,i%2==0?.52f:.28f));
        Icon(i,183,y+8);Txt(230,y+3,names[i],18,false,ivory,true);
        Txt(346,y+3,effects[i],17,false,mist);
        for(int j=0;j<5;j++)Box(584+j*34,y+13,28,14,j<lv[i]?gold:Hex("34536A"));
        Txt(796,y+3,lv[i]+" / 5",15,true,lv[i]==5?gold:ivory);
        if(Btn(866,y-1,226,lv[i]>=5?"已满级":cost+" 积分    升级",false,lv[i]<5 && Wallet>=cost,46))BuyPart(i);
    }
 }
 bool BuyPart(int i){
    if(i<0||i>5||lv[i]>=5)return false;
    int cost=PartPrice(lv[i]);if(Wallet<cost)return false;
    lv[i]++;w.Score-=cost;
    BattleReport.UpgradePart(i,lv[i],cost,Wallet,world.time);
    return true;
 }
}

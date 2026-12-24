using UnityEngine;

public partial class Sortie {
 void Results(bool final){
    if(!final)Box(-2000,-1000,5280,2720,Alpha(deep,.81f));
    Box(92,83,1096,554,Alpha(deep,.97f));
    Box(92,83,548,4,aqua);Box(640,83,548,4,coral);
    string msg=world.blue==world.red?"平局":world.blue>world.red?"蓝方获胜":"红方获胜";
    Txt(640,113,final?msg:"战况总览",35,true,final?gold:ivory,true);
    Txt(640,177,final?"任务结束   /   个人结余   "+Wallet+" 积分":"计时空战    /    击落一架敌机得 100 分",17,true,mist);
    for(int side=0;side<2;side++){
        int x=128+524*side;
        var team=side==0?aqua:coral;
        Txt(x,225,side==0?"蓝方    /    ALPHA":"红方    /    BRAVO",18,false,team,true);
        Txt(x+424,213,(side==0?world.blue:world.red).ToString(),30,true,team,true);
        Txt(x+18,280,"飞行员",15,false,mist);Txt(x+189,280,"战机",15,false,mist);
        Txt(x+341,280,"击落",15,true,mist);Txt(x+423,280,"被击落",15,true,mist);
        for(int row=0;row<3;row++){
            int i=side*3+row,y=317+63*row;
            var a=world.jets[i];
            Box(x,y,477,58,Alpha(blue,i==Me?.97f:.48f));
            if(i==Me)Box(x,y,4,58,team);
            string who=i==Me?(SignedIn==null?"我":ShortName(5)):world.seats[i]==0?"人机":"玩家 "+world.seats[i];
            if(i==Me){Pic(faces[Portrait],x+13,y+10,38,38,Color.white);Txt(x+63,y+12,who,17,false,team,true);}
            else Txt(x+17,y+12,"0"+(row+1)+"    "+who,17,false,ivory,true);
            Txt(x+189,y+12,roles[a.model],17,false,ivory);
            Txt(x+341,y+11,world.victories[i].ToString(),19,true,team,true);
            Txt(x+423,y+11,world.losses[i].ToString(),19,true,ivory);
        }
    }
    if(final){if(Btn(484,548,312,"返回主界面",true))Reload();}
    else Txt(640,555,"松开 Tab 返回作战",16,true,mist);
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
        if(Btn(866,y-1,226,lv[i]>=5?"已满级":cost+" 积分    升级",false,lv[i]<5 && Wallet>=cost,46)){lv[i]++;w.Score-=cost;}
    }
 }
}

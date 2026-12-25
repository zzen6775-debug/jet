using UnityEngine;
using System.Collections.Generic;

public partial class Sortie {
    bool minimapOpen;
    readonly Texture2D[] minimapTextures=new Texture2D[3];
    Texture2D minimapSelfTexture;
    public int LastMinimapAllies{get;private set;}
    public int LastMinimapEnemies{get;private set;}
    readonly List<Vector2>[] minimapBuildings={new List<Vector2>(),new List<Vector2>()};
    int minimapBuildingMap=-1;
    Transform minimapBuildingRoot;
    const float MiniX=254f,MiniY=132f,MiniW=310f,MiniH=535f;
    static readonly string[] MiniNames={"archipelago","mountain","city"};
    static readonly Vector2[] MiniMains=WorldLayout.Mains;
    static readonly Vector2[] MiniSmalls=WorldLayout.Smalls;
    static readonly Vector2[] MiniFuels=WorldLayout.Fuels;

    Texture2D MinimapTexture(int map){
        map=Mathf.Clamp(map,0,2);
        if(minimapTextures[map]==null)minimapTextures[map]=Resources.Load<Texture2D>("Maps/minimap_"+MiniNames[map]);
        return minimapTextures[map];
    }
    static Vector2 MinimapPoint(float x,float z){
        float u=(x+Airspace.HalfWidth)/(2f*Airspace.HalfWidth);
        float v=(z-(7000f-Airspace.HalfDepth))/(2f*Airspace.HalfDepth);
        return new Vector2(MiniX+u*MiniW,MiniY+(1f-v)*MiniH);
    }
    static Vector2 MinimapPointClamped(Vector3 p){
        Vector2 q=MinimapPoint(p.x,p.z);
        q.x=Mathf.Clamp(q.x,MiniX+7f,MiniX+MiniW-7f);
        q.y=Mathf.Clamp(q.y,MiniY+7f,MiniY+MiniH-7f);
        return q;
    }
    void CollectMinimapBuildings(){
        if(minimapBuildingMap==world.map&&minimapBuildingRoot==activeMapRoot)return;
        minimapBuildingMap=world.map;minimapBuildingRoot=activeMapRoot;
        minimapBuildings[0].Clear();minimapBuildings[1].Clear();
        if(!activeMapRoot)return;
        foreach(var t in activeMapRoot.GetComponentsInChildren<Transform>(true)){
            string n=t.name;bool isDepot=n=="Depot";
            bool blue=n.StartsWith("HangarBlue")||n.StartsWith("TowerBlue");
            bool red=n.StartsWith("HangarRed")||n.StartsWith("TowerRed");
            if(isDepot){blue=t.position.z<7000f;red=!blue;}
            if(blue)minimapBuildings[0].Add(new Vector2(t.position.x,t.position.z));
            else if(red)minimapBuildings[1].Add(new Vector2(t.position.x,t.position.z));
        }
    }
    void ToggleMinimap(){
        minimapOpen=!minimapOpen;
    }
    void MiniMainAirport(float x,float y,bool red){
        Color c=red?coral:aqua;
        RoundBox(x-10f,y-10f,20f,20f,Alpha(deep,.96f));
        RoundBox(x-8.8f,y-8.8f,17.6f,17.6f,c);
        RoundBox(x-6.4f,y-6.4f,12.8f,12.8f,Alpha(deep,.97f));
        Box(x-1.15f,y-5.4f,2.3f,10.8f,c);
        Box(x-4.2f,y-5.4f,8.4f,1.2f,c);
        Box(x-4.2f,y+4.2f,8.4f,1.2f,c);
    }
    void MiniSmallAirport(float x,float y,bool red){
        Color c=red?coral:aqua;
        RoundBox(x-7f,y-7f,14f,14f,Alpha(deep,.96f));
        RoundBox(x-6f,y-6f,12f,12f,c);
        RoundBox(x-4.1f,y-4.1f,8.2f,8.2f,Alpha(deep,.97f));
        Box(x-.8f,y-3.3f,1.6f,6.6f,c);
    }
    void MiniFuel(float x,float y){
        Box(x-5.2f,y-5.2f,10.4f,10.4f,gold,45f);
        Box(x-1.8f,y-1.8f,3.6f,3.6f,deep,45f);
    }
    void MiniBuilding(float x,float y,Color c,float size=1f,bool outlined=true){
        if(outlined){
            float outer=6.4f*size,inner=4.2f*size;
            Box(x-outer*.5f,y-outer*.5f,outer,outer,Alpha(deep,.96f));
            Box(x-inner*.5f,y-inner*.5f,inner,inner,c);
        }else{
            float s=5.0f*size;
            Box(x-s*.5f,y-s*.5f,s,s,c);
            Box(x-s*.5f,y+s*.5f-1.1f,s,1.1f,Alpha(deep,.35f));
        }
    }
    void MiniBuildingPips(float x,float y,int count,Color c){
        if(count<=0)return;
        int rows=(count+2)/3;float step=4.6f;
        for(int i=0;i<count;i++){
            int col=i%3,row=i/3;
            float px=x+(col-1)*step,py=y-14.5f-(rows-1-row)*step;
            Box(px-2.3f,py-1.9f,4.6f,4.6f,Alpha(deep,.88f));
            Box(px-1.8f,py-2.3f,3.6f,3.6f,c);
        }
    }
    void MiniTeammate(float x,float y){
        RoundBox(x-7.5f,y-7.5f,15f,15f,Alpha(deep,.95f));
        RoundBox(x-6.2f,y-6.2f,12.4f,12.4f,ivory);
        RoundBox(x-4.2f,y-4.2f,8.4f,8.4f,Hex("72FFE4"));
    }
    void MiniEnemy(float x,float y){
        RoundBox(x-7.5f,y-7.5f,15f,15f,Alpha(deep,.95f));
        Box(x-4.7f,y-4.7f,9.4f,9.4f,coral,45f);
        Box(x-2.1f,y-2.1f,4.2f,4.2f,deep,45f);
    }
    void MiniSelfIcon(float x,float y){
        if(minimapSelfTexture==null)minimapSelfTexture=Resources.Load<Texture2D>("Maps/minimap_self");
        if(minimapSelfTexture)Pic(minimapSelfTexture,x-10f,y-10f,20f,20f,Color.white);
        else Txt(x,y-13f,"▲",19,true,gold,true);
    }
    void MiniTerrainLegend(int map,float x,float y,string text,Color c){
        Box(x,y,14f,14f,c);
        Box(x-1f,y-1f,16f,1f,Alpha(deep,.7f));Box(x-1f,y+14f,16f,1f,Alpha(deep,.7f));
        Txt(x+22f,y-4f,text,14,false,mist);
    }
    void MinimapOverlay(){
        Box(-2000,-1000,5280,2720,new Color(deep.r,deep.g,deep.b,.76f));
        Card(214,24,852,672,gold,.97f);
        Txt(254,40,"TACTICAL MAP   /   LIVE SITUATION",10,false,gold,true);
        string[] titles={"群岛战区  /  战术小地图","山区战区  /  战术小地图","城市战区  /  战术小地图"};
        Txt(254,56,titles[Mathf.Clamp(world.map,0,2)],29,false,ivory,true);
        Txt(254,101,"红方在上  ·  蓝方在下  ·  实时更新",13,false,mist);
        Txt(982,55,"M / ESC   收起地图",14,true,aqua,true);
        var tex=MinimapTexture(world.map);
        if(tex)Pic(tex,MiniX,MiniY,MiniW,MiniH,Color.white);
        else{
            Box(MiniX,MiniY,MiniW,MiniH,Hex("0D354C"));
            Txt(MiniX+MiniW*.5f,MiniY+MiniH*.5f-18,"MAP OFFLINE",20,true,mist,true);
        }
        Box(MiniX-1,MiniY-1,MiniW+2,1,Alpha(mist,.45f));Box(MiniX-1,MiniY+MiniH,MiniW+2,1,Alpha(mist,.45f));
        Box(MiniX-1,MiniY-1,1,MiniH+2,Alpha(mist,.45f));Box(MiniX+MiniW,MiniY-1,1,MiniH+2,Alpha(mist,.45f));

        CollectMinimapBuildings();
        int[] mainCount={0,0},smallCount={0,0,0,0};
        for(int side=0;side<2;side++){
            foreach(var b in minimapBuildings[side]){
                int best=-1;float bestD=float.MaxValue;
                for(int i=0;i<MiniMains.Length;i++){float d=(b-MiniMains[i]).sqrMagnitude;if(d<bestD){bestD=d;best=i;}}
                for(int i=0;i<MiniSmalls.Length;i++){float d=(b-MiniSmalls[i]).sqrMagnitude;if(d<bestD){bestD=d;best=2+i;}}
                if(best>=0&&best<2)mainCount[best]++;
                else if(best>=2)smallCount[best-2]++;
            }
        }
        for(int i=0;i<MiniMains.Length;i++){
            Vector2 p=MinimapPoint(MiniMains[i].x,MiniMains[i].y);
            MiniMainAirport(p.x,p.y,i==1);
            MiniBuildingPips(p.x,p.y,mainCount[i],i==1?coral:aqua);
        }
        for(int i=0;i<MiniSmalls.Length;i++){
            Vector2 p=MinimapPoint(MiniSmalls[i].x,MiniSmalls[i].y);
            MiniSmallAirport(p.x,p.y,i>=2);
            MiniBuildingPips(p.x,p.y,smallCount[i],i>=2?coral:aqua);
        }
        for(int i=0;i<MiniFuels.Length;i++){
            Vector2 p=MinimapPoint(MiniFuels[i].x,MiniFuels[i].y);
            MiniFuel(p.x,p.y);
        }
        for(int i=0;i<MiniMains.Length;i++){
            Vector2 p=MinimapPoint(MiniMains[i].x,MiniMains[i].y);
            Color c=i==1?coral:aqua;
            RoundBox(p.x+12f,p.y-9f,72f,18f,Alpha(deep,.86f));
            Txt(p.x+48f,p.y-10f,i==1?"红方主机场":"蓝方主机场",12,true,c,true);
        }
        for(int i=0;i<MiniSmalls.Length;i++){
            Vector2 p=MinimapPoint(MiniSmalls[i].x,MiniSmalls[i].y);
            bool red=i>=2,left=i%2==0;float bx=left?p.x-11f-54f:p.x+11f;Color c=red?coral:aqua;
            RoundBox(bx,p.y-9f,54f,18f,Alpha(deep,.82f));
            Txt(bx+27f,p.y-10f,"小机场",10,true,c,true);
        }

        int allyCount=0,enemyCount=0;
        for(int i=0;i<TotalPilots;i++){
            if(i==Me)continue;
            var a=world.jets[i];if(a.dead)continue;
            Vector3 wp=a.foot?a.person:a.p;
            Vector2 p=MinimapPointClamped(wp);
            if(i/TeamSize!=Me/TeamSize){MiniEnemy(p.x,p.y);enemyCount++;}else{MiniTeammate(p.x,p.y);allyCount++;}
        }
        LastMinimapAllies=allyCount;LastMinimapEnemies=enemyCount;
        Vector3 selfPos=crew.Active?crew.Position:transform.position;
        Vector2 self=MinimapPointClamped(selfPos);
        RoundBox(self.x-11f,self.y-11f,22f,22f,new Color(gold.r,gold.g,gold.b,.17f));
        float heading=crew.Active?crew.Facing:transform.eulerAngles.y;
        if(minimapSelfTexture==null)minimapSelfTexture=Resources.Load<Texture2D>("Maps/minimap_self");
        if(minimapSelfTexture)Pic(minimapSelfTexture,self.x-10f,self.y-10f,20f,20f,Color.white,heading);
        else Txt(self.x,self.y-13f,"▲",19,true,gold,false,heading);

        Box(598,132,1,MiniH,Alpha(mist,.15f));
        Txt(606,132,"LEGEND   /   图例",10,false,gold,true);
        int[] rowY={164,209,254,299,344};
        float c1=620f,c2=828f,l1=642f,l2=850f;
        MiniSelfIcon(c1,rowY[0]+14);Txt(l1,rowY[0]+1,"自己  /  SELF",16,false,ivory,true);
        MiniTeammate(c2,rowY[0]+14);Txt(l2,rowY[0]+1,"队友  /  ALLY",16,false,ivory,true);
        MiniMainAirport(c1,rowY[1]+14,false);Txt(l1,rowY[1]+1,"蓝方主机场",16,false,ivory,true);
        MiniMainAirport(c2,rowY[1]+14,true);Txt(l2,rowY[1]+1,"红方主机场",16,false,ivory,true);
        MiniSmallAirport(c1,rowY[2]+14,false);Txt(l1,rowY[2]+1,"蓝方小机场",16,false,ivory,true);
        MiniSmallAirport(c2,rowY[2]+14,true);Txt(l2,rowY[2]+1,"红方小机场",16,false,ivory,true);
        MiniFuel(c1,rowY[3]+14);Txt(l1,rowY[3]+1,"简易加油站",16,false,ivory,true);
        MiniEnemy(c2,rowY[3]+14);Txt(l2,rowY[3]+1,"敌方  /  ENEMY",16,false,ivory,true);
        MiniBuilding(c1,rowY[4]+14,aqua,1.55f);Txt(l1,rowY[4]+1,"蓝方建筑",16,false,ivory,true);
        MiniBuilding(c2,rowY[4]+14,coral,1.55f);Txt(l2,rowY[4]+1,"红方建筑",16,false,ivory,true);

        Box(606,382,410,1,Alpha(mist,.16f));
        Txt(606,394,"TERRAIN   /   地形着色",10,false,gold,true);
        string[] tnames;Color[] tcolors;
        if(world.map==1){
            tnames=new[]{"冰湖 / 水域","河谷草甸","岩地","雪线"};
            tcolors=new[]{Hex("2B7F9B"),Hex("5D9368"),Hex("83939B"),Hex("D1DFE4")};
        }else if(world.map==2){
            tnames=new[]{"水域 / 港池","公园绿地","城区 / 屋顶","道路 / 码头"};
            tcolors=new[]{Hex("0D354C"),Hex("619A78"),Hex("8D989D"),Hex("3F5262")};
        }else{
            tnames=new[]{"水域","草甸","海岸 / 沙滩","跑道 / 设施"};
            tcolors=new[]{Hex("0D354C"),Hex("548B67"),Hex("B9A77F"),Hex("5D7181")};
        }
        for(int i=0;i<4;i++)MiniTerrainLegend(world.map,608+(i%2)*214,416+(i/2)*36,tnames[i],tcolors[i]);
        Box(606,494,410,1,Alpha(mist,.16f));
        Txt(606,506,"实时更新：自己、队友与敌方位置每帧刷新。",14,false,mist);
        Txt(606,530,"蓝色 / 青色为蓝方，红色为红方。",14,false,mist);
        Txt(606,554,"建筑：按基地聚合显示机库、塔台与武器库。",14,false,mist);
        Txt(606,589,"M  /  Esc   收起地图",15,false,aqua,true);
    }
}

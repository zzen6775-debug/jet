using UnityEngine;
public partial class Sortie {
 static readonly string[,] lessons={
    {"找到你的战机","地勤准备","你和队友在主机场的武器库门口集合。",
     "走出武器库","WASD 移动，鼠标转动视角。","按住 Shift 奔跑，空格跳跃。",
     "认准金色标记","靠近「我的飞机」，按 F 登机。","青色标记指示队友的位置和距离。",
     "先逛机库也可以","在武器库门口按 H 查看战机。","用鼠标选机，也可按数字键和回车。"},
    {"沿跑道起飞","飞行训练","滑跑时保持机头朝向跑道尽头。",
     "等待放行","登机后按住 Shift，轮到你时开始滑跑。","速度达到 216 km/h，按 W 抬头离地。",
     "控制航向","W 抬头，S 低头，A 和 D 左右转向。","Shift 加速，空格减速，中键环视。",
     "留意高度和边界","达到 1,800 米会熄火，降至 1,600 米恢复。","接近地图边缘时转向，撞到边界会自动掉头。"},
    {"咬住目标，摆脱追击","空中交战","机枪实际瞄准点是准星附近的金色小点。",
     "机枪射击","瞄准敌机前方，按住鼠标左键射击。","右下角显示弹药，前两款战机没有导弹。",
     "锁定与发射","第三款战机起可使用空对空导弹。","按住右键跟踪目标，锁定后松开发射。",
     "甩开来袭导弹","收到警报时急转弯，同时按 C 放热诱弹。","每次补给有 5 组，诱骗有概率失败。"},
    {"降落与补给","地面保障","目视寻找己方机场或中立加油站，避开敌方跑道。",
     "平缓接地","下降角不超过 8°，速度不超过 270 km/h。","避开树木，按住空格刹停，再按 F 下机。",
     "使用加油枪","在黄色油泵旁按 E，贴近座舱侧面的金色油口。","按住 E 加油，完成后按 Q 收起油枪。",
     "补弹与改装","在己方武器库门口按住 E 补弹。","到 SHOP 柜台按 E，配件最多升至 5 级。"},
    {"为队伍赢下比赛","群岛争夺","蓝红双方各 5 人，空位由人机补齐。",
     "20 分钟比拼阵营得分","击落敌机，阵营加 100 分，个人获得 250 分。","按住 Tab 看战况 · 按 M 唤出小地图，消费不扣阵营分。",
     "第 2 分钟起，沿光柱找球","金色加 200 积分，紫色随机升级一项配件。","降落后下机，靠近光柱底部的球按 E 拾取。",
     "规划你的积分","开局有 200 分，只能在己方主机场逐级买战机。","机型、升级和余额仅本局有效。"}
 };
 void Diagram(int g){
    void Pin(int x,int y,string text,Color color){
        RoundBox(x-56,y-57,112,29,Alpha(deep,.92f));Txt(x,y-58,text,15,true,color,true);
        Box(x-1,y-28,2,21,deep);Box(x-5,y-5,10,10,deep,45);Box(x-3,y-3,6,6,color,45);
    }
    if(g==0){
        Pin(411,302,"我的飞机",gold);
        Pin(189,319,"队友",aqua);
    }else if(g==1){
        Box(111,455,211,45,Alpha(deep,.94f));Txt(218,461,"216 km/h   ›   W 抬头",17,true,gold,true);
    }else if(g==2){
        for(int s=-1;s<=1;s+=2){
            Box(382+16*s,352,10,2,deep);Box(386,348+16*s,2,10,deep);
        }
        Box(383,355,8,8,ink);Box(385,357,4,4,gold);
        Box(410,358,49,2,ink);Box(459,343,107,32,ink);Txt(512,344,"机枪瞄准点",15,true,gold,true);
    }else if(g==3)Pin(401,404,"E  取油枪",gold);
    else{
        Box(113,455,203,44,Alpha(deep,.92f));Txt(214,461,"Tab   查看战况",17,true,aqua,true);
    }
 }
 void Briefing(){
    int g=guide;
    if(!cards[g])cards[g]=Resources.Load<Texture2D>("coast-Card"+(g+1));
    Card(56,78,1168,572,gold,.97f);
    Stripes(91,118,gold);
    Txt(138,89,"FLIGHT MANUAL   /   FIELD GUIDE",10,false,gold,true);
    Txt(138,105,"新手指引    /    "+lessons[g,1],20,false,ivory,true);
    Txt(1000,103,$"0{g+1}   /   05",19,true,mist,true);
    bool firstRun=(SignedIn!=null&&!SignedIn.briefed)||(SignedIn==null&&!PilotStore.GuestBriefed);
    if(Btn(1077,100,111,firstRun?"跳过":"关闭",false,true,43)){CloseGuide();return;}
    Box(90,160,1098,1,Alpha(mist,.22f));
    Box(90,186,594,336,blue);
    Pic(cards[g],92,188,590,332,Color.white);
    Diagram(g);
    Txt(92,524,lessons[g,2],16,false,mist);
    Txt(719,175,lessons[g,0],28,false,ivory,true);
    for(int j=0;j<3;j++){
        int y=234+j*103;
        RoundBox(720,y+5,29,24,Alpha(Hex("12384D"),.94f));
        Txt(734,y+2,"0"+(j+1),14,true,aqua,true);
        Txt(761,y,lessons[g,3+j*3],18,false,gold,true);
        Txt(720,y+30,lessons[g,4+j*3],16,false,ivory);
        Txt(720,y+56,lessons[g,5+j*3],16,false,ivory);
    }
    Box(90,569,1098,1,Alpha(mist,.22f));
    for(int j=0;j<5;j++)Box(92+j*44,605,36,5,j==g?gold:j<g?aqua:blue);
    if(notice!="")Txt(333,591,notice,14,false,coral);
    if(Btn(719,583,173,"上一页",false,g>0,47)||g>0&&Input.GetKeyDown(KeyCode.LeftArrow))guide--;
    else if(Btn(907,583,279,g==4?"完成指引":"下一页   ›",true,true,47)||Input.GetKeyDown(KeyCode.RightArrow)){
        if(g<4)guide++;else CloseGuide();
    }
 }
}

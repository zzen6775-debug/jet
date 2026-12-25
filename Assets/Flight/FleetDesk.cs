using UnityEngine;

[DefaultExecutionOrder(80)]
public class FleetDesk : MonoBehaviour
{
    public GameObject[] airframes;
    public Texture2D[] previews;
    public Transform home;
    public bool Open {get; private set;}
    public int Current {get;private set;}
    public int Selected {get;private set;}
    public bool Training {get;private set;}
    public string Code=>"JET 0"+(Current+1);
    public bool Available {
        get {
            if(!crew || !crew.AtDepot || crew.Carrying || !home)return false;
            var d=crew.Position-home.position;
            return d.x>=0 && d.x<4 && Mathf.Abs(d.z)<5 && Mathf.Abs(d.y)<3;
        }
    }
    // First-flight balance: 220 > starting wallet (200), so neither a new player
    // nor a bot can begin the first sortie one paid tier ahead of the other.
    public static readonly int[] cost={0,220,250,350,450};
    static readonly string[] role={"STANDARD","LIGHT FIGHTER","MULTIROLE","HEAVY FIGHTER","EXPERIMENTAL"};
    static readonly string[] type={"Swept wings  /  twin engines","Delta wing  /  single engine","Twin fins  /  extra hardpoints","Broad wings  /  external tanks","Canards  /  canted twin fins"};
    JetFlight jet; JetWeapons weapons; GroundCrew crew;
    GameObject[] models=new GameObject[5];
    void Start()=>Begin(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--free-flight")>=0);
    public void Begin(bool training){
        Training=training && !Sortie.Instance;
        jet=GetComponent<JetFlight>();weapons=GetComponent<JetWeapons>();crew=GetComponent<GroundCrew>();
        models[0]=transform.GetChild(0).gameObject;
        weapons.Configure(Current);jet.Tune(JetSpec.Fleet[Current]);
        ReturnHome();
    }
    public void ReturnHome(){
        Open=false;jet.ParkHome();crew.SpawnDepot(home.position);weapons.ClearRange();
        if(Sortie.Live&&Sortie.Instance)Sortie.Instance.OnHomeReturn();
    }
    public bool RestoreBackup(int index,Vector3 parking,float facing){
        if(index<0||index>=5)return false;
        if(index!=Current){
            models[Current].SetActive(false);
            if(!models[index])models[index]=Instantiate(airframes[index],transform,false);
            var next=models[index];next.SetActive(true);next.transform.SetAsFirstSibling();
            Current=index;
        }
        weapons.Configure(index);jet.Tune(JetSpec.Fleet[index]);jet.InitOutlets();
        jet.wingHalfSpan=new float[]{5.8f,5.2f,7f,8.8f,7.8f}[index];jet.UpdateGlow(1);
        weapons.ClearRange();jet.ParkAt(parking,facing);Open=false;
        return true;
    }
    public void ResetMatch(){
        Open=false;Selected=0;unlocked=0;
        if(Current!=0){
            if(models[Current])models[Current].SetActive(false);
            if(!models[0])models[0]=Instantiate(airframes[0],transform,false);
            models[0].SetActive(true);models[0].transform.SetAsFirstSibling();Current=0;
        }
        weapons.Configure(0);jet.Tune(JetSpec.Fleet[0]);jet.InitOutlets();
        jet.wingHalfSpan=5.8f;jet.UpdateGlow(1);
    }
    int unlocked;
    #if JET_QA
    public void Preview(){Open=true;Selected=1;}
    #endif
    public int Owned=>unlocked;
    public void Select(int i){Selected=Mathf.Clamp(i,0,4);}
    public void Close(){Open=false;}
    public bool CanUse(int index)=>index>=0 && index<5 && (Training || (Sortie.Instance?index<=unlocked || index==unlocked+1 && weapons.Score>=cost[index]:weapons.Score>=cost[index]));
    public bool Equip(int index){
        if(!Available || !CanUse(index))return false;
        if(Sortie.Live && index>unlocked){
            weapons.Score-=cost[index];unlocked=index;
            BattleReport.BuyAircraft(index,cost[index],weapons.Score,Sortie.Instance.world.time);
        }
        if(index!=Current){
            models[Current].SetActive(false);
            if(!models[index])models[index]=Instantiate(airframes[index],transform,false);
            var next=models[index];next.SetActive(true);next.transform.SetAsFirstSibling();
            Current=index;
            weapons.Configure(index);jet.Tune(JetSpec.Fleet[index]);jet.InitOutlets();jet.UpdateGlow(1);
            jet.wingHalfSpan=new float[]{5.8f,5.2f,7f,8.8f,7.8f}[index];
        }
        Open=false;return true;
    }
    void Update(){
        if(Sortie.Block)return;
        if(!Available){Open=false;return;}
        if(Input.GetKeyDown(KeyCode.H)){Open=!Open;Selected=Current;return;}
        if(!Open)return;
        if(Input.GetKeyDown(KeyCode.Escape)){Open=false;return;}
        for(int i=0;i<5;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Selected=i;
        if(Input.GetKeyDown(KeyCode.UpArrow))Selected=(Selected+4)%5;
        if(Input.GetKeyDown(KeyCode.DownArrow))Selected=(Selected+1)%5;
        if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))Equip(Selected);
    }
    GUIStyle text;
    public void Draw(float x){
        if(text==null)text=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold};
        Color ink=new Color(.025f,.075f,.115f,.98f),gold=new Color(1,.69f,.24f),mist=new Color(.68f,.82f,.89f);
        void Box(float left,float top,float w,float h,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(x+left,top,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Label(float left,float top,string s,int size,Color c){
            text.fontSize=size;text.normal.textColor=c;GUI.Label(new Rect(x+left,top,520,35),s,text);
        }
        Box(-425,90,850,540,ink);Box(-425,90,850,4,gold);
        Label(-392,111,"HOME BASE   /   AIRCRAFT",21,Color.white);
        Label(202,111,Training?"FREE FLIGHT":weapons.Score+"   PTS",18,gold);
        for(int i=0;i<5;i++){
            int y=171+i*72;
            Box(-392,y,302,62,i==Selected?new Color(.12f,.33f,.44f):new Color(.06f,.15f,.21f));
            if(i==Selected)Box(-392,y,4,62,gold);
            Label(-373,y+1,"0"+(i+1)+"     "+role[i],15,Color.white);
            Label(-324,y+25,i==Current?"EQUIPPED":Training||i<=unlocked?"OWNED":cost[i]+" PTS   /   "+(i>unlocked+1?"LOCKED":CanUse(i)?"BUY":"NEED PTS"),13,i==Current?gold:mist);
        }
        GUI.DrawTexture(new Rect(x-40,145,393,262),previews[Selected],ScaleMode.ScaleToFit,true);
        var s=JetSpec.Fleet[Selected];
        Label(-56,398,$"CRUISE  {s.cruise*3.6f:0} km/h      BOOST  {s.boost*3.6f:0} km/h",16,mist);
        Label(-56,428,$"ACCEL  {s.accel} m/s²          TURN  {s.turn}°/s",16,mist);
        Label(-56,458,$"HULL  {s.hp} HP          GUN  {s.gunDamage} x {JetSpec.Capacity(s.gun)}",16,gold);
        Label(-56,488,"AAM   "+(s.aam>0?s.missileDamage+" x "+JetSpec.Capacity(s.aam):"NONE"),16,gold);
        Label(-56,522,type[Selected],15,mist);
        Box(-392,552,780,1,mist);
        Label(-392,569,"1 - 5   SELECT       ENTER   BUY / EQUIP       H   CLOSE",16,Color.white);
    }
}

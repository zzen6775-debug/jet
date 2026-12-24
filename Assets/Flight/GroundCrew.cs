using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(20)]
public class GroundCrew : MonoBehaviour
{
    JetFlight jet;
    CharacterController motor;
    Transform suit,hand,nozzle;
    Transform[] legs=new Transform[2],arms=new Transform[2];
    readonly Dictionary<string,Material> colors=new Dictionary<string,Material>();
    readonly List<Transform> pumps=new List<Transform>();
    Transform stations,source;
    BoxCollider fuselage;
    LineRenderer hose;
    float yaw,tilt,cycle,fall;
    bool exhausted;
    float liftLag;
    float jumpBuffer,grace,landing;
    public bool Airborne=>Active && Position.y>0 && !motor.isGrounded && (fall>0 || fall< -3);
    public void Jump(){if(Active && Position.y>0)jumpBuffer=.12f;}
    void ResetStep(){liftLag=jumpBuffer=grace=landing=fall=0;suit.localPosition=Vector3.zero;}
    public float Stamina {get;private set;}=100;
    public bool Carrying=>source!=null;
    public bool Active=>jet && jet.OnFoot;
    public Vector3 Position=>motor.transform.position;
    public bool NearJet=>Vector3.Distance(Position+Vector3.up,transform.position)<6.8f;
    public bool Fueling {get;private set;}
    public const float Reach=85;
    const string Ink="14283D",White="EDF2EC",Gold="FFB01F",Red="F45124",Teal="137487";
    Material Paint(string hex){
        if(!colors.TryGetValue(hex,out var m)){
            m=new Material(Shader.Find("Standard"));
            ColorUtility.TryParseHtmlString("#"+hex,out var c);m.color=c;
            m.SetFloat("_Glossiness",.17f);colors.Add(hex,m);
        }
        return m;
    }
    Transform Node(string id,Transform parent,Vector3 at){
        var t=new GameObject(id).transform;t.SetParent(parent,false);t.localPosition=at;return t;
    }
    public Transform[] fuelStops,armories;
    public Transform pilotArt;
    JetWeapons weapons;
    FleetDesk desk;
    public void ChangeBase(bool red){
        pumps.Clear();
        foreach(var t in FindObjectsOfType<Transform>())if(t.name=="Pump" && (Mathf.Abs(t.position.z-7000)<1 || (t.position.z>7000)==red))pumps.Add(t);
    }
    public Transform Body=>suit;
    public float Facing=>suit.eulerAngles.y;
    public void SpawnDepot(Vector3 position){
        Board();
        motor.transform.position=position+new Vector3(3.7f,.29f,Sortie.Live?Sortie.Instance.MyOffset:0);
        jet.OnFoot=true;fuselage.enabled=true;motor.gameObject.SetActive(true);
        fall=cycle=0;tilt=9;yaw=90;Stamina=100;exhausted=false;
        suit.rotation=Quaternion.Euler(0,yaw,0);
        nozzle.gameObject.SetActive(false);
    }
    public bool AtDepot {
        get {
            if(!Active || !jet.Grounded || jet.Speed>.01f)return false;
            foreach(var depot in armories){
                var d=Position-depot.position;
                if(d.x>=0 && d.x<4 && Mathf.Abs(d.z)<5 && Mathf.Abs(d.y)<3 &&
                   (depot.position-transform.position).sqrMagnitude<1000*1000)return true;
            }
            return false;
        }
    }
    Vector3 Port {
        get {
            float side=transform.InverseTransformPoint(Position).x>=0?1:-1;
            return transform.TransformPoint(side*.98f,-.22f,3.7f);
        }
    }
    public bool AtPort=>Active && Vector3.Distance(Position+Vector3.up*1.35f,Port)<1.18f;
    void Start(){if(!pilotArt){enabled=false;return;}Setup();}
    public void Setup(){
        desk=GetComponent<FleetDesk>();jet=GetComponent<JetFlight>();weapons=GetComponent<JetWeapons>();
        stations=Node("Ground interaction",null,Vector3.zero);
        pumps.AddRange(fuelStops);
        foreach(int s in new[]{-1,1}){
            var cap=GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.GetComponent<Collider>().enabled=false;cap.transform.SetParent(transform,false);
            cap.transform.localPosition=new Vector3(.99f*s,-.22f,3.7f);
            cap.transform.localScale=new Vector3(.09f,.32f,.32f);
            cap.GetComponent<Renderer>().sharedMaterial=Paint(Gold);
        }
        var root=Node("Pilot",stations,Vector3.zero);
        root.gameObject.layer=2;
        motor=root.gameObject.AddComponent<CharacterController>();
        motor.height=1.94f;motor.radius=.36f;motor.center=Vector3.up*.98f;motor.stepOffset=.62f;motor.skinWidth=.04f;motor.minMoveDistance=0;
        suit=Instantiate(pilotArt,root,false);suit.gameObject.SetActive(true);
        for(int i=0;i<2;i++){
            legs[i]=suit.Find("Boot"+i);arms[i]=suit.Find("Arm"+i);
        }
        hand=Node("Grip",arms[1],Vector3.down*.56f);
        nozzle=suit.Find("Nozzle");nozzle.SetParent(hand,false);
        hose=nozzle.gameObject.AddComponent<LineRenderer>();hose.sharedMaterial=Paint(Ink);
        hose.startWidth=hose.endWidth=.072f;hose.positionCount=17;hose.useWorldSpace=true;
        fuselage=gameObject.AddComponent<BoxCollider>();fuselage.size=new Vector3(3,3,11);fuselage.enabled=false;
        root.gameObject.SetActive(false);
    }
    public void GroundTest(){
        Board();jet.GroundTest();GetComponent<JetWeapons>().ResetRange();
    }
    public bool Exit(){
        if(!jet.Grounded || jet.Speed>.01f || jet.Crashed || Active)return false;
        Vector3 p=transform.position+transform.right*5+transform.forward*3.7f;
        if(!Physics.Raycast(p+Vector3.up*2,Vector3.down,out var hit,6))return false;
        motor.transform.position=hit.point+Vector3.up*.055f;
        jet.OnFoot=true;fuselage.enabled=true;motor.gameObject.SetActive(true);
        ResetStep();tilt=15;yaw=Quaternion.LookRotation(Vector3.ProjectOnPlane(Closest().position-Position,Vector3.up)).eulerAngles.y;
        suit.rotation=Quaternion.Euler(0,yaw,0);
        nozzle.gameObject.SetActive(false);return true;
    }
    public bool TryBoard(){
        if(!Active || !NearJet || Carrying)return false;
        Board();return true;
    }
    void Board(){
        ResetStep();jet.OnFoot=false;source=null;Fueling=false;weapons.Service(0,false);fuselage.enabled=false;
        motor.gameObject.SetActive(false);Cursor.lockState=CursorLockMode.None;
    }
    Transform Closest(){
        Transform best=pumps[0];
        foreach(var p in pumps)if((p.position-Position).sqrMagnitude<(best.position-Position).sqrMagnitude)best=p;
        return best;
    }
    public bool ByPump=>Active && AtPump;
    bool AtPump=>Vector3.Distance(Position,Closest().position)<3.2f;
    public string Hint=>Position.y<=0?"SWIM   /   SHIFT   FAST SWIM":Carrying?(AtPort?(jet.Fuel>=1?"FULL   /   Q  STOW HOSE":"HOLD E   /   REFUEL"):
        Vector3.Distance(Position,source.position)>Reach-1?"HOSE LIMIT   /   Q  STOW":"TO GOLD PORT BY COCKPIT   /   Q  STOW"):
        desk && desk.Available?(weapons.Full?"H   /   CHANGE AIRCRAFT":"H  CHANGE JET     /     HOLD E  REARM"):
        AtDepot?(weapons.Full?"AMMO FULL":"HOLD E   /   REARM"):
        AtPump?"E   /   TAKE NOZZLE":NearJet?"F  BOARD   /   E AT PUMP OR DEPOT":"YELLOW PUMP   /   RED AMMO SIGN";
    public void Interact(bool press,bool held,bool stow,float dt){
        Fueling=false;if(!Active)return;
        weapons.Service(dt,held && !Carrying && AtDepot);
        if(stow){source=null;nozzle.gameObject.SetActive(false);return;}
        if(!Carrying && press && AtPump){source=Closest();nozzle.gameObject.SetActive(true);}
        if(!Carrying)return;
        if(AtPort && held && jet.Fuel<1){
            Fueling=true;jet.Refuel(dt);
            var inward=transform.right*(transform.InverseTransformPoint(Position).x>0?-1:1);
            suit.rotation=Quaternion.LookRotation(inward);
            nozzle.SetPositionAndRotation(Port-inward*.355f,Quaternion.LookRotation(inward));
        }else nozzle.SetPositionAndRotation(hand.position,suit.rotation);
        hose.SetPosition(16,nozzle.position);
    }    public void Walk(Vector2 axes,bool sprint,float dt){
        var walk=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(axes.x,0,axes.y),1);
        bool moving=walk.sqrMagnitude>.01f;
        if(Position.y<=0){
            ResetStep();
            if(Carrying){source=null;nozzle.gameObject.SetActive(false);}
            Stamina=Mathf.Max(0,Stamina-dt*(moving?(sprint?.32f:.23f):.16f));
            if(Stamina<=0){desk.ReturnHome();return;}
            cycle+=dt*(moving?6:2);
            Vector3 p=Position+walk*dt*(sprint?12:9);
            p.y=-.55f+.09f*Mathf.Sin(cycle);
            bool land=Physics.Raycast(p+walk*.6f+Vector3.up*15,Vector3.down,out var shore,16) && shore.collider.name=="Field";
            if(land)p=shore.point+Vector3.up*.15f;
            motor.enabled=false;motor.transform.position=p;motor.enabled=true;fall=0;
            suit.rotation=Quaternion.Euler(0,yaw,0);
            if(land)return;
            if(moving)suit.rotation=Quaternion.LookRotation(walk);
            suit.rotation*=Quaternion.Euler(moving?66:20,0,0);
            for(int i=0;i<2;i++){
                float a=cycle+i*Mathf.PI;
                arms[i].localRotation=Quaternion.Euler(moving?a*Mathf.Rad2Deg:15*Mathf.Sin(a),0,(i==0?-1:1)*32);
                legs[i].localRotation=Quaternion.Euler(21*Mathf.Sin(a),0,0);
            }
            return;
        }
        if(Stamina<=0)exhausted=true;
        if(Stamina>=15)exhausted=false;
        bool run=moving && sprint && !exhausted;
        Stamina=Mathf.Clamp(Stamina+dt*(run?-5:moving?5:10),0,100);
        Vector3 shift=walk*dt*(run?7:3.4f);
        if(Carrying && Vector3.Distance(Position+shift,source.position)>Reach)shift=Vector3.zero;
        grace=motor.isGrounded?.095f:grace-dt;
        bool launch=jumpBuffer>0 && grace>0;
        if(launch){jumpBuffer=grace=0;fall=7.4f;}
        else {
            jumpBuffer-=dt;
            fall=motor.isGrounded?-2:Mathf.Max(-25,fall-18*dt);
        }
        var flags=motor.Move(shift+Vector3.up*fall*dt);
        if((flags&CollisionFlags.Above)!=0)fall=Mathf.Min(0,fall);
        if(motor.isGrounded && fall< -5)landing=.21f;
        landing=Mathf.Max(0,landing-dt);
        suit.localPosition=Vector3.down*(.11f*Mathf.Sin(Mathf.PI*landing/.21f));
        if(moving)suit.rotation=Quaternion.RotateTowards(suit.rotation,Quaternion.LookRotation(walk),dt*610);
        cycle+=dt*(run?13:9);
        float stride=moving?Mathf.Sin(cycle)*(run?38:24):0;
        legs[0].localRotation=arms[1].localRotation=Quaternion.Euler(stride,0,0);
        legs[1].localRotation=arms[0].localRotation=Quaternion.Euler(-stride,0,0);
        if(Airborne){
            legs[0].localRotation=Quaternion.Euler(-42,0,0);
            legs[1].localRotation=Quaternion.Euler(26,0,0);
            arms[0].localRotation=Quaternion.Euler(27,0,-35);
            arms[1].localRotation=Quaternion.Euler(-57,0,32);
        }
        if(Carrying){
            arms[1].localRotation=Quaternion.Euler(-72,0,0);
            for(int i=0;i<=16;i++){
                float t=i/16f;
                var p=Vector3.Lerp(source.position+new Vector3(-.9f,1,0),hand.position,t);
                p.y=Mathf.Max(8.65f,p.y-2*t*(1-t));hose.SetPosition(i,p);
            }
        }
    }
    void Update(){
        if(Sortie.Block)return;
        if(!Sortie.Instance && Input.GetKeyDown(KeyCode.R)){if(desk)desk.ReturnHome();else Board();return;}
        if(desk && desk.Open){Cursor.lockState=CursorLockMode.None;return;}
        if(!Sortie.Instance && Input.GetKeyDown(KeyCode.F2)){GroundTest();return;}
        if(Input.GetKeyDown(KeyCode.F)){
            if(!Active)Exit();else TryBoard();
        }
        if(!Active)return;
        Cursor.lockState=CursorLockMode.Locked;
        yaw+=Input.GetAxisRaw("Mouse X")*2.4f*Sortie.Mouse;tilt=Mathf.Clamp(tilt-Input.GetAxisRaw("Mouse Y")*2*Sortie.Mouse,-15,60);
        if(Input.GetKeyDown(KeyCode.Space))Jump();
        Walk(new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),Input.GetKey(KeyCode.LeftShift),Time.deltaTime);
        Interact(Input.GetKeyDown(KeyCode.E),Input.GetKey(KeyCode.E),Input.GetKeyDown(KeyCode.Q),Time.deltaTime);
        
    }
    #if JET_QA
    public void FlyCheck(){Board();jet.Restart();jet.transform.position=new Vector3(-180,280,-1320);}
    public void JumpCheck(){
        for(int i=0;i<25;i++)Walk(Vector2.zero,false,.02f);
        float start=Position.y,top=start;Jump();
        for(int i=0;i<70;i++){
            if(i==14)Jump();
            Walk(Vector2.zero,false,.02f);top=Mathf.Max(top,Position.y);
        }
        Debug.Log("TEST jump "+(top-start>1.25f && top-start<1.8f && motor.isGrounded && Mathf.Abs(Position.y-start)<.1f)+" peak "+(top-start));
    }
    public void SwimCheck(){
        motor.enabled=false;motor.transform.position=new Vector3(-805,-.5f,7000);motor.enabled=true;yaw=90;
        for(int j=0;j<2800 && Position.y<=0;j++)Walk(Vector2.up,true,.1f);
        Debug.Log("TEST shore "+Position+" stamina "+Stamina);
    }
    #endif
    public void View(Transform cam){
        var q=Quaternion.Euler(tilt,yaw,0);
        liftLag=Mathf.Lerp(liftLag,Airborne?Mathf.Clamp(fall*.034f,-.18f,.24f):0,1-Mathf.Exp(-Time.deltaTime*11));
        var aim=Position+Vector3.up*(1.4f-liftLag);
        if(desk && desk.home){
            float atBase=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,10,Vector3.Distance(Position,desk.home.position)));
            aim+=Vector3.up*(.18f*atBase);
        }
        float dist=4.5f;
        if(Physics.SphereCast(aim,.15f,q*Vector3.back,out var hit,dist))dist=Mathf.Max(.8f,hit.distance-.15f);
        cam.SetPositionAndRotation(aim-q*Vector3.forward*dist,q);
    }
    void OnDestroy(){
        if(Application.isPlaying){if(stations)Destroy(stations.gameObject);foreach(var m in colors.Values)Destroy(m);}
    }
}

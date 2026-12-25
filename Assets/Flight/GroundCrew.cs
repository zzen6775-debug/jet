using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(20)]
public class GroundCrew : MonoBehaviour
{
    // Parachute glide envelope. Previous: dive 11 / neutral 7 / brake 3.5 m/s
    // horizontal, 6.5 m/s descent, 65 deg/s turn. The canopy now descends much
    // faster in every mode while retaining a slow brake/flare for landing.
    public const float ChuteNeutralSpeed=10.5f,ChuteForwardSpeed=16f,ChuteBrakeSpeed=5.5f;
    public const float ChuteNeutralDescent=10.5f,ChuteDiveDescent=12f,ChuteBrakeDescent=8.5f;
    public const float ChuteTurnRate=85f;
    JetFlight jet;
    CharacterController motor;
    Transform suit,hand,nozzle;
    PilotRig rig;
    Transform pilotTemplate;
    float walkBlend,runBlend,carryBlend,swimBlend,airTime,chuteSpeed,chuteBank;
    readonly Dictionary<string,Material> colors=new Dictionary<string,Material>();
    readonly List<Transform> pumps=new List<Transform>();
    Transform stations,source;
    BoxCollider fuselage;
    LineRenderer hose;
    GameObject canopy;
    LineRenderer[] chuteLines;
    float yaw,tilt,cycle,fall;
    bool exhausted;
    float liftLag;
    float jumpBuffer,grace,landing;
    public bool Airborne=>Active && Position.y>0 && !motor.isGrounded && (fall>0 || fall< -3);
    public void Jump(){if(Active && Position.y>0)jumpBuffer=.12f;}
    void ResetStep(){
        liftLag=jumpBuffer=grace=landing=fall=0;walkBlend=runBlend=carryBlend=swimBlend=airTime=chuteSpeed=chuteBank=0;
        suit.localPosition=Vector3.zero;if(rig)rig.ResetPose();
    }
    void Awake(){
        // Production scenes still serialize the legacy block-man template.
        // Replace it in memory with the articulated Resources prefab before
        // Sortie.Start builds the world / pack and before Setup clones her.
        var prefab=Resources.Load<GameObject>("Pilot");
        if(!prefab)return;
        var template=Instantiate(prefab,transform,false);
        template.name="PilotArtV2";template.SetActive(false);
        if(pilotArt)pilotArt.gameObject.SetActive(false);
        pilotTemplate=template.transform;pilotArt=pilotTemplate;
    }
    public float Stamina {get;private set;}=100;
    public bool Carrying=>source!=null;
    public bool Active=>jet && jet.OnFoot;
    public Vector3 Position=>motor.transform.position;
    public bool NearJet=>Vector3.Distance(Position+Vector3.up,transform.position)<6.8f;
    public bool Fueling {get;private set;}
    public bool Repairing {get;private set;}
    public float RepairProgress {get;private set;}
    public bool CanopyActive=>canopy&&canopy.activeSelf;
    public bool RepairNeeded => jet && (jet.Health<jet.MaxHealth-.01f||jet.WingDamage>0||jet.EngineDamage>0||jet.TankDamage>0);
    public bool InRepairSpot {
        get {
            if(!Active||!jet.Grounded||jet.Speed>.01f||jet.Crashed||!NearJet)return false;
            if(jet.OnRunway)return true;
            foreach(var d in armories){
                float dx=transform.position.x-d.position.x,dz=transform.position.z-d.position.z;
                if(dx*dx+dz*dz<=520f*520f)return true;
            }
            return false;
        }
    }
    public bool CanRepair=>Active&&RepairNeeded&&InRepairSpot;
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
    public Transform AtArmory {
        get {
            if(!Active)return null;
            foreach(var depot in armories){
                var d=Position-depot.position;
                if(d.x>=0 && d.x<4 && Mathf.Abs(d.z)<5 && Mathf.Abs(d.y)<3)return depot;
            }
            return null;
        }
    }
    public bool AtFriendlyBase {
        get {
            if(!Active)return false;
            if(desk&&desk.home){
                float hx=Position.x-desk.home.position.x,hz=Position.z-desk.home.position.z;
                if(hx*hx+hz*hz<2000f*2000f)return true;
            }
            foreach(var depot in armories){
                float dx=Position.x-depot.position.x,dz=Position.z-depot.position.z;
                if(dx*dx+dz*dz<900f*900f)return true;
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
        rig=suit.GetComponent<PilotRig>();
        if(rig&&!rig.bound)rig.Bind();
        Transform gripParent=rig?rig.handR:null;
        hand=Node("Grip",gripParent,Vector3.zero);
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
        nozzle.gameObject.SetActive(false);RepairProgress=0;Repairing=false;return true;
    }
    public bool TryBoard(){
        if(!Active || !NearJet || Carrying || jet.Crashed || !jet.Grounded || (Sortie.Instance&&Sortie.Instance.Parachuting))return false;
        Board();return true;
    }
    void Board(){
        ResetStep();jet.OnFoot=false;source=null;Fueling=false;RepairProgress=0;Repairing=false;weapons.Service(0,false);fuselage.enabled=false;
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
        Sortie.Live&&Sortie.Instance.CanClaimBackup?"E   /   CLAIM SAME-TYPE BACKUP":
        Sortie.Live&&Sortie.Instance.RescuePending?"RESCUE ARRIVING   "+Mathf.CeilToInt(Sortie.Instance.RescueWait)+" s":
        Sortie.Live&&Sortie.Instance.Ejected&&!AtFriendlyBase?"HOLD R   /   CALL RESCUE":
        Sortie.Live&&Sortie.Instance.Ejected&&AtArmory!=null?"TO FRIENDLY ARMORY   /   CLAIM BACKUP":
        CanRepair?(Repairing?"REPAIRING   "+Mathf.RoundToInt(RepairProgress*100)+"%   /   RELEASE E TO STOP":"HOLD E   /   REPAIR AIRFRAME + MODULES"):
        desk && desk.Available?(weapons.Full?"H   /   CHANGE AIRCRAFT":"H  CHANGE JET     /     HOLD E  REARM"):
        AtDepot?(weapons.Full?"AMMO FULL":"HOLD E   /   REARM"):
        AtPump?"E   /   TAKE NOZZLE":NearJet?"F  BOARD   /   E AT PUMP OR DEPOT":"YELLOW PUMP   /   RED AMMO SIGN";
    public void Interact(bool press,bool held,bool stow,float dt){
        Fueling=false;Repairing=false;if(!Active){RepairProgress=0;return;}
        if(press&&!Carrying&&Sortie.Live&&Sortie.Instance.CanClaimBackup){Sortie.Instance.ClaimBackup();return;}
        bool repairing=held && !Carrying && CanRepair;
        if(repairing){
            Repairing=true;RepairProgress=Mathf.Clamp01(RepairProgress+dt/6f);
            if(RepairProgress>=1f){
                jet.RepairAtField();RepairProgress=0;Repairing=false;
                if(Sortie.Live)Sortie.Instance.PlayerRepaired();
            }
        }else RepairProgress=0;
        weapons.Service(dt,held && !Carrying && AtDepot && !repairing);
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
            if(Carrying){source=null;nozzle.gameObject.SetActive(false);}
            Stamina=Mathf.Max(0,Stamina-dt*(moving?(sprint?.32f:.23f):.16f));
            if(Stamina<=0){desk.ReturnHome();return;}
            cycle+=dt*(moving?(sprint?7.2f:5.8f):2.2f);
            Vector3 p=Position+walk*dt*(sprint?12:9);
            // Keep the shoulders/arms readable above the tactile ocean surface;
            // the root still stays below y=0 so water state and shore logic are unchanged.
            p.y=-.38f+.055f*Mathf.Sin(cycle);
            bool land=Physics.Raycast(p+walk*.6f+Vector3.up*15,Vector3.down,out var shore,16) && shore.collider.name=="Field";
            if(land)p=shore.point+Vector3.up*.15f;
            motor.enabled=false;motor.transform.position=p;motor.enabled=true;fall=0;
            airTime=0;walkBlend=runBlend=carryBlend=0;
            if(moving)yaw=Mathf.Atan2(walk.x,walk.z)*Mathf.Rad2Deg;
            suit.rotation=Quaternion.Euler(0,yaw,0);
            if(land){swimBlend=0;suit.localPosition=Vector3.zero;if(rig)rig.PoseGait(cycle,0,0,0,Time.time);return;}
            swimBlend=Mathf.MoveTowards(swimBlend,moving?1f:0f,dt*4.5f);
            suit.rotation*=Quaternion.Euler(Mathf.Lerp(20f,64f,swimBlend),0,0);
            suit.localPosition=Vector3.zero;
            if(rig)rig.PoseSwim(cycle,swimBlend,sprint?1f:0f,Time.time);
            return;
        }
        swimBlend=0;
        if(Stamina<=0)exhausted=true;
        if(Stamina>=15)exhausted=false;
        bool run=moving && sprint && !exhausted;
        Stamina=Mathf.Clamp(Stamina+dt*(run?-5:moving?5:10),0,100);
        Vector3 shift=walk*dt*(run?7:3.4f);
        if(Carrying && Vector3.Distance(Position+shift,source.position)>Reach)shift=Vector3.zero;
        grace=motor.isGrounded?.095f:grace-dt;
        bool launch=jumpBuffer>0 && grace>0;
        if(launch){jumpBuffer=grace=0;fall=7.4f;airTime=0f;}
        else {
            jumpBuffer-=dt;
            fall=motor.isGrounded?-2:Mathf.Max(-25,fall-18*dt);
        }
        var flags=motor.Move(shift+Vector3.up*fall*dt);
        if((flags&CollisionFlags.Above)!=0)fall=Mathf.Min(0,fall);
        if(motor.isGrounded && fall< -5)landing=.21f;
        landing=Mathf.Max(0,landing-dt);
        if(moving)suit.rotation=Quaternion.RotateTowards(suit.rotation,Quaternion.LookRotation(walk),dt*610);
        cycle+=dt*(run?13:9);
        walkBlend=Mathf.MoveTowards(walkBlend,moving?1f:0f,dt*9f);
        runBlend=Mathf.MoveTowards(runBlend,run?1f:0f,dt*5f);
        carryBlend=Mathf.MoveTowards(carryBlend,Carrying?1f:0f,dt*6f);
        if(rig){
            if(Airborne){
                airTime+=dt;
                float tuck=Mathf.Clamp01(airTime/.22f)*Mathf.Clamp01((.82f-airTime)/.30f);
                suit.localPosition=Vector3.up*rig.PoseAir(tuck,Mathf.Clamp01(-fall/8f),carryBlend);
            }else{
                airTime=0f;
                if(landing>0f){
                    float amount=Mathf.Sin(Mathf.Clamp01(landing/.21f)*Mathf.PI*.5f);
                    suit.localPosition=Vector3.up*rig.PoseLanding(amount,carryBlend);
                }else{
                    suit.localPosition=Vector3.up*rig.PoseGait(cycle,walkBlend,runBlend,carryBlend,Time.time);
                }
            }
        }
        if(Carrying){
            for(int i=0;i<=16;i++){
                float t=i/16f;
                var p=Vector3.Lerp(source.position+new Vector3(-.9f,1,0),hand.position,t);
                p.y=Mathf.Max(8.65f,p.y-2*t*(1-t));hose.SetPosition(i,p);
            }
        }
    }
    public void BeginParachute(Vector3 at){
        if(!pilotArt)return;
        ResetStep();source=null;Fueling=false;Repairing=false;RepairProgress=0;tilt=10f;cycle=0;Stamina=100;exhausted=false;
        motor.gameObject.SetActive(true);motor.enabled=false;motor.transform.position=at;motor.enabled=true;
        yaw=transform.eulerAngles.y;
        if(!canopy){
            canopy=new GameObject("Parachute canopy");canopy.transform.SetParent(suit,false);
            // Seven overlapping cells make a continuous arched ram-air canopy
            // instead of the old five separated cubes.
            for(int i=0;i<7;i++){
                var c=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());c.transform.SetParent(canopy.transform,false);
                float u=(i-3)/3f;
                c.transform.localPosition=new Vector3(u*1.68f,-u*u*.42f,0);
                c.transform.localScale=new Vector3(.59f,.24f,1.16f);
                c.GetComponent<Renderer>().sharedMaterial=Paint(i%2==0?"F3F6EE":"F45124");
            }
            canopy.transform.localPosition=new Vector3(0,4.25f,0);
            chuteLines=new LineRenderer[4];
            for(int i=0;i<4;i++){
                var line=new GameObject("Suspension line "+(i+1)).AddComponent<LineRenderer>();
                line.transform.SetParent(canopy.transform,false);line.useWorldSpace=true;line.positionCount=2;
                line.startWidth=line.endWidth=.014f;line.sharedMaterial=Paint("DAE6DC");
                chuteLines[i]=line;
            }
        }
        canopy.transform.localPosition=new Vector3(0,4.25f,0);canopy.transform.localRotation=Quaternion.identity;
        canopy.SetActive(true);suit.rotation=Quaternion.Euler(8,yaw,0);Cursor.lockState=CursorLockMode.Locked;
    }
    public void Chute(Vector2 axes,float dt){
        if(!Active)return;
        float turn=Mathf.Clamp(axes.x,-1f,1f),pitch=Mathf.Clamp(axes.y,-1f,1f);
        yaw+=turn*ChuteTurnRate*dt;
        chuteBank=Mathf.MoveTowards(chuteBank,turn,dt*4.2f);
        float target=pitch>.1f?ChuteForwardSpeed:pitch<-.1f?ChuteBrakeSpeed:ChuteNeutralSpeed;
        chuteSpeed=Mathf.MoveTowards(chuteSpeed,target,dt*(target>chuteSpeed?24f:20f));
        float descent=ChuteNeutralDescent+(pitch>0f?pitch*(ChuteDiveDescent-ChuteNeutralDescent):pitch*(ChuteNeutralDescent-ChuteBrakeDescent));
        var fwd=Quaternion.Euler(0,yaw,0)*Vector3.forward;
        motor.Move(fwd*chuteSpeed*dt+Vector3.down*descent*dt);
        suit.rotation=Quaternion.Euler(8f-5f*pitch,yaw,-15f*chuteBank);
        if(rig)rig.PoseParachute(chuteBank);
        if(canopy){
            canopy.transform.localPosition=new Vector3(-chuteBank*.30f,4.25f+Mathf.Sin(Time.time*3.2f)*.08f,-.08f-pitch*.20f);
            canopy.transform.localRotation=Quaternion.Euler(-2f-pitch*4f,0f,-chuteBank*10f);
            if(chuteLines!=null){
                for(int i=0;i<chuteLines.Length;i++){
                    float sx=(i&1)==0?-1f:1f,sz=(i&2)==0?-1f:1f;
                    chuteLines[i].SetPosition(0,suit.TransformPoint(new Vector3(sx*.22f,1.46f,sz*.08f)));
                    chuteLines[i].SetPosition(1,canopy.transform.TransformPoint(new Vector3(sx*1.48f,-.22f,sz*.5f)));
                }
            }
        }
        if(motor.isGrounded){
            if(canopy)canopy.SetActive(false);tilt=0;ResetStep();landing=.32f;
            if(Sortie.Live)Sortie.Instance.PilotLanded(false);
            return;
        }
        if(Position.y<=.05f){
            motor.enabled=false;var p=Position;p.y=-.38f;motor.transform.position=p;motor.enabled=true;
            if(canopy)canopy.SetActive(false);tilt=0;ResetStep();
            if(Sortie.Live)Sortie.Instance.PilotLanded(true);
        }
    }
    void Update(){
        if(Sortie.Block)return;
        if(Sortie.Instance&&Sortie.Instance.Parachuting){
            if(!Active)return;
            Cursor.lockState=CursorLockMode.Locked;
            Chute(new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),Time.deltaTime);
            return;
        }
        if(!Sortie.Instance && Input.GetKeyDown(KeyCode.R)){if(desk)desk.ReturnHome();else Board();return;}
        if(desk && desk.Open){Cursor.lockState=CursorLockMode.None;return;}
        if(!Sortie.Instance && Input.GetKeyDown(KeyCode.F2)){GroundTest();return;}
        if(Input.GetKeyDown(KeyCode.F)){
            if(!Active)Exit();else TryBoard();
        }
        if(!Active)return;
        Cursor.lockState=CursorLockMode.Locked;
        yaw+=Input.GetAxisRaw("Mouse X")*2.4f*Sortie.Mouse;tilt=Mathf.Clamp(tilt-Input.GetAxisRaw("Mouse Y")*2*Sortie.Mouse*(Sortie.InvertY?-1f:1f),-15,60);
        if(Input.GetKeyDown(KeyCode.Space))Jump();
        Walk(new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),Input.GetKey(KeyCode.LeftShift),Time.deltaTime);
        Interact(Input.GetKeyDown(KeyCode.E),Input.GetKey(KeyCode.E),Input.GetKeyDown(KeyCode.Q),Time.deltaTime);
        
    }
    public void TrainingAirborne(Vector3 at){
        Board();jet.Restart();jet.transform.position=at;
    }
    #if JET_QA
    public void FlyCheck(){Board();jet.Restart();jet.transform.position=WorldLayout.ScalePoint(new Vector3(-180,280,-1320));}
    public bool SettingsWaterForTest(){
        if(!Active)return false;
        motor.enabled=false;motor.transform.position=new Vector3(-805,-.5f,7000);motor.enabled=true;
        ResetStep();yaw=90;tilt=8;Stamina=100;exhausted=false;
        suit.rotation=Quaternion.Euler(0,yaw,0);
        return Active&&Position.y<=0;
    }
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
    public void CleanupTransient(){
        if(canopy)canopy.SetActive(false);Repairing=false;RepairProgress=0;Fueling=false;source=null;
        if(nozzle)nozzle.gameObject.SetActive(false);
    }
    #if JET_QA
    public void TeleportForTest(Vector3 p){
        if(!Active)return;
        motor.enabled=false;motor.transform.position=p;motor.enabled=true;ResetStep();Stamina=100;exhausted=false;
    }
    #endif
    #if JET_QA
    public void PlaceNearJetForTest(){
        if(!jet.OnFoot)return;
        motor.enabled=false;motor.transform.position=transform.position+new Vector3(3.1f,.3f,2.2f);motor.enabled=true;
        ResetStep();RepairProgress=0;Repairing=false;
    }
    #endif
    void OnDestroy(){
        if(Application.isPlaying){if(stations)Destroy(stations.gameObject);if(pilotTemplate)Destroy(pilotTemplate.gameObject);foreach(var m in colors.Values)Destroy(m);}
    }
}

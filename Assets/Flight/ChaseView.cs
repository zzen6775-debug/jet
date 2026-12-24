using UnityEngine;

public class ChaseView : MonoBehaviour
{
    public JetFlight jet;
    Vector2 orbit;
    bool looking;
    Quaternion follow;
    bool ready;
    public Quaternion Follow(float dt,bool reset)
    {
        if(!ready || reset) follow=jet.Heading;
        else follow=Quaternion.Slerp(follow,jet.Heading,1-Mathf.Exp(-dt/.16f));
        ready=true;
        return follow;
    }
    GroundCrew pilot;
    FleetDesk desk;
    void LateUpdate()
    {
        if(Sortie.Block && !(Sortie.InMenu&&!jet.OnFoot))return;
        if(pilot && pilot.Active){pilot.View(transform);blur=0;orbit=Vector2.zero;ready=false;return;}
        if(Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.F2)) orbit=Vector2.zero;
        looking=!Sortie.InMenu&&Input.GetMouseButton(2);
        float target=jet.Boosting?Mathf.Lerp(.067f,.14f,Mathf.InverseLerp(70,jet.BoostLimit,jet.Speed)):0;
        blur=Mathf.MoveTowards(blur,target,Time.deltaTime*.43f);
        Cursor.lockState=looking?CursorLockMode.Locked:CursorLockMode.None;
        if(looking) {
            orbit.x=Mathf.Repeat(180+orbit.x+Input.GetAxisRaw("Mouse X")*3,360)-180;
            orbit.y=Mathf.Clamp(orbit.y-Input.GetAxisRaw("Mouse Y")*3,-58,65);
        } else orbit=Vector2.MoveTowards(orbit,Vector2.zero,Time.deltaTime*300);
        var q=Follow(Time.deltaTime,Input.GetKeyDown(KeyCode.R))*Quaternion.Euler(orbit.y,orbit.x,0);
        var pos=jet.transform.position+q*new Vector3(0,7,-25);
        pos.y=Mathf.Max(pos.y,2);
        transform.SetPositionAndRotation(pos,q);
    }
    float blur;
    Material speedFX;
    void OnEnable()
    {
        var shader=Resources.Load<Shader>("SpeedBlur");
        if(shader && shader.isSupported)
            speedFX=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
    }
    void OnRenderImage(RenderTexture source,RenderTexture dest)
    {
        if(blur<.001f || !speedFX){ Graphics.Blit(source,dest); return; }
        speedFX.SetFloat("_Amount",blur);
        Graphics.Blit(source,dest,speedFX);
    }
    void OnDisable()
    {
        Cursor.lockState=CursorLockMode.None;
        if(speedFX) Destroy(speedFX);
    }
    JetWeapons weapons;
    Camera lens;
    void Start(){desk=jet.GetComponent<FleetDesk>();pilot=jet.GetComponent<GroundCrew>();weapons=jet.GetComponent<JetWeapons>();lens=GetComponent<Camera>();}
    public bool Aiming=>!looking && orbit.sqrMagnitude<.01f;
    GUIStyle font;
    void OnGUI()
    {
        if(Sortie.Block)return;
        if(Sortie.Instance||Event.current.type!=EventType.Repaint)return;
        float k=Screen.height/720f,w=Screen.width/k,x=w/2;
        GUI.matrix=Matrix4x4.Scale(new Vector3(k,k,1));
        if(desk && desk.Open){desk.Draw(x);return;}
        if(font==null)font=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        Color white=Color.white,amber=new Color(1,.68f,.24f),dark=new Color(.025f,.09f,.15f,.83f);
        void Bar(float a,float b,float width,float height,Color c){
            GUI.color=c;GUI.DrawTexture(new Rect(a,b,width,height),Texture2D.whiteTexture);GUI.color=white;
        }
        void Label(float center,float y,string str,int size,Color c){
            font.fontSize=size;font.normal.textColor=c;
            GUI.Label(new Rect(center-380,y,760,34),str,font);
        }
        if(pilot && pilot.Active){
            Bar(22,22,224,118,dark);Bar(22,22,4,118,amber);
            if(desk){
                Bar(w-248,22,226,48,dark);
                Label(w-135,29,desk.Code+"   /   "+(desk.Training?"TRAINING":weapons.Score+" PTS"),16,amber);
            }
            Label(134,27,$"FUEL     {jet.Fuel*100:0}%",16,white);
            Bar(42,63,184,6,Color.gray);Bar(42,63,184*jet.Fuel,6,amber);
            Label(134,75,$"STAMINA     {pilot.Stamina:0}",16,white);
            Bar(42,112,184,6,Color.gray);Bar(42,112,1.84f*pilot.Stamina,6,new Color(.25f,.89f,.8f));
            Bar(x-220,577,440,44,dark);Label(x,582,pilot.Hint,17,amber);
            if(weapons.RearmProgress>0)Bar(x-220,617,440*weapons.RearmProgress,4,amber);
            return;
        }
        Bar(22,22,194,106,dark);Bar(22,22,4,106,amber);
        Label(120,26,(desk?desk.Code:"JET 01")+"    /    "+(jet.Grounded?"GROUND":jet.Boosting?"BOOST":jet.ControlScale<1?$"CTRL {jet.ControlScale:P0}":"FLIGHT"),15,amber);
        Label(120,59,$"{jet.Speed*3.6f:0} km/h    {jet.transform.position.y:0} m",18,white);
        Bar(42,104,154,6,Color.gray);Bar(42,104,154*jet.Fuel,6,amber);
        if(!looking && orbit.sqrMagnitude<.01f && !jet.Crashed){
            foreach(int i in new[]{-1,1}){
                Bar(x+i*17-6,359,12,2,white);Bar(x-1,360+i*17-6,2,12,white);
            }
            Bar(x-2,358,4,4,white);
        }
        if(weapons){
            Bar(w-216,22,194,106,dark);Bar(w-26,22,4,106,amber);
            Label(w-119,26,"GUN   "+weapons.GunLabel,15,weapons.Gun==0?amber:white);
            Label(w-119,49,"AAM   "+weapons.MissileLabel,15,weapons.MaxMissiles>0 && weapons.Missiles==0?amber:white);
            Bar(w-216,133,194,34,dark);
            Label(w-119,133,"C   /   FLARES    "+weapons.Flares+" / "+JetWeapons.MaxFlares,15,weapons.Flares>0?white:amber);
            string help="";
            if(jet.Grounded){
                if(jet.Parked && !weapons.Full)help="F  EXIT TO REARM   /   SHIFT  THROTTLE";
                else if(jet.LiftReady)help="W  LIFT OFF    /    SPACE  BRAKE";
                else help="SHIFT  TO 216 km/h   /   SPACE  BRAKE";
            }else if(!jet.Crashed && weapons.Empty)
                help="VISIT FRIENDLY AMMO DEPOT";            if(help!=""){
                Bar(x-199,586,398,46,dark);
                Label(x,589,help,16,white);

            }
            var threat=(weapons.Incoming||weapons.RemoteWarning)?"MISSILE    /    C   FLARES":weapons.Diverted?"DIVERTED":weapons.Defense;
            if(!string.IsNullOrEmpty(threat) && !jet.Crashed){
                Bar(x-142,64,284,42,(weapons.Incoming||weapons.RemoteWarning)?new Color(.72f,.1f,.04f,.95f):dark);
                Label(x,68,threat,18,white);
            }
            string state=weapons.MaxMissiles==0?"GUNS":weapons.Missiles==0?"EMPTY":weapons.Lock>=1?"LOCKED":weapons.Target?"TRACKING":Input.GetMouseButton(1)?"SEEKING":"READY";
            Label(w-119,72,state+"   /   "+weapons.Score+" PTS",14,amber);
            Bar(w-196,110,154,6,Color.gray);Bar(w-196,110,154*weapons.Lock,6,amber);
            if(!looking && !jet.Crashed && orbit.sqrMagnitude<.01f){
                // Small dot shows the actual gun line during camera lag.
                Vector3 p=lens.WorldToScreenPoint(jet.transform.position+jet.transform.forward*JetWeapons.SightRange)/k;
                float px=p.x,py=720-p.y;
                Bar(px-3,py-3,6,6,dark);Bar(px-2,py-2,4,4,amber);
                if(weapons.Hit>0)foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
                    Bar(px+a*10-2,py+b*10-2,5,5,amber);
                if(weapons.Target){
                    Vector3 v=lens.WorldToScreenPoint(weapons.Target.position)/k;
                    float r=Mathf.Lerp(40,18,weapons.Lock);
                    Color c=weapons.Lock>=1?amber:white;
                    foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){
                        Bar(v.x+a*r-(a>0?10:0),720-v.y+b*r,11,2,c);
                        Bar(v.x+a*r,720-v.y+b*r-(b>0?10:0),2,11,c);
                    }
                }
            }
            if(weapons.KillFlash>0)Label(x,212,"TARGET DOWN",18,amber);
        }
        Bar(22,133,194,34,dark);
        Label(119,133,$"HP   {Mathf.CeilToInt(jet.Health)} / 100",16,jet.Health<50?amber:white);
        if(jet.Grounded){
            Bar(22,172,194,34,dark);
            Label(119,172,$"LANDING   -{jet.LandingLoss:0.#} HP",14,jet.LandingLoss>0?amber:white);
        }else if(!jet.Crashed && jet.transform.position.y<130){
            Bar(22,172,194,62,dark);
            Label(119,172,$"DESCENT   {jet.LandingAngle:0.0} / {jet.safeAngle:0}°",14,jet.LandingAngle>jet.safeAngle?amber:white);
            Label(119,198,$"LAND   ≤ {jet.safeKmh:0} km/h",14,jet.Speed*3.6f>jet.safeKmh?amber:white);
        }
        var warning=jet.Crashed?"AIRCRAFT LOST":jet.Fuel<=0?"ENGINE OFF":"";
        if(warning!=""){Bar(x-146,155,292,40,dark);Label(x,158,warning,18,amber);}
        Bar(x-345,664,690,36,dark);
        Label(x,665,"LMB  Gun    RMB  Lock    C  Flares    Esc  Exit",15,white);
    }
}

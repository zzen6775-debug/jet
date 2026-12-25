#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator ChuteMotionTest(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;world.map=0;Begin();
        yield return new WaitForSecondsRealtime(.30f);
        Vector3 ground=crew.Position;
        var rig=crew.Body.GetComponent<PilotRig>();
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.15f);
        transform.position=new Vector3(0,1500f,7000f);
        SCheck(TryEject()&&Ejected&&Parachuting&&crew.CanopyActive,"chute_test_starts_ejected_with_canopy");
        Time.timeScale=0f;
        Vector2 neutral=Vector2.zero,fwd=Vector2.up,brake=Vector2.down;
        void Advance(Vector2 a,int steps){for(int i=0;i<steps;i++)crew.Chute(a,.02f);}
        float Horizontal(Vector3 a,Vector3 b){a.y=0;b.y=0;return Vector3.Distance(a,b);}
        Advance(neutral,50);
        Vector3 p0=crew.Position;Advance(neutral,50);Vector3 p1=crew.Position;
        float neutralH=Horizontal(p0,p1),neutralD=p0.y-p1.y;
        Advance(fwd,25);p0=crew.Position;Advance(fwd,50);p1=crew.Position;
        float fwdH=Horizontal(p0,p1),fwdD=p0.y-p1.y;
        Advance(brake,25);p0=crew.Position;Advance(brake,50);p1=crew.Position;
        float brakeH=Horizontal(p0,p1),brakeD=p0.y-p1.y;
        float face0=crew.Facing;Advance(Vector2.right,13);float turned=Mathf.Abs(Mathf.DeltaAngle(face0,crew.Facing));
        SNumber("chute_neutral_descent_mps",neutralD);SNumber("chute_neutral_horizontal_mps",neutralH);
        SNumber("chute_dive_descent_mps",fwdD);SNumber("chute_dive_horizontal_mps",fwdH);
        SNumber("chute_brake_descent_mps",brakeD);SNumber("chute_brake_horizontal_mps",brakeH);SNumber("chute_turn_deg_per_0_26s",turned);
        SCheck(neutralD>9.8f,"chute_neutral_descent_increased_from_6_5");
        SCheck(neutralH>9.7f,"chute_neutral_horizontal_speed_increased_from_7");
        SCheck(fwdD>11.4f&&fwdH>14.8f,"chute_dive_is_faster_forward_and_faster_down");
        SCheck(brakeD>8.0f&&brakeD<neutralD&&brakeH>4.8f&&brakeH<neutralH,"chute_brake_flare_still_slower_but_faster_down_than_before");
        SCheck(turned>16f,"chute_turn_rate_increased");
        // Bring the canopy down onto the safe depot apron to verify auto-stow
        // and the knee-compressed parachute landing.
        crew.TeleportForTest(ground+Vector3.up*2.0f);
        int guard=0;while(Parachuting&&guard++<20)crew.Chute(neutral,.05f);
        SCheck(!Parachuting&&Ejected&&!crew.CanopyActive,"chute_landing_stows_canopy_and_keeps_pilot_alive");
        crew.Walk(Vector2.zero,false,.02f);
        float landingKnee=rig?Mathf.Abs(Mathf.DeltaAngle(0f,rig.kneeL.localEulerAngles.x)):0f;
        SNumber("chute_landing_knee_flex_deg",landingKnee);
        SCheck(landingKnee>40f,"chute_landing_triggers_crouch_absorb");
        Debug.Log("SETTINGS_SUMMARY chute failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator PilotAnimTest(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;world.map=0;Begin();
        yield return new WaitForSecondsRealtime(.30f);
        Time.timeScale=0f;page=0;
        var body=crew.Body;var rig=body.GetComponent<PilotRig>();
        SCheck(rig&&rig.spine&&rig.head&&rig.armL&&rig.armR&&rig.elbowL&&rig.elbowR&&rig.wristL&&rig.wristR&&
            rig.legL&&rig.legR&&rig.kneeL&&rig.kneeR&&rig.ankleL&&rig.ankleR,"pilot_has_full_articulated_rig");
        int verts=0,meshes=0;
        foreach(var mf in body.GetComponentsInChildren<MeshFilter>(true))if(mf.sharedMesh){verts+=mf.sharedMesh.vertexCount;meshes++;}
        SNumber("pilot_mesh_parts",meshes);SNumber("pilot_mesh_vertices",verts);
        SCheck(meshes>=15&&verts>4500,"pilot_model_detail_upgraded_from_blockimesh");
        Vector3 rest=crew.Position;
        float FootMin(){
            return Mathf.Min(rig.ankleL.GetComponent<MeshRenderer>().bounds.min.y,rig.ankleR.GetComponent<MeshRenderer>().bounds.min.y);
        }
        float AngleX(Transform t)=>Mathf.DeltaAngle(0f,t.localEulerAngles.x);
        // Idle stance: relaxed bent elbows, light knee bend, sole contact.
        crew.TeleportForTest(rest);
        for(int i=0;i<30;i++)crew.Walk(Vector2.zero,false,.02f);
        float idleFoot=FootMin()-crew.Position.y;
        float idleKnee=AngleX(rig.kneeL);
        SNumber("pilot_idle_foot_clearance_m",idleFoot);
        SCheck(idleKnee>2f&&idleKnee<10f,"pilot_idle_uses_soft_knee_stance");
        SCheck(Mathf.Abs(idleFoot)<.045f,"pilot_idle_boots_rest_on_ground");

        // Walk cycle.
        crew.TeleportForTest(rest);
        float walkMaxKnee=0f,walkMaxElbow=0f,walkMaxHip=0f,walkArmL=0f,walkArmR=0f,walkFoot=-999f;
        for(int i=0;i<90;i++){
            crew.Walk(new Vector2(0,1),false,.02f);
            float k=Mathf.Abs(AngleX(rig.kneeL));
            walkMaxKnee=Mathf.Max(walkMaxKnee,k,Mathf.Abs(AngleX(rig.kneeR)));
            walkMaxElbow=Mathf.Max(walkMaxElbow,Mathf.Abs(AngleX(rig.elbowL)),Mathf.Abs(AngleX(rig.elbowR)));
            walkMaxHip=Mathf.Max(walkMaxHip,Mathf.Abs(AngleX(rig.legL)),Mathf.Abs(AngleX(rig.legR)));
            walkArmL=Mathf.Max(walkArmL,AngleX(rig.armL));walkArmR=Mathf.Max(walkArmR,-AngleX(rig.armR));
            walkFoot=Mathf.Max(walkFoot,crew.Position.y-FootMin());
        }
        SNumber("pilot_walk_max_knee_deg",walkMaxKnee);SNumber("pilot_walk_max_elbow_deg",walkMaxElbow);SNumber("pilot_walk_max_hip_deg",walkMaxHip);
        SCheck(walkMaxHip>20f&&walkMaxKnee>25f&&walkMaxElbow>18f&&walkArmL>15f&&walkArmR>15f,"pilot_walk_cycles_hips_knees_elbows_and_opposite_arms");
        SNumber("pilot_walk_max_foot_sink_m",walkFoot);
        SCheck(walkFoot<.065f,"pilot_walk_feet_stay_above_ground");

        // Run cycle: larger knee and elbow flex than walking.
        crew.TeleportForTest(rest);
        float runMaxKnee=0f,runMaxElbow=0f,runMaxHip=0f,runFoot=-999f;
        for(int i=0;i<90;i++){
            crew.Walk(new Vector2(0,1),true,.02f);
            runMaxKnee=Mathf.Max(runMaxKnee,Mathf.Abs(AngleX(rig.kneeL)),Mathf.Abs(AngleX(rig.kneeR)));
            runMaxElbow=Mathf.Max(runMaxElbow,Mathf.Abs(AngleX(rig.elbowL)),Mathf.Abs(AngleX(rig.elbowR)));
            runMaxHip=Mathf.Max(runMaxHip,Mathf.Abs(AngleX(rig.legL)),Mathf.Abs(AngleX(rig.legR)));
            runFoot=Mathf.Max(runFoot,crew.Position.y-FootMin());
        }
        SNumber("pilot_run_max_knee_deg",runMaxKnee);SNumber("pilot_run_max_elbow_deg",runMaxElbow);SNumber("pilot_run_max_hip_deg",runMaxHip);
        SCheck(runMaxHip>walkMaxHip+10f&&runMaxKnee>walkMaxKnee+12f&&runMaxElbow>walkMaxElbow+12f,"pilot_run_has_stronger_stride_and_arm_drive_than_walk");
        SNumber("pilot_run_max_foot_sink_m",runFoot);
        SCheck(runFoot<.085f,"pilot_run_feet_stay_above_ground");

        // Jump: launch, tucked air pose, landing compression, recover grounded.
        crew.TeleportForTest(rest);
        for(int i=0;i<15;i++)crew.Walk(Vector2.zero,false,.02f);
        float startY=crew.Position.y,top=startY,jumpKnee=0f,jumpArm=0f,landFoot=-999f;
        crew.Jump();
        for(int i=0;i<110;i++){
            crew.Walk(Vector2.zero,false,.02f);
            top=Mathf.Max(top,crew.Position.y);
            if(crew.Airborne){
                jumpKnee=Mathf.Max(jumpKnee,Mathf.Abs(AngleX(rig.kneeL)),Mathf.Abs(AngleX(rig.kneeR)));
                jumpArm=Mathf.Max(jumpArm,-AngleX(rig.armL),-AngleX(rig.armR));
            }else if(i>25)landFoot=Mathf.Max(landFoot,crew.Position.y-FootMin());
        }
        SNumber("pilot_jump_height_m",top-startY);SNumber("pilot_jump_max_knee_deg",jumpKnee);SNumber("pilot_jump_arm_forward_deg",jumpArm);
        SCheck(top-startY>1.2f&&top-startY<1.9f,"pilot_jump_height_preserved");
        SCheck(jumpKnee>45f&&jumpArm>20f,"pilot_jump_tucks_knees_and_drives_arms");
        SCheck(!crew.Airborne&&Mathf.Abs(crew.Position.y-startY)<.12f,"pilot_jump_returns_grounded");
        SNumber("pilot_landing_foot_sink_m",landFoot);
        SCheck(landFoot<.075f,"pilot_landing_boots_stay_above_ground");

        // Surface swim: alternating front-crawl arms and flutter kick.
        SCheck(crew.SettingsWaterForTest(),"pilot_swim_test_starts_in_water");
        float armMin=999f,armMax=-999f,swimKneeMax=0f;
        for(int i=0;i<55;i++){
            crew.Walk(Vector2.up,true,.03f);
            float a=AngleX(rig.armL);armMin=Mathf.Min(armMin,a);armMax=Mathf.Max(armMax,a);
            swimKneeMax=Mathf.Max(swimKneeMax,Mathf.Abs(AngleX(rig.kneeL)),Mathf.Abs(AngleX(rig.kneeR)));
        }
        SNumber("pilot_swim_arm_sweep_deg",armMax-armMin);SNumber("pilot_swim_max_knee_deg",swimKneeMax);
        SCheck(armMax-armMin>70f&&swimKneeMax>18f,"pilot_swim_has_front_crawl_arm_sweep_and_flutter_kick");
        SCheck(crew.Position.y<=0f,"pilot_swim_stays_at_surface");

        Debug.Log("SETTINGS_SUMMARY pilot anim failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator PilotCapture(){
        yield return new WaitForSecondsRealtime(.75f);
        page=1;world.map=0;world.timeOfDay=0;
        yield return new WaitForSecondsRealtime(.55f);
        Begin();yield return new WaitForSecondsRealtime(.85f);
        Time.timeScale=0f;crew.enabled=false;uiCam.enabled=false;
        var chase=Camera.main.GetComponent<ChaseView>();chase.externalView=true;
        var body=crew.Body;var rig=body.GetComponent<PilotRig>();
        // Clear the apron for a clean hero render; the rest of the game is paused.
        foreach(var p in people)if(p)p.gameObject.SetActive(false);
        crew.TeleportForTest(new Vector3(0f,crew.Position.y,crew.Position.z-82f));
        Vector3 stage=crew.Position;
        Vector3 landStage=stage;
        // Idle hero three-quarter front. Character faces +Z.
        body.rotation=Quaternion.Euler(0,0,0);
        float off=rig.PoseGait(0f,0f,0f,0f,Time.time);body.localPosition=new Vector3(0,off,0);
        chase.externalPos=stage+new Vector3(1.55f,1.28f,3.85f);
        chase.externalRot=Quaternion.LookRotation((stage+new Vector3(0,1.02f,0))-chase.externalPos);
        view.fieldOfView=32f;
        yield return new WaitForSecondsRealtime(.25f);yield return VisualShot("33-avatar-idle");
        // Walk and run from a three-quarter side view; the phase is chosen mid-stride.
        off=rig.PoseGait(1.12f,1f,0f,0f,Time.time);body.localPosition=new Vector3(0,off,0);
        chase.externalPos=stage+new Vector3(3.35f,1.18f,1.10f);
        chase.externalRot=Quaternion.LookRotation((stage+new Vector3(0,.98f,0))-chase.externalPos);
        view.fieldOfView=33f;
        yield return new WaitForSecondsRealtime(.2f);yield return VisualShot("34-avatar-walk");
        off=rig.PoseGait(2.25f,1f,1f,0f,Time.time);body.localPosition=new Vector3(0,off,0);
        chase.externalPos=stage+new Vector3(3.35f,1.18f,1.15f);
        chase.externalRot=Quaternion.LookRotation((stage+new Vector3(0,.95f,0))-chase.externalPos);
        yield return new WaitForSecondsRealtime(.2f);yield return VisualShot("35-avatar-run");
        // Air pose, slightly lifted to read the tucked knees and thrown arms.
        rig.PoseAir(1f,0f,0f);body.localPosition=Vector3.up*.36f;
        chase.externalPos=stage+new Vector3(4.4f,1.66f,2.3f);
        chase.externalRot=Quaternion.LookRotation((stage+new Vector3(0,1.32f,0))-chase.externalPos);
        yield return new WaitForSecondsRealtime(.2f);yield return VisualShot("36-avatar-jump");
        // Surface swim pose at the existing neutral water channel.
        crew.TeleportForTest(new Vector3(-805f,-.38f,7000f));
        stage=crew.Position;body.rotation=Quaternion.Euler(0,0,0)*Quaternion.Euler(64f,0,0);body.localPosition=Vector3.zero;
        rig.PoseSwim(.9f,1f,1f,Time.time);
        chase.externalPos=stage+new Vector3(3.2f,1.68f,3.8f);
        chase.externalRot=Quaternion.LookRotation((stage+new Vector3(0,.24f,.62f))-chase.externalPos);
        view.fieldOfView=33f;
        yield return new WaitForSecondsRealtime(.25f);yield return VisualShot("37-avatar-swim");
        // Parachute glide pose with the deployed canopy and wind sway.
        crew.TeleportForTest(landStage+Vector3.up*5f);
        crew.BeginParachute(landStage+Vector3.up*5f);
        crew.Chute(Vector2.zero,.02f);
        stage=crew.Position;
        chase.externalPos=stage+new Vector3(4.8f,3.2f,6.2f);
        chase.externalRot=Quaternion.LookRotation((stage+new Vector3(0,2.4f,0))-chase.externalPos);
        view.fieldOfView=36f;
        yield return new WaitForSecondsRealtime(.25f);yield return VisualShot("38-avatar-parachute");
        uiCam.enabled=true;chase.externalView=false;Time.timeScale=1f;
        Debug.Log("PILOT_CAPTURE_DONE "+VisualDir());Application.Quit(0);
    }
}
#endif

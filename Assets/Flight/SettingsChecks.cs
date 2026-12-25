#if JET_QA
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// Step 01 regression: the settings overlay must not freeze the simulation or
// leave a queued gun trigger behind.  Run the JET_QA build with one of:
//   --settings-test
//   --settings-room-host   (start first, then start a second process with...)
//   --settings-room-peer
public partial class Sortie {
    int settingsFailures;

    void SCheck(bool ok,string name){
        if(!ok)settingsFailures++;
        Debug.Log("SETTINGS_CHECK "+name+" "+(ok?"PASS":"FAIL"));
    }

    void SNumber(string name,float value){
        Debug.Log("SETTINGS_NUM "+name+" "+value.ToString("F3",CultureInfo.InvariantCulture));
    }

    // Opening the overlay while already airborne must leave the aircraft moving
    // under zero pilot input, with no shots and no queued tap after it closes.
    IEnumerator SettingsFlightCheck(string label,bool positiveControl,float minTime){
        crew.FlyCheck();
        yield return new WaitForSecondsRealtime(.40f);
        float t0=world.time;
        Vector3 p0=transform.position;
        Vector3 forward0=transform.forward;
        float speed0=jet.Speed;
        float fuel0=jet.Fuel;
        int gun0=w.Gun;
        int flares0=w.Flares;

        panel=3;Cursor.lockState=CursorLockMode.None;
        w.ArmTriggerForTest(); // a trigger already queued must be discarded, not fired
        yield return new WaitForSecondsRealtime(5f);
        float moved=Vector3.Distance(p0,transform.position);
        float headingDelta=Vector3.Angle(forward0,transform.forward);
        SNumber(label+"_clock_delta",world.time-t0);
        SNumber(label+"_moved_m",moved);
        SNumber(label+"_speed_delta",jet.Speed-speed0);
        SNumber(label+"_heading_delta_deg",headingDelta);
        SCheck(world.time-t0>=minTime,label+"_world_clock_runs");
        SCheck(moved>200f,label+"_aircraft_keeps_flying");
        SCheck(Mathf.Abs(jet.Speed-speed0)<8f,label+"_speed_stays_in_cruise");
        SCheck(headingDelta<.05f,label+"_heading_holds_without_residual_steer");
        SCheck(jet.Fuel<fuel0-.005f,label+"_fuel_keeps_burning");
        SCheck(w.Gun==gun0&&w.Flares==flares0,label+"_weapons_did_not_fire");
        SCheck(!w.TriggerQueuedForTest,label+"_stale_trigger_cleared");
        SCheck(!jet.Crashed&&!jet.Grounded,label+"_still_airborne");

        // Click the real settings back-button rectangle through the existing QA UI path.
        Probe(1073,123);
        SCheck(panel==0,label+"_back_button_closes");
        float closedAt=world.time;
        Vector3 closedPos=transform.position;
        Vector3 closedForward=transform.forward;
        yield return new WaitForSecondsRealtime(.55f);
        SCheck(world.time>closedAt+.35f,label+"_world_clock_runs_after_back");
        SCheck(Vector3.Distance(closedPos,transform.position)>30f,label+"_aircraft_keeps_flying_after_back");
        SCheck(Vector3.Angle(closedForward,transform.forward)<.05f,label+"_no_residual_steer_after_back");
        SCheck(w.Gun==gun0,label+"_no_shots_after_back");

        if(positiveControl){
            w.ArmTriggerForTest();
            yield return new WaitForSecondsRealtime(.18f);
            SCheck(w.Gun==gun0-1,label+"_positive_control_gun_fires_after_menu");
        }
    }

    IEnumerator SettingsSoloTest(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.80f);
        yield return SettingsFlightCheck("solo",true,4.5f);

        // Water check: world and crew stamina continue while settings are open.
        desk.ReturnHome();
        yield return new WaitForSecondsRealtime(.30f);
        bool water=crew.SettingsWaterForTest();
        SCheck(water&&crew.Active,"water_setup");
        yield return new WaitForSecondsRealtime(.25f);
        float stamina0=crew.Stamina;
        float t0=world.time;
        Vector3 p0=crew.Position;
        int gun0=w.Gun;
        panel=3;Cursor.lockState=CursorLockMode.None;
        w.ArmTriggerForTest();
        yield return new WaitForSecondsRealtime(1.6f);
        float xz=Mathf.Sqrt((crew.Position.x-p0.x)*(crew.Position.x-p0.x)+(crew.Position.z-p0.z)*(crew.Position.z-p0.z));
        SNumber("water_stamina_delta",crew.Stamina-stamina0);
        SNumber("water_xz_drift",xz);
        SCheck(world.time-t0>=1.2f,"water_world_clock_runs");
        SCheck(water&&crew.Active&&crew.Stamina<stamina0-.1f,"water_stamina_keeps_draining");
        SCheck(xz<.2f,"water_no_horizontal_drift");
        SCheck(w.Gun==gun0&&!w.TriggerQueuedForTest,"water_weapons_stay_silent");
        float stBeforeClose=crew.Stamina;
        float tBeforeClose=world.time;
        Probe(1073,123);
        SCheck(panel==0,"water_back_button_closes");
        yield return new WaitForSecondsRealtime(.55f);
        SCheck(world.time>tBeforeClose+.35f,"water_world_clock_runs_after_back");
        SCheck(crew.Stamina<stBeforeClose-.03f,"water_treading_after_back");
        SCheck(w.Gun==gun0,"water_no_shots_after_back");

        Debug.Log("SETTINGS_SUMMARY solo failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator SettingsRoomHostTest(){
        yield return new WaitForSecondsRealtime(.70f);
        string path=Path.Combine(Path.GetTempPath(),"jet-step01-room.txt");
        try{File.Delete(path);}catch{}
        page=1;
        // Invite() chooses loopback only while test is true; the legacy Update
        // checks this same flag for its old --room-test flow, so turn it off again.
        bool wasTest=test;test=true;Invite();test=wasTest;
        if(string.IsNullOrEmpty(invite)){SCheck(false,"room_host_listen");Application.Quit(1);yield break;}
        File.WriteAllText(path,invite);
        float deadline=Time.realtimeSinceStartup+24f;
        while(!peers.Any(p=>p.id>0)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!peers.Any(p=>p.id>0)){
            SCheck(false,"room_host_peer_joined");Application.Quit(1);yield break;
        }
        SCheck(true,"room_host_peer_joined");
        Begin();
        yield return new WaitForSecondsRealtime(.85f);
        yield return SettingsFlightCheck("room_host",false,4.0f);
        yield return new WaitForSecondsRealtime(4.5f);
        try{File.Delete(path);}catch{}
        Debug.Log("SETTINGS_SUMMARY room_host failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator SettingsRoomPeerTest(){
        string path=Path.Combine(Path.GetTempPath(),"jet-step01-room.txt");
        float deadline=Time.realtimeSinceStartup+28f;
        while(!File.Exists(path)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!File.Exists(path)){
            SCheck(false,"room_peer_invite_file");Application.Quit(1);yield break;
        }
        string code=File.ReadAllText(path).Trim();
        page=1;entered=code;Join();
        deadline=Time.realtimeSinceStartup+15f;
        while(page!=2&&Time.realtimeSinceStartup<deadline)yield return null;
        if(page!=2){
            SCheck(false,"room_peer_begin");Application.Quit(1);yield break;
        }
        SCheck(true,"room_peer_begin");
        yield return new WaitForSecondsRealtime(.85f);
        yield return SettingsFlightCheck("room_peer",false,3.8f);
        yield return new WaitForSecondsRealtime(.60f);
        Debug.Log("SETTINGS_SUMMARY room_peer failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

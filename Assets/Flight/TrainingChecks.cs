#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step14Test(){
        yield return new WaitForSecondsRealtime(.70f);
        string oldFolder=PilotStore.TestFolder;PilotStore.TestFolder=null;PilotStore.SignOut();
        float oldScale=PlayerPrefs.GetFloat(PilotStore.Preference("UiScale"),1f);
        int oldInvert=PlayerPrefs.GetInt(PilotStore.Preference("InvertY"),0),oldEject=PlayerPrefs.GetInt(PilotStore.Preference("EjectSlot"),0);

        page=1;Probe(135,577); // real lobby "训练 提前量" button
        yield return null;
        SCheck(page==2&&TrainingMatch&&TrainingKind==0,"lobby_training_button_starts_lead_drill");
        var target=world.jets[TeamSize];
        SCheck(!target.ground&&!target.foot&&(target.p-transform.position).magnitude>300f,"lead_drill_has_flying_target_ahead");
        int wallet0=w.Score,blue0=world.blue,red0=world.red,victories0=world.victories[Me];
        Reward(250,"test_training");GrantAssistCredit();
        SCheck(w.Score==wallet0&&matchAssists==0,"training_blocks_personal_rewards");
        int life=target.life;
        int gun=GunDamageOf(desk.Current),shots=Mathf.CeilToInt(MaxHpOf(target.model)/(float)gun);
        for(int i=0;i<shots;i++)Strike(Me,TeamSize,gun,"gun",life);
        SCheck(world.jets[TeamSize].dead&&world.blue==blue0&&world.red==red0&&world.victories[Me]==victories0,"training_kill_changes_no_team_score_or_stats");

        trainingPending=1;Begin();yield return null;
        SCheck(TrainingMatch&&TrainingKind==1,"flare_drill_starts");
        trainingTimer=0f;UpdateTraining(.02f);
        SCheck(w.Incoming,"flare_drill_spawns_incoming_guided_missile");
        trainingPending=2;Begin();yield return null;
        SCheck(TrainingMatch&&TrainingKind==2&&!jet.Grounded&&jet.EngineDamage==2,"forced_landing_drill_starts_with_black_smoke_engine");
        trainingPending=3;Begin();yield return null;
        SCheck(TrainingMatch&&TrainingKind==3&&CanEject&&transform.position.y>=MinEjectHeight,"ejection_drill_starts_above_safe_height");

        trainingPending=-1;Begin();yield return null;
        SCheck(!TrainingMatch&&TrainingKind==-1&&w.Score==StartingCash&&desk.Owned==0&&desk.Current==0,"formal_match_after_training_is_clean");

        uiScale=.8f;invertY=true;ejectSlot=2;
        PlayerPrefs.SetFloat(PilotStore.Preference("UiScale"),uiScale);
        PlayerPrefs.SetInt(PilotStore.Preference("InvertY"),1);PlayerPrefs.SetInt(PilotStore.Preference("EjectSlot"),2);PlayerPrefs.Save();
        LoadOptions();
        SCheck(Mathf.Abs(uiScale-.8f)<.001f&&invertY&&Sortie.InvertY&&EjectKey==KeyCode.J&&EjectKeyName=="J","display_scale_invert_y_and_eject_rebind_load_from_prefs");
        unit=0f;DrawDisplay();
        float expected=Mathf.Min(Screen.width/1280f,Screen.height/720f)*.8f;
        SCheck(Mathf.Abs(unit-expected)<.001f,"display_scale_changes_all_ui_and_pointer_unit_together");
        Vector2 design=new Vector2(1073,123),physical=new Vector2(Screen.width*.5f+(design.x-640)*unit,Screen.height*.5f+(360-design.y)*unit);
        Vector2 roundTrip=new Vector2(640+(physical.x-Screen.width*.5f)/unit,360-(physical.y-Screen.height*.5f)/unit);
        SCheck((roundTrip-design).magnitude<.01f,"scaled_pointer_maps_back_to_same_button_coordinate");
        world.time=Duration-181f;bool before=FinalThreeMinutesActive;
        world.time=Duration-180f;bool at=FinalThreeMinutesActive;
        SCheck(!before&&at,"last_three_minute_highlight_starts_at_180_seconds");

        PlayerPrefs.SetFloat(PilotStore.Preference("UiScale"),oldScale);PlayerPrefs.SetInt(PilotStore.Preference("InvertY"),oldInvert);PlayerPrefs.SetInt(PilotStore.Preference("EjectSlot"),oldEject);PlayerPrefs.Save();
        LoadOptions();PilotStore.TestFolder=oldFolder;PilotStore.SignOut();
        Debug.Log("SETTINGS_SUMMARY step14 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator MissileFlightTest(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        w.Score=5000;bool equipped=desk.Equip(1)&&desk.Equip(2)&&desk.Equip(3)&&desk.Equip(4);
        SCheck(equipped&&desk.Current==4,"missile_test_uses_jet05");
        crew.FlyCheck();
        w.Configure(4);w.ResetRange();
        SCheck(Mathf.Abs(w.missileSpeed-570f)<.01f&&Mathf.Abs(w.missileTurnAccel-450f)<.01f,
            "missile_speed_doubled_to_570_and_turn_coefficient_450");
        float oldRate=JetWeapons.BaseMissileTurnAccel/JetWeapons.BaseMissileSpeed*Mathf.Rad2Deg;
        float newRate=w.MissileTurnRateDegrees;
        SNumber("missile_old_turn_rate_deg_s",oldRate);
        SNumber("missile_new_turn_rate_deg_s",newRate);
        SCheck(Mathf.Abs(newRate/oldRate-JetWeapons.MissileTurnRateScale)<.001f&&newRate>45f,"missile_angular_turn_rate_raised_to_6x_and_over_45_deg_s");

        // Freeze the live match and step only JetFlight/JetWeapons so the
        // incoming-missile geometry is deterministic. JET 05 pulls full up +
        // full right bank without flares: the hardest ordinary pure-flight dodge.
        page=0;Time.timeScale=0f;
        float spent;bool diverted;

        string RunThreat(float speed,float turn,float distance,bool flare,out float time,bool fullTurn,
            out string defense){
            w.ResetRange();w.missileSpeed=speed;w.missileTurnAccel=turn;
            jet.Restart();
            jet.transform.SetPositionAndRotation(new Vector3(0,500,7000),Quaternion.identity);
            w.BotLaunch(TeamSize,jet.transform.position-Vector3.forward*distance);
            float t=0f;bool dropped=false;diverted=false;
            while(t<14f&&(w.Incoming||w.Diverted)){
                if(flare&&!dropped&&t>=.10f){
                    int flaresBefore=w.Flares;w.flareChance=1f;w.DropFlares();dropped=true;
                    diverted=w.Diverted&&!w.Incoming&&w.Flares==flaresBefore-1;
                    if(!diverted)break;
                }
                if(fullTurn)jet.Step(.02f,-1f,1f,false,false);
                else jet.Step(.02f,0f,0f,false,false);
                w.Tick(.02f,false);t+=.02f;
            }
            time=t;defense=w.Defense;
            return w.Defense;
        }
        bool Hit(string defense)=>defense=="TRAINING HIT"||defense=="MISSILE HIT";

        // Baseline and requested tuning at the typical AI launch envelope.
        float tunedSpeed=w.missileSpeed,tunedTurn=w.missileTurnAccel;
        int oldEvaded=0,newHits=0;
        foreach(float distance in new[]{300f,420f,600f,900f}){
            RunThreat(190f,25f,distance,false,out spent,true,out var oldDefense);
            Debug.Log("MISSILE_EVADE old d="+distance+" outcome="+oldDefense+" t="+spent);
            RunThreat(tunedSpeed,tunedTurn,distance,false,out spent,true,out var newDefense);
            Debug.Log("MISSILE_EVADE new d="+distance+" outcome="+newDefense+" t="+spent);
            if(!Hit(oldDefense))oldEvaded++;
            if(Hit(newDefense))newHits++;
        }
        SCheck(oldEvaded==4,"legacy_missile_evaded_by_full_turn_baseline");
        SCheck(newHits==4,"boosted_missile_catches_max_turn_jet_at_all_launch_ranges");
        RunThreat(tunedSpeed,tunedTurn,420f,false,out spent,false,out var straightDefense);
        Debug.Log("MISSILE_EVADE new_straight d=420 outcome="+straightDefense+" t="+spent);
        SCheck(Hit(straightDefense),"boosted_missile_hits_non_evading_target");
        RunThreat(tunedSpeed,tunedTurn,420f,true,out spent,true,out var flareDefense);
        Debug.Log("MISSILE_EVADE new_fullturn_plus_flare d=420 outcome="+flareDefense+" t="+spent+" diverted="+diverted);
        SCheck(diverted&&!Hit(flareDefense),"flare_burst_diverts_boosted_missile_and_saves_max_turn_jet");

        Debug.Log("MISSILE_TUNING speed="+JetWeapons.TunedMissileSpeed+" turn_coeff="+JetWeapons.TunedMissileTurnAccel+
            " speed_scale="+JetWeapons.MissileSpeedScale+" turn_rate_scale="+JetWeapons.MissileTurnRateScale);
        // JET 02 is the V2 fleet's highest-turn airframe: verify the same
        // ordinary full-turn dodge cannot shake the tuned seeker either.
        jet.Tune(JetSpec.Fleet[1]);int jet02Hits=0;
        foreach(float distance in new[]{300f,420f,600f,900f}){
            RunThreat(tunedSpeed,tunedTurn,distance,false,out spent,true,out var jet02Defense);
            Debug.Log("MISSILE_EVADE jet02 d="+distance+" outcome="+jet02Defense+" t="+spent);
            if(Hit(jet02Defense))jet02Hits++;
        }
        SCheck(jet02Hits==4,"boosted_missile_catches_max_turn_jet02_at_all_launch_ranges");
        Debug.Log("SETTINGS_SUMMARY missile failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

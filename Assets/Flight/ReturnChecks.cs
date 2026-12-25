#if JET_QA
using System.Collections;
using System.Linq;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step11Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        w.Score=1000;bool bought=desk.Equip(1);
        SCheck(bought&&desk.Current==1,"backup_test_uses_owned_different_model");

        // Eject from JET 02, land at the main armory, claim exactly that model.
        crew.FlyCheck();TryEject();
        SCheck(AbandonedModel==1&&Parachuting&&crew.CanopyActive,"ejection_tracks_last_model_and_shows_canopy");
        var main=crew.armories.First(d=>Mathf.Abs(d.position.z-desk.home.position.z)<1);
        crew.TeleportForTest(main.position+new Vector3(.7f,.29f,0));
        crew.Chute(Vector2.zero,.1f);
        SCheck(!Parachuting&&CanClaimBackup&&!HasAvailableAircraft,"landed_at_main_armory_can_claim_backup");
        SCheck(!crew.TryBoard(),"claimed_not_yet_boarded");
        int lifeBefore=world.jets[Me].life;
        crew.Interact(true,false,false,.02f);
        SCheck(!Ejected&&desk.Current==1&&!jet.Crashed&&jet.Grounded,"main_armory_claim_restores_same_model_not_switched");
        SCheck(!CanClaimBackup&&!ClaimBackup(),"having_available_aircraft_blocks_second_backup");
        SCheck(crew.Active,"claim_does_not_teleport_pilot_into_cockpit");
        yield return null;yield return null;
        SCheck(world.jets[Me].life==lifeBefore+1&&world.jets[Me].model==1&&world.jets[Me].hp==100,"host_respawn_after_backup_claim_new_life_full_hull");

        // Forward airport backup must also stay on JET 02; the main-only hangar cannot switch it.
        crew.FlyCheck();TryEject();
        var forward=crew.armories.First(d=>Mathf.Abs(d.position.z-desk.home.position.z)>1000);
        crew.TeleportForTest(forward.position+new Vector3(.7f,.29f,0));
        crew.Chute(Vector2.zero,.1f);
        SCheck(CanClaimBackup&&!desk.Available,"forward_armory_can_claim_but_not_open_main_hangar");
        lifeBefore=world.jets[Me].life;
        crew.Interact(true,false,false,.02f);
        SCheck(!Ejected&&desk.Current==1&&Mathf.Abs(jet.transform.position.x-(forward.position.x+48f))<.01f,"forward_backup_appears_on_its_runway_same_model");
        w.Score=1000;bool switched=desk.Equip(0);
        SCheck(!switched&&desk.Current==1,"forward_airport_cannot_use_backup_to_switch_model");
        yield return null;yield return null;
        SCheck(world.jets[Me].life==lifeBefore+1&&world.jets[Me].ground&&world.jets[Me].hp==100,"forward_backup_authoritatively_respawns_new_life");

        // Eject, swim from water to an adjacent shore, then call rescue from neutral land.
        crew.FlyCheck();TryEject();
        SCheck(crew.SettingsWaterForTest()&&Ejected,"pilot_enters_water_after_eject");
        crew.Chute(Vector2.zero,.02f);
        SCheck(!Parachuting,"water_contact_finishes_parachute");
        for(int i=0;i<2800&&crew.Position.y<=0;i++)crew.Walk(Vector2.up,true,.1f);
        SCheck(crew.Position.y>0,"swimmer_can_cross_to_adjacent_shore");
        SCheck(Ejected&&!crew.AtFriendlyBase,"neutral_shore_is_remote_not_friendly_base");
        int walletBefore=Wallet,blueBefore=world.blue,redBefore=world.red;
        SCheck(CanStartRescue&&TryStartRescue()&&RescuePending&&Mathf.Abs(RescueWait-RescueWaitSeconds)<.01f,"remote_shore_can_call_rescue_with_wait");
        for(int i=0;i<420&&RescuePending;i++)HandleRescue(.02f);
        SCheck(!Ejected&&!RescuePending&&RescueWait==0&&RescueHold==0,"rescue_returns_home_and_clears_timer");
        SCheck(Wallet==walletBefore&&world.blue==blueBefore&&world.red==redBefore,"rescue_gives_no_return_reward");
        SCheck(!jet.Crashed&&jet.Grounded&&crew.Active&&!crew.CanopyActive,"rescue_arrives_as_pilot_back_at_home_not_in_air");
        yield return null;

        // Water exhaustion still kills the pilot and sends them home.
        crew.FlyCheck();TryEject();crew.SettingsWaterForTest();crew.Chute(Vector2.zero,.02f);
        for(int i=0;i<7000&&Ejected;i++)crew.Walk(Vector2.zero,false,.1f);
        SCheck(!Ejected&&!Parachuting&&!RescuePending&&crew.Active&&!jet.Crashed&&jet.Grounded,"water_exhaustion_still_kills_pilot_and_respawns_at_home");
        yield return null;

        // Ending a match while a rescue is pending removes both the countdown and parachute.
        crew.FlyCheck();TryEject();
        SCheck(crew.CanopyActive&&Parachuting,"setup_live_parachute_before_match_end");
        crew.TeleportForTest(new Vector3(WorldLayout.Fuels[0].x,8.45f,7000));
        crew.Chute(Vector2.zero,.1f);
        SCheck(!Parachuting&&TryStartRescue()&&RescuePending,"setup_pending_rescue_before_match_end");
        End();
        SCheck(page==3&&!Ejected&&!Parachuting&&!RescuePending&&RescueWait==0&&RescueHold==0&&!crew.CanopyActive,"match_end_clears_rescue_timer_and_canopy");
        Debug.Log("SETTINGS_SUMMARY step11 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

#if JET_QA
using System.Collections;
using System.IO;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step13Test(){
        yield return new WaitForSecondsRealtime(.70f);
        string oldFolder=PilotStore.TestFolder;
        string folder=Path.Combine(Application.temporaryCachePath,"jet-step13-"+System.Guid.NewGuid().ToString("N"));
        PilotStore.TestFolder=folder;PilotStore.SignOut();
        var create=PilotStore.Enter(true,"Step13Alpha","Passw0rd!",0);
        while(!create.IsCompleted)yield return null;
        SCheck(create.Result==""&&PilotStore.Current!=null,"step13_local_account_created");
        qaBattleReport=true;page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        string report=BattleReport.CurrentPath;

        // Assist: damage first, another enemy-side attacker lands the kill.
        var victim=world.jets[TeamSize];victim.foot=false;victim.ground=false;victim.dead=false;victim.hp=MaxHpOf(victim.model);victim.wing=victim.engine=victim.tank=0;victim.roll=0;victim.lastModule=-1;
        bots[TeamSize].duty=Duty.Patrol;bots[TeamSize].airTime=0;int life3=victim.life;
        int wallet0=Wallet;
        int gd0=GunDamageOf(desk.Current),gd1=GunDamageOf(world.jets[1].model);
        int setupHits=Mathf.FloorToInt((victim.hp-gd1)/gd0)+1;
        for(int i=0;i<setupHits;i++)Strike(Me,TeamSize,gd0,"gun",life3);
        SCheck(!victim.dead&&victim.hp>0&&victim.hp<=gd1,"assist_setup_damage_applied");
        int walletAfterDamage=Wallet;
        SCheck(walletAfterDamage==wallet0,"nonlethal_hit_gives_no_points");
        SCheck(Strike(1,TeamSize,gd1,"gun",life3)&&world.jets[TeamSize].dead,"assist_setup_ally_finishes_kill");
        SCheck(Wallet==wallet0+AssistReward&&matchAssists==1,"assist_gives_small_personal_points_once");
        int blueAfterKill=world.blue;
        SCheck(!Strike(1,TeamSize,gd1,"gun",life3)&&world.blue==blueAfterKill,"one_kill_adds_team_score_once");
        SCheck(Wallet==wallet0+AssistReward,"assist_points_are_not_repeated_by_wreck");

        // Damaged safe landing: one reward per damage episode, plus low-fuel/black-smoke medals.
        crew.GroundTest();int life=world.jets[Me].life;
        ApplyDamage(75,false,75,life,1,2,1,1);
        jet.SetFuelForTest(.10f);
        int walletBeforeLanding=Wallet;
        OnLocalTouchdown();
        SCheck(Wallet==walletBeforeLanding+SafeReturnReward&&matchReturns==1,"damaged_safe_return_rewarded_once");
        SCheck((matchMedals&1)!=0&&(matchMedals&2)!=0,"low_fuel_and_black_smoke_medals_recorded");
        OnLocalTouchdown();SCheck(Wallet==walletBeforeLanding+SafeReturnReward&&matchReturns==1,"repeated_touchdown_does_not_farm_return_points");
        jet.RepairAtField();OnLocalTouchdown();
        SCheck(Wallet==walletBeforeLanding+SafeReturnReward,"repaired_aircraft_has_no_return_reward");

        // Self-return after damage and a water landing earns the small return bonus and swim medal.
        crew.FlyCheck();life=world.jets[Me].life;
        ApplyDamage(75,false,75,life,1,2,1,1);
        SCheck(TryEject()&&Ejected&&Parachuting,"self_return_setup_ejected");
        SCheck(crew.SettingsWaterForTest(),"self_return_setup_water");
        crew.Chute(Vector2.zero,.02f);
        SCheck(!Parachuting&&landedInWater,"self_return_water_landing_latched");
        var main=crew.armories[0];
        foreach(var d in crew.armories)if(Mathf.Abs(d.position.z-desk.home.position.z)<1)main=d;
        crew.TeleportForTest(main.position+new Vector3(.7f,.29f,0));
        int walletBeforeClaim=Wallet;int returnsBefore=matchReturns;
        SCheck(CanClaimBackup&&ClaimBackup(),"self_return_claim_backup_succeeded");
        SCheck(Wallet==walletBeforeClaim+SelfReturnReward&&matchReturns==returnsBefore+1,"self_return_gives_small_points_once");
        SCheck((matchMedals&4)!=0,"swim_back_medal_recorded");
        SCheck(!ClaimBackup(),"cannot_claim_second_self_return_reward");
        int finalWallet=Wallet;
        End();
        SCheck(File.Exists(report),"battle_report_available_for_reward_audit");
        string audit=File.Exists(report)?File.ReadAllText(report):"";
        SCheck(audit.Contains("\"reason\":\"assist\"")&&audit.Contains("\"reason\":\"safe_return\"")&&audit.Contains("\"reason\":\"self_return\""),"reward_sources_recorded_in_local_battle_log");
        var career=PilotStore.Current!=null?PilotStore.Current.career:null;
        SCheck(career!=null&&career.sorties==1&&career.recent.Length==1&&career.recent[0].score==finalWallet,"career_records_this_sortie_after_end");
        SCheck(career!=null&&career.totalAssists==matchAssists&&career.totalReturns==matchReturns&&career.bestScore==finalWallet,"career_keeps_assists_returns_best_score");
        SCheck(career!=null&&career.lowFuelLandings==1&&career.blackSmokeReturns==1&&career.swimReturns==1,"career_persists_earned_medals");
        PilotStore.SignOut();
        var createB=PilotStore.Enter(true,"Step13Beta","Passw0rd!",1);
        while(!createB.IsCompleted)yield return null;
        SCheck(createB.Result==""&&(PilotStore.Current.career==null||PilotStore.Current.career.recent.Length==0),"second_account_starts_with_empty_career");
        for(int i=0;i<12;i++)PilotStore.RecordSortie(new PilotStore.SortieRecord{when="r"+i,score=i*10,kills=i%3,assists=i%2,returns=i%4,medals=i%2==0?1:0,duration=i});
        var cb=PilotStore.Current.career;
        SCheck(cb.recent.Length==10&&cb.recent[0].score==110&&cb.bestScore==110&&cb.sorties==12,"recent_ten_and_personal_best_are_kept");
        SCheck(cb.lowFuelLandings==6&&cb.totalKills==12,"account_career_totals_accumulate");
        PilotStore.SignOut();
        var reA=PilotStore.Enter(false,"Step13Alpha","Passw0rd!",0);
        while(!reA.IsCompleted)yield return null;
        SCheck(reA.Result==""&&PilotStore.Current.career!=null&&PilotStore.Current.career.recent.Length==1&&PilotStore.Current.career.bestScore==finalWallet,"account_careers_are_independent_and_persisted");
        PilotStore.SignOut();
        try{Directory.Delete(folder,true);}catch{}
        PilotStore.TestFolder=oldFolder;
        Debug.Log("SETTINGS_SUMMARY step13 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

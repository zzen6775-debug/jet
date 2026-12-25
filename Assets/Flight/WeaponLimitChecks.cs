#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step05Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        crew.FlyCheck();
        yield return new WaitForSecondsRealtime(.15f);

        // JET 05: unlimited gun heats continuously, forces a visible-like fire gap,
        // recovers, and never changes the underlying unlimited magazine model.
        w.Configure(4);w.ResetRange();
        SCheck(w.MaxGun==-1&&w.MaxMissiles==-1,"jet05_keeps_unlimited_capacities");
        int guns0=w.GunShotsForTest;float firing=0f;
        while(!w.Overheated&&firing<7f){w.Tick(.02f,true);firing+=.02f;}
        SNumber("jet05_seconds_to_overheat",firing);
        SCheck(w.Overheated&&w.GunShotsForTest>guns0&&firing>2f&&firing<5f,"jet05_gun_overheats_on_sustained_fire");
        int lockedAt=w.GunShotsForTest;float cooling=0f;
        bool silentWhileHot=true;
        while(w.Overheated&&cooling<7f){
            w.Tick(.02f,true);cooling+=.02f;
            if(w.Overheated&&w.GunShotsForTest!=lockedAt)silentWhileHot=false;
        }
        SNumber("jet05_seconds_overheat_stop_window",cooling);
        SCheck(silentWhileHot&&w.GunShotsForTest<=lockedAt+1,"jet05_gun_stops_during_overheat");
        SCheck(cooling>1.5f&&cooling<5.5f,"jet05_overheat_stop_window_readable");
        w.Tick(.12f,true);
        SCheck(w.GunShotsForTest>lockedAt&&w.Overheated==false,"jet05_gun_resumes_after_recovery");

        // A quick weapon switch must carry the thermal state instead of resetting it.
        w.ResetRange();
        while(w.Heat<.65f)w.Tick(.02f,true);
        float carried=w.Heat;
        w.Configure(3);
        SCheck(w.MaxGun==-1&&Mathf.Abs(w.Heat-carried)<.001f,"switch_to_jet04_keeps_heat");
        w.Configure(0);
        SCheck(w.MaxGun==100&&Mathf.Abs(w.Heat-carried)<.001f,"switch_to_finite_keeps_heat");
        w.Configure(4);
        SCheck(w.MaxGun==-1&&Mathf.Abs(w.Heat-carried)<.001f,"switch_back_keeps_heat");

        // JET 04 also overheats; finite guns do not use heat and still consume rounds.
        w.ResetRange();w.Configure(3);w.ResetRange();
        float fire04=0f;int g04=w.GunShotsForTest;
        while(!w.Overheated&&fire04<8f){w.Tick(.02f,true);fire04+=.02f;}
        SNumber("jet04_seconds_to_overheat",fire04);
        SCheck(w.Overheated&&w.GunShotsForTest>g04&&fire04>2.5f&&fire04<6.5f,"jet04_gun_overheats_on_sustained_fire");
        w.Configure(0);w.ResetRange();
        int ammo0=w.Gun;
        for(int i=0;i<60;i++)w.Tick(.02f,true);
        SCheck(w.MaxGun==100&&w.Heat<=.001f&&w.Gun<ammo0&&w.Gun>=0,"finite_gun_still_uses_ammo_without_heat");
        SCheck(!w.Overheated,"finite_gun_never_overheats");

        // JET 05: infinite missiles still need a 3 second launcher cooldown.
        w.Configure(4);w.ResetRange();
        int launches0=w.LaunchesForTest;
        w.LaunchForTest();
        SCheck(w.LaunchesForTest==launches0+1&&w.MissileCooldown>2.9f,"jet05_unlimited_launcher_first_shot");
        w.LaunchForTest();
        SCheck(w.LaunchesForTest==launches0+1,"jet05_launcher_blocks_immediate_second_shot");
        for(int i=0;i<140;i++)w.Tick(.02f,false);
        SCheck(w.MissileCooldown>0f&&w.LaunchesForTest==launches0+1,"jet05_launcher_still_cooling_at_2_8s");
        for(int i=0;i<15;i++)w.Tick(.02f,false);
        w.LaunchForTest();
        SCheck(w.MissileCooldown<=0f||w.LaunchesForTest==launches0+2,"jet05_launcher_allows_shot_after_cooldown");
        SCheck(w.LaunchesForTest==launches0+2,"jet05_second_shot_after_three_seconds");
        // AI uses the same heat rates and missile constant. Put two bots in a head-on
        // gun setup and step the real Bot() routine synchronously.
        var prey=world.jets[1];prey.dead=false;prey.ground=false;prey.foot=false;prey.hp=1000000f;prey.p=new Vector3(0,600,7000);
        var bot=world.jets[TeamSize];bot.dead=false;bot.ground=false;bot.foot=false;bot.model=4;bot.hp=JetSpec.Fleet[4].hp;bot.wing=bot.engine=bot.tank=0;
        bot.p=prey.p+new Vector3(0,0,270);bot.rot=Quaternion.LookRotation(prey.p-bot.p).eulerAngles;
        bots[TeamSize].tier=4;bots[TeamSize].duty=Duty.Patrol;bots[TeamSize].gun=-1;bots[TeamSize].missiles=-1;bots[TeamSize].cash=0;bots[TeamSize].speed=JetSpec.Fleet[4].cruise;
        botHeat[TeamSize]=0;botOverheated[TeamSize]=false;botAamWait[TeamSize]=world.time+999f;launchAt[TeamSize]=world.time+999f;cooldown[TeamSize]=0;
        float botFire=0f;
        while(!botOverheated[TeamSize]&&botFire<7f){
            prey.p=bot.p+Quaternion.Euler(bot.rot)*Vector3.forward*250f;
            bots[TeamSize].airTime=1f;Bot(TeamSize,.02f);botFire+=.02f;
        }
        SNumber("ai_seconds_to_overheat",botFire);
        SCheck(botOverheated[TeamSize]&&botFire>2f&&botFire<5f,"ai_jet05_gun_overheats_like_player");
        float botCool=0f;
        while(botOverheated[TeamSize]&&botCool<7f){
            prey.p=bot.p+Quaternion.Euler(bot.rot)*Vector3.forward*250f;
            bots[TeamSize].airTime=1f;Bot(TeamSize,.02f);botCool+=.02f;
        }
        SNumber("ai_seconds_overheat_stop_window",botCool);
        SCheck(!botOverheated[TeamSize]&&botCool>1.5f&&botCool<5.5f,"ai_jet05_gun_cools_and_recovers");
        SCheck(JetWeapons.UnlimitedMissileCooldown==3f,"ai_and_player_share_three_second_missile_cooldown_rule");

        Debug.Log("SETTINGS_SUMMARY step05 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

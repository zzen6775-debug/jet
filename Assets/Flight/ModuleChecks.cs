#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step08Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        w.Score=1000;bool armed=desk.Equip(1)&&desk.Equip(2);
        SCheck(armed&&desk.Current==2,"module_test_uses_jet03_missiles");
        yield return new WaitForSecondsRealtime(.05f);

        // A scratch airframe lets every measurement start from identical speed/altitude.
        var probeGo=new GameObject("Step08 flight probe");
        new GameObject("Body").transform.SetParent(probeGo.transform,false);
        var probe=probeGo.AddComponent<JetFlight>();probe.enabled=false;
        float Yaw(int wing){
            probe.Restart();probe.transform.position=new Vector3(0,500,7000);
            probe.SyncDamage(100,false,wing,0,0,-1);
            Vector3 before=probe.transform.forward;
            for(int i=0;i<50;i++)probe.Step(.02f,0,1,false,false);
            return Vector3.Angle(before,probe.transform.forward);
        }
        float yaw0=Yaw(0),yaw1=Yaw(1),yaw2=Yaw(2);
        SNumber("wing_healthy_yaw_1s",yaw0);SNumber("wing_light_yaw_1s",yaw1);SNumber("wing_heavy_yaw_1s",yaw2);
        SCheck(yaw0>yaw1&&yaw1>yaw2&&yaw2>3f,"wing_damage_weakens_turn_but_stays_steerable");

        float SpeedAfter(int engine){
            probe.Restart();probe.transform.position=new Vector3(0,500,7000);
            probe.SyncDamage(100,false,0,engine,0,-1);
            for(int i=0;i<100;i++)probe.Step(.02f,0,0,true,false);
            return probe.Speed;
        }
        float speed0=SpeedAfter(0),speed1=SpeedAfter(1),speed2=SpeedAfter(2);
        SNumber("engine_healthy_speed_2s_boost",speed0*3.6f);SNumber("engine_light_speed_2s_boost",speed1*3.6f);SNumber("engine_heavy_speed_2s_boost",speed2*3.6f);
        SCheck(speed0>speed1&&speed1>speed2&&speed2<probe.cruise&&!probe.Boosting,"engine_damage_cuts_thrust_and_heavy_disables_boost");
        SCheck(speed2>20f&&!probe.Crashed,"engine_heavy_alone_still_flyable");

        probe.Restart();probe.transform.position=new Vector3(0,500,7000);
        probe.SyncDamage(100,false,0,0,0,-1);
        for(int i=0;i<500;i++)probe.Step(.02f,0,0,false,false);
        float healthyFuel=probe.Fuel;
        probe.Restart();probe.transform.position=new Vector3(0,500,7000);
        probe.SyncDamage(100,false,0,0,2,-1);
        for(int i=0;i<500;i++)probe.Step(.02f,0,0,false,false);
        float leakFuel=probe.Fuel;
        SNumber("tank_healthy_fuel_after_10s",healthyFuel);SNumber("tank_heavy_fuel_after_10s",leakFuel);
        SCheck(healthyFuel-leakFuel>.03f&&leakFuel>.9f,"tank_heavy_leaks_but_keeps_fuel_time");
        Destroy(probeGo);

        // Host damage allocation changes one module per missile; a single heavy hit never kills.
        var victim=world.jets[TeamSize];victim.foot=false;victim.ground=false;victim.dead=false;victim.hp=MaxHpOf(victim.model);victim.roll=0;victim.wing=victim.engine=victim.tank=0;
        int life3=victim.life;
        int md=MissileDamageOf(desk.Current);float after=MaxHpOf(victim.model)-md;
        SCheck(Strike(Me,TeamSize,md,"missile",life3),"module_hit_applies");
        SCheck(!world.jets[TeamSize].dead&&Mathf.Abs(world.jets[TeamSize].hp-after)<.01f&&world.jets[TeamSize].wing==1&&world.jets[TeamSize].lastModule==0,"first_missile_marks_wing_light");
        SCheck(Strike(Me,TeamSize,md,"missile",life3)&&world.jets[TeamSize].dead&&world.jets[TeamSize].engine==1,"second_missile_kills_and_marks_engine_light");

        // Local HUD notice, persistent damage instruments, and engine smoke trail follow authority state.
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.20f);
        int life=world.jets[Me].life;
        ApplyDamage(75,false,75,life,1,0,0,0);
        SCheck(jet.WingDamage==1&&damageNotice.Contains("翼面")&&Time.time<damageNoticeUntil,"wing_hud_short_notice");
        SCheck(DamageWord(1)=="轻损"&&DamageWord(2)=="重伤"&&DamageWord(0)=="完好","hud_damage_words");
        ApplyDamage(75,false,75,life,1,1,0,1);
        yield return null;
        SCheck(jet.EngineDamage==1&&damageSmoke[Me]!=null&&damageSmoke[Me].emitting,"engine_light_smoke_emits");
        float lightWidth=damageSmoke[Me].startWidth;
        ApplyDamage(75,false,75,life,1,2,0,1);
        yield return null;
        SCheck(damageSmoke[Me].emitting&&damageSmoke[Me].startWidth>lightWidth&&jet.EngineFactor<.6f,"engine_heavy_smoke_darker_wider_and_no_boost");
        SCheck(jet.WingDamage==1&&jet.EngineDamage==2&&world.jets[Me].engine==2,"authoritative_modules_reach_local_hud_and_world");
        Debug.Log("SETTINGS_SUMMARY step08 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

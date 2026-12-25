#if JET_QA
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step12Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        w.Score=1000;bool armed=desk.Equip(1)&&desk.Equip(2);
        SCheck(armed&&desk.Current==2,"ai_test_uses_aircraft_with_real_missiles");
        // Run the real host-only ground pipeline until the five AI pilots launch.
        for(int n=0;n<3000;n++){
            world.time+=.05f;Dispatch();
            for(int i=0;i<TotalPilots;i++)if(world.seats[i]==0)GroundDuty(i,world.jets[i],.05f);
        }
        int ai=0,patrol=0;
        for(int i=0;i<TotalPilots;i++)if(i!=Me&&world.seats[i]==0){ai++;if(bots[i].duty==Duty.Patrol)patrol++;}
        string duties="";for(int i=0;i<TotalPilots;i++)duties+=i+":"+world.seats[i]+"/"+bots[i].duty+" f"+world.formation[i]+" p"+world.jets[i].p+" d"+bots[i].delay+" | ";
        Debug.Log("AICOUNT ai="+ai+" patrol="+patrol+" "+duties);
        SCheck(ai==TotalPilots-1&&patrol==TotalPilots-1,"all_nine_ai_use_ground_flow_and_take_off");

        // Terrain: put a patrolling bot close to the island surface and step its flight logic.
        var a=world.jets[3];var b=bots[3];
        a.p=WorldLayout.ScalePoint(new Vector3(0,30,1000));a.rot=Vector3.zero;b.airTime=0;b.duty=Duty.Patrol;
        float startY=a.p.y;
        for(int n=0;n<100;n++)Bot(3,.05f);
        SCheck(!a.dead&&a.p.y>startY+25f,"ai_climbs_away_from_terrain_clearance");

        // Heavy damage: return to base, stay damaged in the air, repair only after landing.
        var a4=world.jets[4];var b4=bots[4];
        a4.p=WorldLayout.ScalePoint(new Vector3(0,220,1000));a4.rot=Vector3.zero;b4.airTime=0;b4.duty=Duty.Patrol;
        a4.hp=45f;a4.wing=2;a4.engine=2;a4.tank=2;a4.lastModule=-1;b4.fuel=.5f;
        GroundDuty(4,a4,.05f);
        SCheck(b4.duty==Duty.Approach,"heavy_damage_ai_disengages_and_returns_to_base");
        for(int n=0;n<20;n++){world.time+=.05f;Dispatch();GroundDuty(4,a4,.05f);}
        SCheck(a4.hp==45f&&a4.wing==2,"damaged_ai_not_repaired_in_the_air");
        bool repaired=false;float a4max=JetSpec.Fleet[a4.model].hp;
        for(int n=0;n<6000;n++){
            world.time+=.05f;Dispatch();GroundDuty(4,a4,.05f);
            if(a4.hp==a4max&&a4.wing==0&&a4.engine==0&&a4.tank==0){repaired=true;break;}
        }
        Debug.Log("STEP12_REPAIRSTATE repaired="+repaired+" hp="+a4.hp+" wing="+a4.wing+" fuel="+bots[4].fuel+" flares="+bots[4].flares+" gun="+bots[4].gun+" missiles="+bots[4].missiles+" specgun="+JetSpec.Fleet[a4.model].gun+" specaam="+JetSpec.Fleet[a4.model].aam+" duty="+bots[4].duty+" delay="+bots[4].delay+" progress="+b4.progress+" duration="+b4.duration+" p="+a4.p+" speed="+b4.speed+" ground="+a4.ground);
        SCheck(repaired&&bots[4].fuel>=.999f&&bots[4].flares==JetWeapons.MaxFlares&&bots[4].gun==JetSpec.Fleet[a4.model].gun&&bots[4].missiles==JetSpec.Fleet[a4.model].aam,"ai_ground_repair_restores_hull_modules_fuel_heat_and_ammo");
        bool relaunched=false;
        for(int n=0;n<5000;n++){
            world.time+=.05f;Dispatch();GroundDuty(4,a4,.05f);
            if(bots[4].duty==Duty.Patrol&&!a4.ground){relaunched=true;break;}
        }
        SCheck(relaunched,"repaired_ai_resupplies_and_relaunches");

        // Guided missile arriving at an AI can be diverted by its own flare stock.
        var a5=world.jets[5];var b5=bots[5];int flares0=b5.flares;
        w.flareChance=1f;w.LaunchAtForTest(visual[5]);
        Bot(5,.05f);
        Debug.Log("STEP12_FLARESTATE before="+flares0+" after="+b5.flares+" guided="+(w.IsGuidedAt(visual[5]))+" duty="+b5.duty+" visual="+(visual[5]!=null)+" time="+world.time+" wait="+botFlareWait[5]);
        SCheck(b5.flares==flares0-1&&!w.IsGuidedAt(visual[5]),"ai_spends_flare_and_diverts_incoming_guided_missile");
        Debug.Log("SETTINGS_SUMMARY step12 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step12RoomHostTest(){
        yield return new WaitForSecondsRealtime(.70f);
        string path=Path.Combine(Path.GetTempPath(),"jet-step12-room.txt");
        try{File.Delete(path);}catch{}
        page=1;bool was=test;test=true;Invite();test=was;File.WriteAllText(path,invite);
        float deadline=Time.realtimeSinceStartup+24f;
        while(!peers.Any(p=>p.id>0)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!peers.Any(p=>p.id>0)){SCheck(false,"room_peer_joined");Application.Quit(1);yield break;}
        SCheck(true,"room_peer_joined");
        Begin();yield return new WaitForSecondsRealtime(.8f);
        w.Score=1000;bool armed=desk.Equip(1)&&desk.Equip(2);
        SCheck(armed&&desk.Current==2,"host_prepares_jet03_for_ai_damage_test");
        yield return new WaitForSecondsRealtime(.08f);
        int bot=Enumerable.Range(TeamSize,TeamSize).First(i=>world.seats[i]==0);
        var a=world.jets[bot];a.foot=false;a.ground=false;a.dead=false;a.hp=JetSpec.Fleet[a.model].hp;a.wing=a.engine=a.tank=0;a.lastModule=-1;a.p=WorldLayout.ScalePoint(new Vector3(-180,280,-1320));bots[bot].duty=Duty.Patrol;bots[bot].airTime=0;
        int md=MissileDamageOf(desk.Current);float full=JetSpec.Fleet[a.model].hp,left=full-md;
        int life=a.life;bool hit=Strike(Me,bot,md,"missile",life);
        SCheck(hit&&world.jets[bot].hp==left&&world.jets[bot].wing==1,"host_applies_shared_ai_damage_state");
        yield return new WaitForSecondsRealtime(.8f);
        bool second=Strike(Me,bot,md,"missile",life);
        SCheck(second&&world.jets[bot].dead&&world.jets[bot].engine==1,"host_kills_same_ai_with_shared_damage");
        yield return new WaitForSecondsRealtime(1.4f);
        try{File.Delete(path);}catch{}
        Debug.Log("SETTINGS_SUMMARY step12_host failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step12RoomPeerTest(){
        string path=Path.Combine(Path.GetTempPath(),"jet-step12-room.txt");
        float deadline=Time.realtimeSinceStartup+28f;
        while(!File.Exists(path)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!File.Exists(path)){SCheck(false,"peer_invite_file");Application.Quit(1);yield break;}
        page=1;entered=File.ReadAllText(path).Trim();Join();
        deadline=Time.realtimeSinceStartup+15f;while(page!=2&&Time.realtimeSinceStartup<deadline)yield return null;
        if(page!=2){SCheck(false,"peer_join_match");Application.Quit(1);yield break;}
        SCheck(true,"peer_join_match");
        yield return new WaitForSecondsRealtime(.8f);
        int bot=Enumerable.Range(TeamSize,TeamSize).First(i=>world.seats[i]==0);
        int md=MissileDamageOf(2);float full=JetSpec.Fleet[world.jets[bot].model].hp,left=full-md;
        deadline=Time.realtimeSinceStartup+5f;
        while(!(world.jets[bot].hp==left&&world.jets[bot].wing==1)&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(world.jets[bot].hp==left&&world.jets[bot].wing==1&&world.jets[bot].engine==0,"peer_sees_same_ai_hp_and_module_state");
        deadline=Time.realtimeSinceStartup+4f;
        while(!world.jets[bot].dead&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(world.jets[bot].dead&&world.jets[bot].engine==1,"peer_sees_same_ai_death_and_damage_module");
        yield return new WaitForSecondsRealtime(.35f);
        Debug.Log("SETTINGS_SUMMARY step12_peer failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

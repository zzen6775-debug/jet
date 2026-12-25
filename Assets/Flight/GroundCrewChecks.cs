#if JET_QA
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step09Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        // Switching airframes at the armory must not repair the aircraft.
        jet.SyncDamage(28,false,1,1,1,0);
        w.Score=1000;bool swapped=desk.Equip(1);
        SCheck(swapped&&Mathf.Abs(jet.MaxHealth-100f)<.01f&&Mathf.Abs(jet.Health-35f)<.01f&&jet.WingDamage==1&&jet.EngineDamage==1&&jet.TankDamage==1,"switching_aircraft_preserves_damage_fraction");

        // Main airport: exit near the parked aircraft, hold E 6s, release to interrupt.
        crew.GroundTest();bool exited=crew.Exit();
        SCheck(exited&&crew.Active&&crew.InRepairSpot,"main_airport_exit_near_aircraft");
        jet.SyncDamage(28,false,1,1,1,0);
        float fuel0=jet.Fuel,pos0x=transform.position.x,pos0z=transform.position.z,crew0x=crew.Position.x,crew0z=crew.Position.z;
        int gun0=w.Gun,missiles0=w.Missiles,flares0=w.Flares;
        SCheck(crew.CanRepair,"main_airport_can_repair_damaged_aircraft");
        for(int i=0;i<150;i++)crew.Interact(false,true,false,.02f);
        SCheck(crew.RepairProgress>.3f&&crew.RepairProgress<.7f&&jet.Health==28&&jet.WingDamage==1,"repair_holds_partial_progress_without_healing");
        SCheck(crew.Hint.Contains("REPAIRING"),"repair_hint_shows_progress");
        crew.Interact(false,false,false,.02f);
        SCheck(crew.RepairProgress==0f&&jet.Health==28&&jet.WingDamage==1,"releasing_e_interrupts_repair");
        for(int i=0;i<310&&crew.CanRepair;i++)crew.Interact(false,true,false,.02f);
        SCheck(jet.Health==100&&jet.WingDamage==0&&jet.EngineDamage==0&&jet.TankDamage==0,"main_repair_restores_hull_and_all_modules");
        SCheck(world.jets[Me].hp==100&&world.jets[Me].wing==0&&world.jets[Me].engine==0&&world.jets[Me].tank==0,"host_repair_updates_authoritative_world");
        SCheck(jet.Fuel==fuel0&&w.Gun==gun0&&w.Missiles==missiles0&&w.Flares==flares0,"repair_does_not_give_free_fuel_or_ammunition");
        SCheck(transform.position.x==pos0x&&transform.position.z==pos0z&&crew.Position.x==crew0x&&crew.Position.z==crew0z,"repair_does_not_teleport");

        // Friendly forward airfield (runway collider) is repairable too.
        jet.SyncDamage(28,false,1,1,1,0);
        jet.SetGroundedForTest(new Vector3(WorldLayout.Smalls[0].x,10.15f,WorldLayout.Smalls[0].y),true);
        crew.PlaceNearJetForTest();
        SCheck(crew.InRepairSpot&&crew.CanRepair,"friendly_forward_airfield_can_repair");
        for(int i=0;i<310&&crew.CanRepair;i++)crew.Interact(false,true,false,.02f);
        SCheck(jet.Health==100&&jet.WingDamage==0,"forward_airfield_repair_completes");
        // Also a field adjacent to a friendly depot, without the runway tag.
        jet.SyncDamage(28,false,1,1,1,0);
        jet.SetGroundedForTest(new Vector3(WorldLayout.Smalls[0].x-44,10.15f,WorldLayout.Smalls[0].y+6),false);
        crew.PlaceNearJetForTest();
        SCheck(crew.InRepairSpot&&crew.CanRepair,"friendly_depot_apron_can_repair");
        for(int i=0;i<310&&crew.CanRepair;i++)crew.Interact(false,true,false,.02f);
        SCheck(jet.Health==100&&jet.WingDamage==0,"friendly_apron_repair_completes");

        // Neutral stations, enemy airfields and wilderness must not repair.
        Vector3[] bad={new Vector3(WorldLayout.Fuels[0].x,10.15f,7000),WorldLayout.ScalePoint(new Vector3(0,10.15f,14000)),WorldLayout.ScalePoint(new Vector3(600,10.15f,3000))};
        string[] names={"neutral_station","enemy_airfield","wilderness"};
        for(int n=0;n<bad.Length;n++){
            jet.SyncDamage(28,false,1,1,1,0);
            jet.SetGroundedForTest(bad[n],false);
            crew.PlaceNearJetForTest();
            SCheck(!crew.InRepairSpot&&!crew.CanRepair,names[n]+"_cannot_repair");
            for(int i=0;i<40;i++)crew.Interact(false,true,false,.02f);
            SCheck(crew.RepairProgress==0f&&jet.Health==28,names[n]+"_hold_e_has_no_effect");
        }
        Debug.Log("SETTINGS_SUMMARY step09 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step09RoomHostTest(){
        yield return new WaitForSecondsRealtime(.70f);
        string path=Path.Combine(Path.GetTempPath(),"jet-step09-room.txt");
        try{File.Delete(path);}catch{}
        page=1;bool was=test;test=true;Invite();test=was;File.WriteAllText(path,invite);
        float deadline=Time.realtimeSinceStartup+24f;
        while(!peers.Any(p=>p.id>0)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!peers.Any(p=>p.id>0)){SCheck(false,"room_peer_joined");Application.Quit(1);yield break;}
        SCheck(true,"room_peer_joined");
        Begin();yield return new WaitForSecondsRealtime(.85f);
        w.Score=1000;bool armed=desk.Equip(1)&&desk.Equip(2);
        SCheck(armed&&desk.Current==2,"host_prepares_jet03_for_repair_damage_test");
        yield return new WaitForSecondsRealtime(.08f);
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.55f);
        int peer=PeerSeat();SCheck(peer>=0,"host_knows_peer");
        deadline=Time.realtimeSinceStartup+3f;
        while(peer>=0&&(world.jets[peer].ground||world.jets[peer].foot)&&Time.realtimeSinceStartup<deadline)yield return null;
        int peerLife=world.jets[peer].life;
        int md=MissileDamageOf(desk.Current);float peerMax=MaxHpOf(world.jets[peer].model),peerAfter=peerMax-md;
        bool hit=Strike(Me,peer,md,"missile",peerLife);
        SCheck(hit&&world.jets[peer].hp==peerAfter&&world.jets[peer].wing==1,"host_damages_peer_before_repair");
        deadline=Time.realtimeSinceStartup+8f;
        while((world.jets[peer].hp!=peerMax||world.jets[peer].wing!=0)&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(world.jets[peer].hp==peerMax&&world.jets[peer].wing==0&&world.jets[peer].engine==0&&world.jets[peer].tank==0,"host_accepts_peer_repair_of_hull_and_modules");
        SCheck(world.seats[peer]>0,"peer_still_connected_when_host_observes_repair");
        yield return new WaitForSecondsRealtime(.8f);
        SCheck(world.jets[peer].hp==peerMax&&world.jets[peer].wing==0,"peer_pose_does_not_roll_back_repair");
        yield return new WaitForSecondsRealtime(.7f);
        try{File.Delete(path);}catch{}
        Debug.Log("SETTINGS_SUMMARY step09_host failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step09RoomPeerTest(){
        string path=Path.Combine(Path.GetTempPath(),"jet-step09-room.txt");
        float deadline=Time.realtimeSinceStartup+28f;
        while(!File.Exists(path)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!File.Exists(path)){SCheck(false,"peer_invite_file");Application.Quit(1);yield break;}
        page=1;entered=File.ReadAllText(path).Trim();Join();
        deadline=Time.realtimeSinceStartup+15f;while(page!=2&&Time.realtimeSinceStartup<deadline)yield return null;
        if(page!=2){SCheck(false,"peer_join_match");Application.Quit(1);yield break;}
        SCheck(true,"peer_join_match");
        yield return new WaitForSecondsRealtime(.85f);crew.FlyCheck();yield return new WaitForSecondsRealtime(.55f);
        float peerMax=MaxHpOf(desk.Current),hurt=peerMax-MissileDamageOf(2);
        deadline=Time.realtimeSinceStartup+5f;
        while(Mathf.Abs(jet.Health-hurt)>.01f&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(Mathf.Abs(jet.Health-hurt)<.01f&&jet.WingDamage==1,"peer_receives_authoritative_damage_before_repair");
        jet.SetGroundedForTest(new Vector3(WorldLayout.Smalls[0].x,10.15f,WorldLayout.Smalls[0].y),true);
        crew.SpawnDepot(transform.position);
        crew.PlaceNearJetForTest();
        SCheck(crew.InRepairSpot&&crew.CanRepair,"peer_in_forward_airfield_repair_spot");
        float fuel0=jet.Fuel,px=transform.position.x,pz=transform.position.z,cx=crew.Position.x,cz=crew.Position.z;
        int gun0=w.Gun,flares0=w.Flares;
        for(int i=0;i<310&&crew.CanRepair;i++)crew.Interact(false,true,false,.02f);
        SCheck(jet.Health==peerMax&&jet.WingDamage==0,"peer_repair_restores_hull_and_modules");
        SCheck(jet.Fuel==fuel0&&w.Gun==gun0&&w.Flares==flares0&&transform.position.x==px&&transform.position.z==pz&&crew.Position.x==cx&&crew.Position.z==cz,"peer_repair_keeps_ammo_fuel_and_position");
        yield return new WaitForSecondsRealtime(.55f);
        SCheck(world.jets[Me].hp==peerMax&&world.jets[Me].wing==0&&jet.Health==peerMax,"peer_repair_survives_host_snapshot");
        yield return new WaitForSecondsRealtime(.35f);
        Debug.Log("SETTINGS_SUMMARY step09_peer failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

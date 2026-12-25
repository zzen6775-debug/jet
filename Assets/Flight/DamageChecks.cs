#if JET_QA
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class Sortie {
    int PeerSeat(){for(int i=0;i<TotalPilots;i++)if(i!=Me&&world.seats[i]>0)return i;return -1;}

    IEnumerator Step07Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        w.Score=1000;bool armed=desk.Equip(1)&&desk.Equip(2);
        SCheck(armed&&desk.Current==2,"damage_test_uses_jet03_missiles");
        yield return new WaitForSecondsRealtime(.05f);
        int md=MissileDamageOf(desk.Current),full=MaxHpOf(world.jets[TeamSize].model);
        SCheck(desk.Current==2&&md==65&&GunDamageOf(2)==22,"damage_table_has_model_specific_weapon");
        var first=world.jets[TeamSize];first.foot=false;first.ground=false;first.dead=false;first.hp=full;
        bool a=Strike(Me,TeamSize,md,"missile",first.life);
        float after=full-md;
        SCheck(a&&Mathf.Abs(world.jets[TeamSize].hp-after)<.01f&&!world.jets[TeamSize].dead,"full_health_missile_leaves_expected_hp_and_alive");
        var dup=world.jets[TeamSize+1];dup.foot=false;dup.ground=false;dup.dead=false;dup.hp=full;int life4=dup.life;
        bool once=Strike(Me,TeamSize+1,md,"missile",life4,"test:hit:4:"+life4);
        bool twice=Strike(Me,TeamSize+1,md,"missile",life4,"test:hit:4:"+life4);
        SCheck(once&&!twice&&world.jets[TeamSize+1].hp==after,"duplicate_hit_event_not_applied_twice");
        SCheck(!Strike(Me,TeamSize+1,56,"missile",life4)&&world.jets[TeamSize+1].hp==after,"out_of_band_missile_damage_rejected");
        int blue0=world.blue;bool kill=Strike(Me,TeamSize+1,md,"missile",life4,"test:kill:4:"+life4);
        SCheck(kill&&world.jets[TeamSize+1].dead&&world.blue==blue0+100,"second_missile_kills_low_health_once");
        int blue1=world.blue;Strike(Me,TeamSize+1,md,"missile",life4,"test:kill:4:"+life4);
        SCheck(world.blue==blue1,"duplicate_kill_does_not_double_score");
        Spawn(TeamSize+1);var re=world.jets[TeamSize+1];re.ground=false;re.foot=false;re.dead=false;re.hp=MaxHpOf(re.model);int newLife=re.life;
        SCheck(newLife==life4+1,"respawn_increments_life");
        bool late=Strike(Me,TeamSize+1,md,"missile",life4,"test:late:"+life4);
        bool fresh=Strike(Me,TeamSize+1,md,"missile",newLife,"test:fresh:"+newLife);
        SCheck(!late&&fresh&&world.jets[TeamSize+1].hp==after,"late_hit_cannot_hurt_new_aircraft");
        Debug.Log("SETTINGS_SUMMARY step07 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step07RoomHostTest(){
        yield return new WaitForSecondsRealtime(.70f);
        string path=Path.Combine(Path.GetTempPath(),"jet-step07-room.txt");
        try{File.Delete(path);}catch{}
        page=1;bool was=test;test=true;Invite();test=was;
        File.WriteAllText(path,invite);
        float deadline=Time.realtimeSinceStartup+24f;
        while(!peers.Any(p=>p.id>0)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!peers.Any(p=>p.id>0)){SCheck(false,"room_peer_joined");Application.Quit(1);yield break;}
        SCheck(true,"room_peer_joined");
        Begin();yield return new WaitForSecondsRealtime(.85f);
        w.Score=1000;bool armed=desk.Equip(1)&&desk.Equip(2);
        SCheck(armed&&desk.Current==2,"host_prepares_jet03_for_missile_test");
        yield return new WaitForSecondsRealtime(.08f);
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.55f);
        int peer=PeerSeat();SCheck(peer>=0,"host_knows_peer_seat");
        deadline=Time.realtimeSinceStartup+3f;
        while(peer>=0&&(world.jets[peer].ground||world.jets[peer].foot)&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(peer>=0&&!world.jets[peer].ground&&!world.jets[peer].foot,"host_sees_peer_airborne");
        SCheck(world.jets[peer].model==2,"host_sees_peer_jet03_for_damage_test");
        int md=MissileDamageOf(desk.Current),hostMax=MaxHpOf(desk.Current),hostAfter=hostMax-md;
        int peerMax=MaxHpOf(world.jets[peer].model),peerAfter=peerMax-md;
        int hostLife0=world.jets[Me].life;
        // Peer attacks host. Observe host crashed, then respawn locally and verify life increment.
        deadline=Time.realtimeSinceStartup+8f;
        while(!jet.Crashed&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(jet.Crashed,"host_is_killed_by_peer_authoritative_hits");
        yield return new WaitForSecondsRealtime(.30f);
        desk.ReturnHome();yield return new WaitForSecondsRealtime(.30f);
        SCheck(world.jets[Me].life==hostLife0+1&&!world.jets[Me].dead,"host_respawn_increments_life");
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.30f);
        // Peer sends the fresh hit after seeing the new life. Health 25 proves late old-life hits were ignored.
        deadline=Time.realtimeSinceStartup+6f;
        while(Mathf.Abs(jet.Health-hostAfter)>.01f&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(Mathf.Abs(jet.Health-hostAfter)<.01f,"host_receives_only_fresh_peer_hit_after_respawn");
        SCheck(Mathf.Abs(world.jets[Me].hp-hostAfter)<.01f,"host_world_health_matches_after_peer_hits");

        // Host attacks peer with the unified damage pipeline.
        int peerLife=world.jets[peer].life;
        bool h1=Strike(Me,peer,md,"missile",peerLife);
        SCheck(h1&&world.jets[peer].hp==peerAfter&&!world.jets[peer].dead,"host_first_missile_peer_leaves_expected_hp");
        // Give the client time to observe its non-fatal 25 HP state before the killing shot.
        yield return new WaitForSecondsRealtime(.75f);
        bool h2=Strike(Me,peer,md,"missile",peerLife);
        SCheck(h2&&world.jets[peer].dead,"host_second_missile_kills_peer");
        deadline=Time.realtimeSinceStartup+7f;
        while(Time.realtimeSinceStartup<deadline&&(world.jets[peer].dead||world.jets[peer].life<=peerLife||world.jets[peer].ground||world.jets[peer].foot))yield return null;
        SCheck(!world.jets[peer].dead&&world.jets[peer].life>peerLife&&world.jets[peer].hp==peerMax,"peer_respawn_new_life_reaches_host");
        int newPeerLife=world.jets[peer].life;
        bool late=Strike(Me,peer,md,"missile",peerLife,"late:peer:"+peerLife);
        SCheck(!late&&world.jets[peer].hp==peerMax,"host_rejects_late_hit_on_new_peer_life");
        bool fresh=Strike(Me,peer,md,"missile",newPeerLife,"fresh:peer:"+newPeerLife);
        SCheck(fresh&&world.jets[peer].hp==peerAfter,"host_fresh_hit_on_respawned_peer_applies");
        deadline=Time.realtimeSinceStartup+4f;
        while(Mathf.Abs(world.jets[peer].hp-(peerAfter-10f))>.01f&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(Mathf.Abs(world.jets[peer].hp-(peerAfter-10f))<.01f,"host_receives_peer_local_environment_damage_once");
        yield return new WaitForSecondsRealtime(1.0f);
        try{File.Delete(path);}catch{}
        Debug.Log("SETTINGS_SUMMARY step07_host failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step07RoomPeerTest(){
        string path=Path.Combine(Path.GetTempPath(),"jet-step07-room.txt");
        float deadline=Time.realtimeSinceStartup+28f;
        while(!File.Exists(path)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!File.Exists(path)){SCheck(false,"peer_invite_file");Application.Quit(1);yield break;}
        page=1;entered=File.ReadAllText(path).Trim();Join();
        deadline=Time.realtimeSinceStartup+15f;while(page!=2&&Time.realtimeSinceStartup<deadline)yield return null;
        if(page!=2){SCheck(false,"peer_join_match");Application.Quit(1);yield break;}
        SCheck(true,"peer_join_match");
        yield return new WaitForSecondsRealtime(.85f);
        w.Score=1000;bool armed=desk.Equip(1)&&desk.Equip(2);
        SCheck(armed&&desk.Current==2,"peer_prepares_jet03_for_missile_test");
        yield return new WaitForSecondsRealtime(.08f);
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.55f);
        int host=PeerSeat();SCheck(host>=0,"peer_knows_host_seat");
        deadline=Time.realtimeSinceStartup+3f;
        while(host>=0&&(world.jets[host].ground||world.jets[host].foot)&&Time.realtimeSinceStartup<deadline)yield return null;
        deadline=Time.realtimeSinceStartup+3f;
        while(world.jets[host].model!=2&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(world.jets[host].model==2,"peer_sees_host_jet03_for_damage_test");
        int hostLife=world.jets[host].life;
        int md=MissileDamageOf(desk.Current),hostMax=MaxHpOf(world.jets[host].model),after=hostMax-md;
        server.Send(new Msg{cmd="hit",a=host,b=md,c=hostLife,key="missile",d=++attackSeq});
        yield return new WaitForSecondsRealtime(.45f);
        SCheck(Mathf.Abs(world.jets[host].hp-after)<.01f,"peer_sees_host_damaged_after_first_hit");
        server.Send(new Msg{cmd="hit",a=host,b=md,c=hostLife,key="missile",d=attackSeq});
        yield return new WaitForSecondsRealtime(.30f);
        SCheck(Mathf.Abs(world.jets[host].hp-after)<.01f,"peer_duplicate_hit_does_not_stack");
        server.Send(new Msg{cmd="hit",a=host,b=md,c=hostLife,key="missile",d=++attackSeq});
        deadline=Time.realtimeSinceStartup+3f;while(!world.jets[host].dead&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(world.jets[host].dead,"peer_second_missile_kills_host");
        deadline=Time.realtimeSinceStartup+7f;
        while(Time.realtimeSinceStartup<deadline&&(world.jets[host].dead||world.jets[host].life<=hostLife||world.jets[host].ground||world.jets[host].foot))yield return null;
        SCheck(!world.jets[host].dead&&world.jets[host].life>hostLife,"peer_sees_host_new_life_after_respawn");
        server.Send(new Msg{cmd="hit",a=host,b=md,c=hostLife,key="missile",d=++attackSeq});
        yield return new WaitForSecondsRealtime(.25f);
        SCheck(world.jets[host].hp==hostMax,"peer_late_old_life_hit_ignored");
        int hostNewLife=world.jets[host].life;
        server.Send(new Msg{cmd="hit",a=host,b=md,c=hostNewLife,key="missile",d=++attackSeq});
        yield return new WaitForSecondsRealtime(.45f);
        SCheck(world.jets[host].hp==after,"peer_fresh_new_life_hit_applies");

        deadline=Time.realtimeSinceStartup+7f;
        while(!(Mathf.Abs(jet.Health-after)<.01f&&!jet.Crashed)&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(Mathf.Abs(jet.Health-after)<.01f&&!jet.Crashed,"peer_local_health_after_host_first_hit");
        deadline=Time.realtimeSinceStartup+4f;while(!jet.Crashed&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(jet.Crashed,"peer_destroyed_by_host_second_hit");
        int oldPeerLife=world.jets[Me].life;
        yield return new WaitForSecondsRealtime(.35f);
        desk.ReturnHome();yield return new WaitForSecondsRealtime(.35f);
        deadline=Time.realtimeSinceStartup+3f;while(world.jets[Me].life<=oldPeerLife&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(!world.jets[Me].dead&&world.jets[Me].life>oldPeerLife,"peer_respawn_new_life_in_snapshot");
        crew.FlyCheck();
        deadline=Time.realtimeSinceStartup+6f;
        while(!(Mathf.Abs(jet.Health-after)<.01f&&!jet.Crashed)&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(Mathf.Abs(jet.Health-after)<.01f&&!jet.Crashed,"peer_fresh_hit_after_respawn_applies_exactly");
        jet.WorldDamage(10f,false);
        yield return new WaitForSecondsRealtime(.55f);
        SCheck(Mathf.Abs(jet.Health-(after-10f))<.01f,"peer_environment_loss_local");
        SCheck(Mathf.Abs(world.jets[Me].hp-(after-10f))<.01f,"peer_environment_loss_synced_back");
        yield return new WaitForSecondsRealtime(.50f);
        Debug.Log("SETTINGS_SUMMARY step07_peer failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator DamageFlashTest(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();yield return new WaitForSecondsRealtime(.25f);
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.15f);
        Time.timeScale=0f;
        SCheck(DamageFlashTriggers==0&&DamageFlash<=.001f,"damage_flash_starts_clear");
        int bot=TeamSize,life=world.jets[Me].life;
        bool gunHit=Strike(bot,Me,GunDamageOf(world.jets[bot].model),"gun",life);
        SCheck(gunHit&&DamageFlashTriggers==1&&DamageFlash>.5f,"incoming_gun_hit_triggers_red_edge_flash");
        float peak=DamageFlash;int draws=DamageFlashDraws;
        DrawDisplay();
        SCheck(DamageFlashDraws>draws,"damage_flash_is_drawn_in_hud");
        yield return new WaitForSecondsRealtime(.15f);
        float mid=DamageFlash;
        SCheck(mid>0f&&mid<peak,"damage_flash_fades_continuously");
        world.jets[bot].model=2;int md=MissileDamageOf(2);
        bool missileHit=Strike(bot,Me,md,"missile",life);
        SCheck(missileHit&&DamageFlashTriggers==2&&DamageFlash>peak,"incoming_missile_reflashes_stronger");
        SCheck(!jet.Crashed&&DamageFlash>.8f,"damage_flash_does_not_block_nonfatal_hit");
        yield return new WaitForSecondsRealtime(1.4f);
        SCheck(DamageFlash<=.001f,"damage_flash_returns_to_clear");
        Debug.Log("SETTINGS_SUMMARY damage_flash failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

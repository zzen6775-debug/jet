#if JET_QA
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step10Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.25f);
        int blue0=world.blue,red0=world.red,wallet0=Wallet;
        transform.position=new Vector3(0,MinEjectHeight-20f,8000);
        bool low=TryEject();
        SCheck(!low&&!Ejected&&!Parachuting&&!jet.Crashed,"low_altitude_ejection_refused");
        transform.position=new Vector3(0,320,8000);
        bool ejectedNow=TryEject();
        SCheck(ejectedNow&&Ejected&&Parachuting&&jet.Crashed&&crew.Active,"ejection_creates_live_pilot_and_wreck");
        SCheck(CanEject==false,"cannot_eject_twice");
        SCheck(world.blue==blue0&&world.red==red0&&Wallet==wallet0,"voluntary_ejection_without_damage_gives_no_score");
        SCheck(!crew.TryBoard()&&!crew.Active==false,"cannot_reboard_own_derelict");
        float y0=crew.Position.y;
        yield return new WaitForSecondsRealtime(6.35f);
        SCheck(Ejected&&Parachuting&&crew.Active&&crew.Position.y<y0-20f,"still_parachuting_after_six_seconds");
        Vector3 p0=crew.Position;
        crew.Chute(new Vector2(.5f,1f),.5f);
        SCheck(Vector3.Distance(new Vector3(p0.x,0,p0.z),new Vector3(crew.Position.x,0,crew.Position.z))>2f&&crew.Position.y<p0.y,"parachute_steers_and_descends");
        int guard=0;
        while(Parachuting&&guard++<2400)crew.Chute(Vector2.zero,.05f);
        SCheck(!Parachuting&&Ejected&&crew.Position.y<=.1f,"parachute_reaches_water_and_hands_over_to_swim");
        Debug.Log("SETTINGS_SUMMARY step10 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step10RoomHostTest(){
        yield return new WaitForSecondsRealtime(.70f);
        string path=Path.Combine(Path.GetTempPath(),"jet-step10-room.txt");
        try{File.Delete(path);}catch{}
        page=1;bool was=test;test=true;Invite();test=was;File.WriteAllText(path,invite);
        float deadline=Time.realtimeSinceStartup+24f;
        while(!peers.Any(p=>p.id>0)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!peers.Any(p=>p.id>0)){SCheck(false,"room_peer_joined");Application.Quit(1);yield break;}
        SCheck(true,"room_peer_joined");
        int pid=peers.Find(p=>p.id>0).id;
        int pseat=System.Array.IndexOf(world.seats,pid);
        int blue=Enumerable.Range(1,2).First(i=>world.seats[i]==0||world.seats[i]==pid);
        if(pseat!=blue)Seat(pid,blue);
        if(world.seats[TeamSize]==0)Seat(id,TeamSize);
        SCheck(Me>=TeamSize&&world.seats[blue]==pid,"host_can_set_opposite_teams");
        Begin();yield return new WaitForSecondsRealtime(.85f);
        w.Score=1000;bool armed=desk.Equip(1)&&desk.Equip(2);
        SCheck(armed&&desk.Current==2,"host_prepares_jet03_for_eject_damage_test");
        yield return new WaitForSecondsRealtime(.08f);
        crew.FlyCheck();yield return new WaitForSecondsRealtime(.55f);
        int peer=PeerSeat();SCheck(peer>=0,"host_knows_peer");
        deadline=Time.realtimeSinceStartup+3f;
        while(peer>=0&&(world.jets[peer].ground||world.jets[peer].foot)&&Time.realtimeSinceStartup<deadline)yield return null;
        int peerLife=world.jets[peer].life;int wallet0=Wallet;int red0=world.red;
        int md=MissileDamageOf(desk.Current);float peerMax=MaxHpOf(world.jets[peer].model),peerAfter=peerMax-md;
        bool hit=Strike(Me,peer,md,"missile",peerLife);
        SCheck(hit&&world.jets[peer].hp==peerAfter&&!world.jets[peer].dead,"host_damages_peer_before_eject");
        yield return new WaitForSecondsRealtime(.55f);
        deadline=Time.realtimeSinceStartup+3f;
        while(!world.jets[peer].dead&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(world.jets[peer].dead,"host_resolves_peer_ejection_as_loss");
        SCheck(world.victories[Me]==1&&world.losses[peer]==1&&world.red==red0+100&&Wallet==wallet0+250,"recent_enemy_damage_credits_ejector_kill_once");
        int redAfter=world.red;int walletAfter=Wallet;
        bool again=Strike(Me,peer,md,"missile",peerLife);
        SCheck(!again&&world.red==redAfter&&Wallet==walletAfter,"wreck_cannot_score_again");
        yield return new WaitForSecondsRealtime(2.0f);
        SCheck(world.seats[peer]>0,"peer_still_connected_during_chute");
        yield return new WaitForSecondsRealtime(4.4f);
        SCheck(world.red==redAfter&&Wallet==walletAfter,"ejection_credit_was_only_once");
        try{File.Delete(path);}catch{}
        Debug.Log("SETTINGS_SUMMARY step10_host failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step10RoomPeerTest(){
        string path=Path.Combine(Path.GetTempPath(),"jet-step10-room.txt");
        float deadline=Time.realtimeSinceStartup+28f;
        while(!File.Exists(path)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!File.Exists(path)){SCheck(false,"peer_invite_file");Application.Quit(1);yield break;}
        page=1;entered=File.ReadAllText(path).Trim();Join();
        deadline=Time.realtimeSinceStartup+15f;while(page!=2&&Time.realtimeSinceStartup<deadline)yield return null;
        if(page!=2){SCheck(false,"peer_join_match");Application.Quit(1);yield break;}
        SCheck(true,"peer_join_match");
        yield return new WaitForSecondsRealtime(.85f);crew.FlyCheck();yield return new WaitForSecondsRealtime(.55f);
        float hurt=MaxHpOf(desk.Current)-MissileDamageOf(2);
        deadline=Time.realtimeSinceStartup+5f;
        while(Mathf.Abs(jet.Health-hurt)>.01f&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(Mathf.Abs(jet.Health-hurt)<.01f&&!jet.Crashed,"peer_hit_by_enemy_before_eject");
        int life=world.jets[Me].life;
        bool ejected=TryEject();
        SCheck(ejected&&Ejected&&Parachuting&&jet.Crashed&&crew.Active,"peer_ejects_into_chute");
        yield return new WaitForSecondsRealtime(6.35f);
        SCheck(Ejected&&Parachuting&&crew.Active&&world.jets[Me].life==life,"peer_still_parachuting_after_six_seconds_and_not_respawned");
        Debug.Log("SETTINGS_SUMMARY step10_peer failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

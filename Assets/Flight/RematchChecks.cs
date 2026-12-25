#if JET_QA
using System.Collections;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step15RoomHostTest(){
        yield return new WaitForSecondsRealtime(.70f);
        string path=Path.Combine(Path.GetTempPath(),"jet-step15-room.txt");
        try{File.Delete(path);}catch{}
        page=1;bool was=test;test=true;Invite();test=was;
        myNickname="蓝隼";if(world.names==null)world.names=new string[TotalPilots];world.names[Me]=SanitizeName(myNickname);
        File.WriteAllText(path,invite);
        // A raw client on an incompatible protocol must not consume the invite or a seat.
        var raw=new TcpClient();raw.NoDelay=true;raw.Connect(IPAddress.Loopback,port);
        string bad=JsonUtility.ToJson(new Msg{cmd="hello",key=secret,name="入侵者",ver=ProtocolVersion-1})+"\n";
        var badBytes=Encoding.UTF8.GetBytes(bad);raw.GetStream().Write(badBytes,0,badBytes.Length);
        yield return new WaitForSecondsRealtime(.35f);
        SCheck(!peers.Any(p=>p.id>0)&&world.seats.Count(x=>x>0)==1,"wrong_protocol_version_does_not_take_seat");
        SCheck(secret!="","wrong_protocol_version_does_not_consume_invite");
        raw.Close();
        float deadline=Time.realtimeSinceStartup+24f;
        while(!peers.Any(p=>p.id>0)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!peers.Any(p=>p.id>0)){SCheck(false,"correct_version_peer_joined");Application.Quit(1);yield break;}
        SCheck(true,"correct_version_peer_joined");
        int peerId=peers.Find(p=>p.id>0).id;int peerSeat=System.Array.IndexOf(world.seats,peerId);
        SCheck(peerSeat>=0&&world.names[peerSeat]=="红隼","host_sees_optional_peer_nickname_without_account");
        var seatsBefore=(int[])world.seats.Clone();
        Begin();yield return new WaitForSecondsRealtime(.85f);
        int mySeat=Me;
        SCheck(world.names[mySeat]=="蓝隼"&&world.names[peerSeat]=="红隼","nicknames_survive_into_match");
        w.Score=555;bool upgraded=desk.Equip(1);lv[0]=3;
        SCheck(upgraded&&desk.Current==1&&desk.Owned>=1,"first_match_has_nondefault_progress_to_clear");
        world.blue=777;world.red=888;world.victories[mySeat]=5;world.time=123.4f;
        int oldHostLife=world.jets[mySeat].life;
        ApplyDamage(75,false,25,oldHostLife,1,1,1,0);
        SCheck(jet.Health==25f,"first_match_state_dirtied_before_rematch");
        End();Snapshot();
        yield return new WaitForSecondsRealtime(.8f);
        bool rematched=Rematch();
        SCheck(rematched&&page==2&&!TrainingMatch,"host_can_rematch_from_results");
        SCheck(seatsBefore.SequenceEqual(world.seats)&&world.names[mySeat]=="蓝隼"&&world.names[peerSeat]=="红隼","rematch_keeps_seats_and_nicknames");
        SCheck(world.time<2f&&world.blue==0&&world.red==0&&w.Score==StartingCash,"rematch_resets_timer_team_score_wallet");
        SCheck(jet.Health==MaxHpOf(0)&&jet.WingDamage==0&&jet.EngineDamage==0&&jet.TankDamage==0&&world.victories[mySeat]==0,"rematch_resets_hull_modules_stats");
        SCheck(desk.Current==0&&desk.Owned==0&&lv.All(x=>x==0),"rematch_resets_aircraft_and_part_progress");
        SCheck(world.jets[mySeat].life>oldHostLife,"rematch_gives_new_life_for_message_epoch");
        yield return new WaitForSecondsRealtime(1.5f);
        SCheck(jet.Health==MaxHpOf(0)&&world.jets[mySeat].hp==MaxHpOf(0)&&world.seats[peerSeat]==peerId,"old_delayed_hit_is_ignored_and_peer_keeps_seat");
        SCheck(world.time<4f&&peers.Any(p=>p.id>0),"rematch_running_and_peer_still_connected");
        try{File.Delete(path);}catch{}
        Debug.Log("SETTINGS_SUMMARY step15_host failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step15RoomPeerTest(){
        string path=Path.Combine(Path.GetTempPath(),"jet-step15-room.txt");
        float deadline=Time.realtimeSinceStartup+28f;
        while(!File.Exists(path)&&Time.realtimeSinceStartup<deadline)yield return null;
        if(!File.Exists(path)){SCheck(false,"peer_invite_file");Application.Quit(1);yield break;}
        page=1;myNickname="红隼";entered=File.ReadAllText(path).Trim();Join();
        deadline=Time.realtimeSinceStartup+15f;while(page!=2&&Time.realtimeSinceStartup<deadline)yield return null;
        if(page!=2){SCheck(false,"peer_join_match");Application.Quit(1);yield break;}
        SCheck(true,"peer_join_match");
        int mySeat=Me,hostSeat=System.Array.FindIndex(world.seats,x=>x==1);
        SCheck(world.names[mySeat]=="红隼"&&world.names[hostSeat]=="蓝隼","peer_sees_both_optional_nicknames");
        int oldHostLife=world.jets[hostSeat].life;
        deadline=Time.realtimeSinceStartup+4f;while(page!=3&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(page==3,"peer_reaches_results");
        deadline=Time.realtimeSinceStartup+6f;while(page!=2&&Time.realtimeSinceStartup<deadline)yield return null;
        SCheck(page==2&&Me==mySeat&&world.seats[mySeat]==id&&world.seats[hostSeat]==1,"peer_rematch_keeps_same_seat_and_host");
        SCheck(world.time<2.5f&&world.blue==0&&world.red==0&&w.Score==StartingCash&&jet.Health==MaxHpOf(0),"peer_rematch_resets_timer_score_wallet_hull");
        SCheck(world.names[mySeat]=="红隼"&&world.names[hostSeat]=="蓝隼","peer_rematch_keeps_nicknames");
        // Delayed damage from the previous match carries the old target life and must be ignored.
        server.Send(new Msg{cmd="hit",a=hostSeat,b=GunDamageOf(0),c=oldHostLife,key="gun",d=999});
        yield return new WaitForSecondsRealtime(1.2f);
        SCheck(world.jets[hostSeat].hp==MaxHpOf(0)&&world.jets[hostSeat].life>oldHostLife,"old_match_hit_ignored_in_new_match");
        SCheck(world.victories[hostSeat]==0&&world.time<4f,"old_match_stats_and_timer_do_not_carry");
        yield return new WaitForSecondsRealtime(1.05f);
        Debug.Log("SETTINGS_SUMMARY step15_peer failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

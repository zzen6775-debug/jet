#if JET_QA
using System.Collections;
using System.Linq;
using UnityEngine;

public partial class Sortie {
    IEnumerator FiveVFiveTest(){
        yield return new WaitForSecondsRealtime(.65f);
        SCheck(TeamSize==5&&TotalPilots==10,"five_v_five_constants");
        SCheck(WorldLayout.Scale==0.5f&&Airspace.HalfWidth==2750f&&Airspace.HalfDepth==4750f&&
            WorldLayout.HomeBlue==3500f&&WorldLayout.HomeRed==10500f,"quarter_area_scale_and_anchors");
        Vector3 probeWall=new Vector3(Airspace.HalfWidth+100f,420f,7000f);
        bool hitWall=Airspace.Limit(ref probeWall,out _);
        SCheck(hitWall&&Mathf.Abs(probeWall.x-Airspace.HalfWidth)<.01f&&Mathf.Abs(Airspace.Margin(new Vector3(0,420,2250f)))<.01f,"quarter_area_air_walls");
        SCheck(world.seats.Length==10&&world.names.Length==10&&world.victories.Length==10&&world.losses.Length==10&&world.formation.Length==10&&world.jets.Length==10,"ten_slot_state_arrays");
        page=1;yield return null;
        Seat(id,TeamSize);
        SCheck(Me==TeamSize&&Home==WorldLayout.HomeRed,"human_can_take_red_fifth_slot");
        Seat(id,0);
        SCheck(Me==0&&Home==WorldLayout.HomeBlue,"human_can_return_to_blue_lead_slot");
        world.map=0;world.timeOfDay=1;Begin();yield return new WaitForSecondsRealtime(.75f);
        SCheck(world.seats.Count(x=>x==0)==TotalPilots-1,"nine_ai_fill_the_ten_slot_match");
        SCheck(Enumerable.Range(0,TotalPilots).Count(i=>i==Me||visual[i]!=null)==TotalPilots,"all_ten_aircraft_are_present");
        SCheck(Enumerable.Range(0,TeamSize).All(i=>world.seats[i]>=0&&Mathf.Abs(world.jets[i].p.z-WorldLayout.HomeBlue)<100f)&&
            Enumerable.Range(TeamSize,TeamSize).All(i=>world.seats[i]>=0&&Mathf.Abs(world.jets[i].p.z-WorldLayout.HomeRed)<100f),"five_blue_and_five_red_slots_share_two_bases");
        Debug.Log("SETTINGS_SUMMARY five failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

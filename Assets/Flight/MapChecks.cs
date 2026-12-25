#if JET_QA
using System.Collections;
using System.Linq;
using UnityEngine;

public partial class Sortie {
    IEnumerator MapSanityTest(){
        yield return new WaitForSecondsRealtime(.8f);
        page=1;yield return new WaitForSecondsRealtime(.25f);
        Vector2[] padCenters=WorldLayout.Pads;
        for(int id=0;id<3;id++){
            world.map=id;yield return new WaitForSecondsRealtime(1.0f);
            int padHits=0;
            foreach(var c in padCenters){
                if(Physics.Raycast(new Vector3(c.x,40,c.y),Vector3.down,out var hit,60,~0,QueryTriggerInteraction.Ignore)&&hit.collider.name=="Field")padHits++;
            }
            var root=mapRoots[Mathf.Clamp(appliedMap,0,2)];
            int runways=root?root.GetComponentsInChildren<BoxCollider>(true).Count(c=>c.name=="Runway"||c.name=="HostileRunway"):-1;
            int depots=root?root.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Depot"):-1;
            int pumps=root?root.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Pump"):-1;
            Debug.Log("MAPTEST "+id+" applied="+appliedMap+" pads="+padHits+"/8 runways="+runways+" depots="+depots+" pumps="+pumps+
                " armories="+crew.armories.Length+" home="+(desk.home?desk.home.position.ToString():"none")+" fuelStops="+crew.fuelStops.Length);
        }
        for(int id=1;id<=2;id++){
            page=1;world.phase=0;world.time=0;world.map=id;
            yield return new WaitForSecondsRealtime(.9f);
            Begin();yield return new WaitForSecondsRealtime(.9f);
            Debug.Log("MAPTEST begin "+id+" applied="+appliedMap+" page="+page+" grounded="+jet.Grounded+" onRunway="+jet.OnRunway+
                " jet="+jet.transform.position+" crew="+crew.Position+" active="+crew.Active+" ammo="+crew.armories.Length+" home="+(desk.home?desk.home.position.ToString():"none"));
            End();yield return new WaitForSecondsRealtime(.35f);
        }
        Debug.Log("MAPTEST_DONE");Application.Quit(0);
    }
    IEnumerator MapRedTest(){
        world.seats=new[]{0,0,0,0,0,1,0,0,0,0};
        yield return new WaitForSecondsRealtime(.8f);
        for(int id=1;id<=2;id++){
            page=1;world.phase=0;world.time=0;world.map=id;
            yield return new WaitForSecondsRealtime(.9f);
            Begin();yield return new WaitForSecondsRealtime(.9f);
            int friendly=FindObjectsOfType<BoxCollider>().Count(c=>c.name=="Runway"&&c.transform.position.z>7000);
            int enemy=FindObjectsOfType<BoxCollider>().Count(c=>c.name=="HostileRunway"&&c.transform.position.z<7000);
            Debug.Log("MAPTEST red "+id+" applied="+appliedMap+" grounded="+jet.Grounded+" onRunway="+jet.OnRunway+" jet="+jet.transform.position+
                " crew="+crew.Position+" home="+(desk.home?desk.home.position.ToString():"none")+" friendlyRunway="+friendly+" enemyRunway="+enemy);
            End();yield return new WaitForSecondsRealtime(.35f);
        }
        Debug.Log("MAPTEST_RED_DONE");Application.Quit(0);
    }
}
#endif

#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator MinimapTest(){
        yield return new WaitForSecondsRealtime(.7f);
        SCheck(MinimapTexture(0)&&MinimapTexture(1)&&MinimapTexture(2),"minimap_three_terrain_textures_loaded");
        SCheck(MinimapTexture(0).width==660&&MinimapTexture(0).height==1140,"minimap_texture_size");
        Vector2 blue=MinimapPoint(0,WorldLayout.HomeBlue),red=MinimapPoint(0,WorldLayout.HomeRed);
        SCheck(blue.y>MiniY+MiniH*.85f&&red.y<MiniY+MiniH*.15f&&Mathf.Abs(blue.x-red.x)<.01f,"minimap_red_north_blue_south");
        SCheck(MiniFuels.Length==4&&MiniSmalls.Length==4&&MiniMains.Length==2,"minimap_site_taxonomy_counts");
        page=1;yield return null;
        for(int id=0;id<3;id++){
            world.map=id;yield return new WaitForSecondsRealtime(.9f);
            CollectMinimapBuildings();
            int nb=minimapBuildings[0].Count,nr=minimapBuildings[1].Count;
            Debug.Log("MINIMAP_COUNTS map="+id+" blue="+nb+" red="+nr+" fuels="+MiniFuels.Length+" small="+MiniSmalls.Length);
            SCheck(nb>=6&&nb==nr,"minimap_buildings_color_coded_map_"+id);
            bool inside=true;foreach(var b in minimapBuildings[0]) {Vector2 p=MinimapPoint(b.x,b.y);if(p.x<MiniX||p.x>MiniX+MiniW||p.y<MiniY||p.y>MiniY+MiniH)inside=false;}
            foreach(var b in minimapBuildings[1]) {Vector2 p=MinimapPoint(b.x,b.y);if(p.x<MiniX||p.x>MiniX+MiniW||p.y<MiniY||p.y>MiniY+MiniH)inside=false;}
            SCheck(inside,"minimap_buildings_inside_frame_map_"+id);
        }
        world.map=0;page=1;yield return new WaitForSecondsRealtime(.45f);
        Begin();yield return new WaitForSecondsRealtime(.9f);
        crew.FlyCheck();yield return null;world.time=12f;
        ToggleMinimap();SCheck(minimapOpen,"minimap_toggle_on");
        Vector2 before=MinimapPointClamped(transform.position);
        jet.transform.position=WorldLayout.ScalePoint(new Vector3(1200,420,6000));
        yield return new WaitForSecondsRealtime(.25f);
        Vector2 after=MinimapPointClamped(transform.position);
        SCheck(Vector2.Distance(before,after)>120f,"minimap_self_marker_tracks_live_position");
        int alive=0;for(int i=0;i<TeamSize;i++)if(i!=Me&&!world.jets[i].dead)alive++;
        SCheck(alive>=1&&world.jets.Length==TotalPilots,"minimap_team_markers_available");
        DrawDisplay();
        int liveAllies=0,liveEnemies=0;
        for(int i=0;i<TotalPilots;i++)if(i!=Me&&!world.jets[i].dead){
            if(i/TeamSize==Me/TeamSize)liveAllies++;else liveEnemies++;
        }
        SCheck(liveEnemies>=1&&LastMinimapEnemies==liveEnemies&&LastMinimapAllies==liveAllies,"minimap_marks_every_live_enemy_and_ally");
        ToggleMinimap();SCheck(!minimapOpen,"minimap_toggle_off");
        DrawDisplay();
        SCheck(liveEnemies>=1&&LastScreenEnemies==liveEnemies&&LastScreenAllies==liveAllies,"screen_overlay_marks_every_live_enemy_and_ally");
        Debug.Log("SETTINGS_SUMMARY minimap failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

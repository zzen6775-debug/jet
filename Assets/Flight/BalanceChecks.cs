#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator BalanceMatrixTest(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();yield return new WaitForSecondsRealtime(.25f);
        int[] hp={80,100,125,200,300},turn={20,34,28,20,30},gun={12,16,22,30,38},mssl={0,0,65,90,100};
        int[] cruise={90,106,112,94,132},boost={140,160,172,142,196},accel={8,16,12,6,20};
        for(int i=0;i<5;i++){
            var s=JetSpec.Fleet[i];
            SCheck(s.hp==hp[i]&&s.turn==turn[i]&&s.gunDamage==gun[i]&&s.missileDamage==mssl[i]&&s.cruise==cruise[i]&&s.boost==boost[i]&&s.accel==accel[i],"balance_spec_exact_jet0"+(i+1));
        }
        SCheck(JetWeapons.BaseGunBulletSpeed==830f&&JetWeapons.GunBulletSpeedScale==2f&&JetWeapons.GunBulletSpeed==1660f,"gun_bullet_speed_doubled_from_830_to_1660");
        int[,] bullets=new int[5,5],booms=new int[5,5];
        for(int a=0;a<5;a++)for(int t=0;t<5;t++){
            bullets[a,t]=Mathf.CeilToInt(hp[t]/(float)gun[a]);
            booms[a,t]=mssl[a]>0?Mathf.CeilToInt(hp[t]/(float)mssl[a]):999;
            Debug.Log("BALANCE_MATRIX attacker=jet0"+(a+1)+" target=jet0"+(t+1)+" hp="+hp[t]+" gunHits="+bullets[a,t]+" missileHits="+(mssl[a]>0?booms[a,t].ToString():"none")+" gunDps="+(gun[a]/.06f).ToString("0"));
        }
        // Low-two-tier gun burden versus high-two-tier answer.
        SCheck(bullets[0,2]==11&&bullets[2,0]==4,"jet03_two_tiers_above_jet01_gun_burden_11_vs_4");
        SCheck(bullets[1,3]==13&&bullets[3,1]==4,"jet04_two_tiers_above_jet02_gun_burden_13_vs_4");
        SCheck(bullets[2,4]==14&&bullets[4,2]==4,"jet05_two_tiers_above_jet03_gun_burden_14_vs_4");
        SCheck(bullets[0,3]==17&&bullets[3,0]==3&&bullets[1,4]==19&&bullets[4,1]==3,"outer_tiers_are_even_more_decisive");
        // Missile stock and damage create the same climb: 04 one-shots 01; 03 cannot kill 05 with its three missiles.
        SCheck(booms[3,0]==1&&booms[4,1]==1,"top_tiers_one_shot_lowest_hulls_with_missiles");
        SCheck(booms[2,4]==5&&JetSpec.Fleet[2].aam==3,"jet03_three_missiles_cannot_kill_jet05");
        SCheck(booms[1,3]==999&&booms[2,3]==4&&booms[3,4]==4,"missile_burden_scales_with_tier");
        SCheck(hp[4]-hp[2]==175&&hp[3]-hp[1]==100&&turn[1]-turn[3]==14,"hull_and_turn_gaps_are_real");
        Debug.Log("SETTINGS_SUMMARY balance_matrix failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator Step04Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.25f);
        SCheck(FleetDesk.cost[1]>StartingCash,"jet02_above_starting_wallet");
        SCheck(Wallet==StartingCash&&desk.Current==0&&!desk.CanUse(1),"player_starts_jet01_cannot_buy_jet02");
        w.Score=1000;
        SCheck(desk.CanUse(1)&&!desk.CanUse(2),"player_must_buy_in_order");
        w.Score=StartingCash;
        int front=-1;
        for(int i=0;i<TotalPilots;i++)if(world.seats[i]==0&&world.formation[i]==1)front=i;
        SCheck(front>=0,"bot_lead_exists");
        if(front>=0){
            int cash=bots[front].cash;
            bots[front].cash=FleetDesk.cost[1]-1;
            SCheck(!bots[front].CanBuy,"bot_cannot_buy_one_point_short");
            bots[front].cash=FleetDesk.cost[1];
            SCheck(bots[front].CanBuy,"bot_can_buy_at_same_price");
            bots[front].cash=cash;
        }
        CheckSquad();
        Debug.Log("SETTINGS_SUMMARY step04 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

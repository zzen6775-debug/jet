#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator Step06Test(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.30f);
        SCheck(MaxStake(200)==50,"cap_quarter_of_200_is_50");
        SCheck(MaxStake(1000)==200,"cap_fixed_at_200");
        SCheck(MaxStake(17)==4,"cap_rounds_down_quarter");
        SCheck(MaxStake(0)==0,"cap_zero_wallet_is_zero");
        SCheck(Odds(0,1,2,1)==10&&Odds(1,1,2,1)==2&&Odds(2,1,2,2)==2&&Odds(3,1,2,2)==5,"odds_unchanged");
        SCheck(CloseBettingSeconds==180,"closing_window_is_three_minutes");

        // Fresh 200 wallet: 51 is rejected without changing balance; 50 is accepted.
        panel=2;spin=0;outcome="";mode=0;first=1;second=2;stake="51";activeWager=0;
        Probe(808,505);
        SCheck(spin==0&&Wallet==200,"ui_rejects_51_at_200_wallet");
        int before=Wallet;stake="50";if(betField)betField.gameObject.SetActive(false);Probe(808,505);
        SCheck(spin>0&&Wallet==before-50&&activeWager>0,"ui_accepts_50_at_200_wallet");
        int wager=activeWager;
        yield return new WaitForSecondsRealtime(3.45f);
        int payout=Wallet-before+50;
        SCheck(spin<=0&&activeWager==0,"first_wager_settles");
        SCheck(payout==Odds(0,1,2,result)*50,"first_wager_payout_correct");
        int settled=Wallet;

        // Put the next already-accepted spin just before the three-minute closing
        // boundary. It must settle exactly once after the boundary and no new bet
        // may start while closed.
        world.time=Duration-CloseBettingSeconds-.10f;
        int cap=MaxStake(Wallet);SCheck(cap>0,"closing_test_has_cap");
        mode=1;stake=cap.ToString();outcome="";activeWager=0;if(betField)betField.gameObject.SetActive(false);
        Probe(808,505);
        SCheck(spin>0&&Wallet==settled-cap&&activeWager>0,"bet_accepted_just_before_close");
        int closingWager=activeWager;
        yield return new WaitForSecondsRealtime(3.45f);
        SCheck(world.time>=Duration-CloseBettingSeconds,"clock_crossed_closing_boundary");
        SCheck(spin<=0&&activeWager==0,"cross_boundary_wager_settled");
        int afterBoundary=Wallet;
        int closingPayout=afterBoundary-(settled-cap);
        SCheck(closingPayout==Odds(1,first,second,result)*cap,"cross_boundary_payout_correct");
        SCheck(closingWager>0,"cross_boundary_wager_id_present");
        yield return new WaitForSecondsRealtime(.30f);
        SCheck(Wallet==afterBoundary,"cross_boundary_wager_settled_only_once");
        stake=Mathf.Max(1,MaxStake(Wallet)).ToString();outcome="";
        Probe(808,505);
        SCheck(spin==0&&Wallet==afterBoundary&&activeWager==0,"closed_window_rejects_new_bet");
        Debug.Log("SETTINGS_SUMMARY step06 failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

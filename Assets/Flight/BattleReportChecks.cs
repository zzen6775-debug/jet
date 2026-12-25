#if JET_QA
using System.Collections;
using System.IO;
using UnityEngine;

// Step 02 regression: drive one short scripted match through the real economy,
// weapon, orb and wager paths. The external validator reads the JSONL file named
// on the BATTLELOG_REPORT summary line and re-computes the balances.
public partial class Sortie {
    IEnumerator BattleReportTest(){
        yield return new WaitForSecondsRealtime(.70f);
        page=1;Begin();
        yield return new WaitForSecondsRealtime(.80f);
        SCheck(BattleReport.Active&&File.Exists(BattleReport.CurrentPath),"report_starts_locally");
        string reportPath=BattleReport.CurrentPath;
        int startWallet=Wallet;

        // Make one bot airborne, hit it five times through Strike (the authoritative
        // damage path), kill it once and try to repeat the same result.
        int enemy=TeamSize;
        var target=world.jets[enemy];
        int gd=GunDamageOf(desk.Current),full=MaxHpOf(target.model);
        target.foot=false;target.ground=false;target.dead=false;target.hp=full;target.p=WorldLayout.ScalePoint(new Vector3(0,300,-700));
        world.jets[Me]=Self();
        for(int i=0;i<6;i++)Strike(Me,enemy,gd,"gun");
        SCheck(!world.jets[enemy].dead&&world.jets[enemy].hp==full-6*gd,"report_six_nonfatal_hits");
        int blueBefore=world.blue;
        Strike(Me,enemy,gd,"gun");
        SCheck(world.jets[enemy].dead&&world.blue==blueBefore+100,"report_one_kill_one_team_score");
        int walletAfterKill=Wallet;
        Strike(Me,enemy,gd,"gun");
        BattleReport.Kill(Me,enemy,world.jets[enemy].life,world.time);
        SCheck(Wallet==walletAfterKill,"report_duplicate_kill_ignored");

        // Real shop paths must debit the ledger and record the purchase.
        int beforeAircraft=Wallet;
        bool bought=desk.Equip(1);
        SCheck(bought&&Wallet==beforeAircraft-FleetDesk.cost[1],"report_aircraft_purchase");
        int beforePart=Wallet;
        bool part=BuyPart(0);
        SCheck(part&&Wallet==beforePart-PartPrice(0),"report_part_purchase");

        // Real wager UI path: single-number bet, wait for the 3 second spin to settle.
        int beforeWager=Wallet;
        int wagerStake=Mathf.Min(30,MaxStake(Wallet));
        panel=2;spin=0;outcome="";mode=0;first=1;second=2;stake=wagerStake.ToString();
        Probe(808,505);
        SCheck(activeWager>0&&Wallet==beforeWager-wagerStake,"report_wager_accepts_and_debits");
        int wager=activeWager;
        yield return new WaitForSecondsRealtime(3.50f);
        int payout=Wallet-beforeWager+wagerStake;
        SCheck(activeWager==0&&spin<=0,"report_wager_settles_once");
        SCheck(payout==Odds(0,1,2,result)*wagerStake,"report_wager_payout_matches_odds");
        int walletAfterWager=Wallet;
        yield return new WaitForSecondsRealtime(.20f);
        SCheck(Wallet==walletAfterWager,"report_wager_does_not_settle_twice");
        panel=0;Cursor.lockState=CursorLockMode.None;

        // Gold and purple orbs through the authoritative Pick path.
        world.balls[0]=crew.Position;world.balls[1]=crew.Position;
        int beforeGold=Wallet;
        Pick(Me,0);
        SCheck(Wallet==beforeGold+200,"report_gold_orb_income");
        Pick(Me,1);
        Pick(Me,1); // duplicate pick must not grant a second bonus
        yield return new WaitForSecondsRealtime(.20f);

        int finalWallet=Wallet,finalBlue=world.blue,finalRed=world.red;
        End();
        SCheck(!BattleReport.Active,"report_finishes_once");
        Debug.Log("BATTLELOG_REPORT|"+reportPath+"|"+startWallet+"|"+finalWallet+"|"+finalBlue+"|"+finalRed+"|"+wager+"|"+result+"|"+payout);

        // A QA build without --battlelog-test must not write a report.
        BattleReport.Begin(world,true,Me,Wallet,false,null);
        SCheck(!BattleReport.Active,"report_disabled_for_other_qa_runs");
        // A broken output path must never throw into the match.
        string invalid=Path.Combine(Application.temporaryCachePath,"jet-report-not-a-directory");
        try{File.WriteAllText(invalid,"x");}catch{}
        BattleReport.Begin(world,true,Me,Wallet,true,invalid);
        SCheck(!BattleReport.Active,"report_io_failure_is_isolated");
        Debug.Log("SETTINGS_SUMMARY battlelog failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

// Local-only, anonymous JSONL reports. No account names, passwords, invite codes or
// network addresses are ever written here. Every failure is isolated from gameplay.
internal static class BattleReport {
    static bool active, finished;
    static StreamWriter writer;
    static string currentPath;
    static int seq, localSeat, lastBlue, lastRed;
    static int[] lastModel;
    static readonly HashSet<string> seen=new HashSet<string>();

    internal static bool Active=>active;
    internal static string CurrentPath=>currentPath;

    static string F(float value)=>value.ToString("0.###",CultureInfo.InvariantCulture);
    static string Esc(string value)=>(value??"").Replace("\\","\\\\").Replace("\"","\\\"");

    static void Close(){
        try{if(writer!=null)writer.Dispose();}catch{}
        writer=null;active=false;
    }

    static void Emit(string json){
        if(!active||writer==null)return;
        try{writer.WriteLine(json);}catch{Close();}
    }

    internal static void Begin(Sortie.World world,bool host,int me,int wallet,bool qaAllowed,string qaDirectory=null){
        Close();finished=false;currentPath=null;seen.Clear();seq=0;localSeat=me;
        string directory;
        #if JET_QA
        if(!qaAllowed)return;
        directory=string.IsNullOrEmpty(qaDirectory)?Path.Combine(Path.GetTempPath(),"JET-BattleReports-QA"):qaDirectory;
        #else
        directory=Path.Combine(Application.persistentDataPath,"BattleReports");
        #endif
        try{
            Directory.CreateDirectory(directory);
            string stamp=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture);
            currentPath=Path.Combine(directory,"report-"+stamp+"-"+(host?"host":"guest")+".jsonl");
            writer=new StreamWriter(currentPath,false,new UTF8Encoding(false));
            writer.AutoFlush=true;
            active=true;
            lastBlue=world.blue;lastRed=world.red;lastModel=new int[Sortie.TotalPilots];
            string seats="";
            for(int i=0;i<Sortie.TotalPilots;i++){
                if(i>0)seats+=",";
                string role=i==me?"human_local":world.seats[i]==0?"bot":"human_remote";
                seats+="\""+role+"\"";
                lastModel[i]=world.jets[i].model;
            }
            seq++;
            Emit("{\"kind\":\"match_start\",\"seq\":"+seq+",\"time\":"+F(world.time)+",\"host\":"+(host?"true":"false")
                +",\"localSeat\":"+me+",\"difficulty\":"+world.diff+",\"seats\":["+seats+"],\"startWallet\":"+wallet
                +",\"startBlue\":"+world.blue+",\"startRed\":"+world.red+"}");
        }catch{Close();currentPath=null;}
    }

    internal static void Observe(Sortie.World world){
        if(!active)return;
        if(lastModel==null||lastModel.Length!=Sortie.TotalPilots)return;
        for(int i=0;i<Sortie.TotalPilots;i++){
            if(world.jets[i].model==lastModel[i])continue;
            lastModel[i]=world.jets[i].model;seq++;
            Emit("{\"kind\":\"model\",\"seq\":"+seq+",\"time\":"+F(world.time)+",\"seat\":"+i+",\"model\":"+lastModel[i]+"}");
        }
        if(world.blue!=lastBlue||world.red!=lastRed){
            int db=world.blue-lastBlue,dr=world.red-lastRed;lastBlue=world.blue;lastRed=world.red;seq++;
            Emit("{\"kind\":\"team_state\",\"seq\":"+seq+",\"time\":"+F(world.time)+",\"blue\":"+lastBlue+",\"red\":"+lastRed+",\"dBlue\":"+db+",\"dRed\":"+dr+"}");
        }
    }

    internal static void Finish(Sortie.World world,int wallet){
        if(!active||finished)return;
        Observe(world);finished=true;seq++;
        Emit("{\"kind\":\"finish\",\"seq\":"+seq+",\"time\":"+F(world.time)+",\"wallet\":"+wallet+",\"blue\":"+world.blue+",\"red\":"+world.red+"}");
        Close();
    }

    internal static void BuyAircraft(int model,int cost,int wallet,float time){
        seq++;Emit("{\"kind\":\"buy_aircraft\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+localSeat+",\"model\":"+model+",\"cost\":"+cost+",\"wallet\":"+wallet+"}");
    }

    internal static void UpgradePart(int part,int level,int cost,int wallet,float time){
        seq++;Emit("{\"kind\":\"upgrade_part\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+localSeat+",\"part\":"+part+",\"level\":"+level+",\"cost\":"+cost+",\"wallet\":"+wallet+"}");
    }

    internal static void WagerPlaced(int wager,int mode,int stake,int wallet,float time){
        seq++;Emit("{\"kind\":\"wager_place\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+localSeat+",\"wager\":"+wager+",\"mode\":"+mode+",\"stake\":"+stake+",\"wallet\":"+wallet+"}");
    }

    internal static void WagerSettled(int wager,int result,int payout,int wallet,float time){
        seq++;Emit("{\"kind\":\"wager_settle\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+localSeat+",\"wager\":"+wager+",\"result\":"+result+",\"payout\":"+payout+",\"wallet\":"+wallet+"}");
    }

    internal static void Orb(int seat,int kind,float time){
        seq++;Emit("{\"kind\":\"orb\",\"seq\":"+seq+",\"time\":"+F(time)+",\"seat\":"+seat+",\"orb\":\""+(kind==0?"gold":"upgrade")+"\"}");
    }

    internal static void Money(string reason,int delta,int wallet,float time){
        seq++;Emit("{\"kind\":\"money\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+localSeat+",\"reason\":\""+Esc(reason)+"\",\"delta\":"+delta+",\"wallet\":"+wallet+"}");
    }

    internal static void BonusPart(int part,int level,float time){
        seq++;Emit("{\"kind\":\"bonus_part\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+localSeat+",\"part\":"+part+",\"level\":"+level+"}");
    }

    internal static void Hit(int from,int to,int amount,float hpAfter,int life,float time,string weapon="hit"){
        seq++;Emit("{\"kind\":\"hit\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+from+",\"victim\":"+to+",\"weapon\":\""+Esc(weapon)+"\",\"amount\":"+amount+",\"hpAfter\":"+F(hpAfter)+",\"life\":"+life+"}");
    }
    internal static void Assist(int from,int victim,int killer,float time){
        seq++;Emit("{\"kind\":\"assist\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+from+",\"victim\":"+victim+",\"killer\":"+killer+"}");
    }
    internal static void Protect(int from,int threat,int protectedSeat,float time){
        seq++;Emit("{\"kind\":\"protect\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+from+",\"threat\":"+threat+",\"protected\":"+protectedSeat+"}");
    }

    internal static void Kill(int from,int to,int life,float time){
        string id=from+":"+to+":"+life;
        if(!seen.Add("kill:"+id))return;
        seq++;Emit("{\"kind\":\"kill\",\"seq\":"+seq+",\"time\":"+F(time)+",\"actor\":"+from+",\"victim\":"+to+",\"life\":"+life+",\"id\":\""+id+"\"}");
    }

    internal static void DamageTaken(int amount,bool lethal,float hpAfter,float time){
        seq++;Emit("{\"kind\":\"damage_taken\",\"seq\":"+seq+",\"time\":"+F(time)+",\"amount\":"+amount+",\"lethal\":"+(lethal?"true":"false")+",\"hpAfter\":"+F(hpAfter)+"}");
    }
}

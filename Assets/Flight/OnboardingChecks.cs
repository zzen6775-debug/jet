#if JET_QA
using System.Collections;
using System.IO;
using UnityEngine;

public partial class Sortie {
    IEnumerator LoadProfileForTest(string name,string pass,int portrait){
        var task=PilotStore.Enter(true,name,pass,portrait);
        while(!task.IsCompleted)yield return null;
        SCheck(task.Result=="","profile_create_"+name);
    }

    IEnumerator OnboardingTest(){
        yield return new WaitForSecondsRealtime(.70f);
        bool hadGuest=PlayerPrefs.HasKey(PilotStore.GuestGuideKey);
        int oldGuest=PlayerPrefs.GetInt(PilotStore.GuestGuideKey,0);
        string oldFolder=PilotStore.TestFolder;
        string folder=Path.Combine(Application.temporaryCachePath,"jet-onboarding-"+System.Guid.NewGuid().ToString("N"));
        PilotStore.TestFolder=folder;PilotStore.SignOut();
        guide=-1;page=0;panel=0;rookieCoach=false;guestGuideReturn=false;
        PlayerPrefs.SetInt(PilotStore.GuestGuideKey,0);PlayerPrefs.Save();

        // First ever guest start: the illustrated five-page guide is opened before the lobby.
        EnterLobbyFromTitle();
        SCheck(page==0&&panel==3&&guide==0&&rookieCoach,"guest_first_start_opens_guide");
        SCheck(!PilotStore.GuestBriefed,"guest_not_marked_before_choice");
        Probe(1132,121); // real "跳过" button hit rectangle
        SCheck(guide==-1&&page==1&&panel==0,"guest_skip_enters_lobby");
        SCheck(PilotStore.GuestBriefed,"guest_skip_persisted");

        // Contextual first-flight prompt is available in the first match, then never forced again.
        Begin();
        yield return null;
        string tip=RookieGroundTip();
        SCheck(tip.Contains("WASD")&&tip.Contains("飞机")&&tip.Contains("H"),"rookie_ground_tip_at_base");
        SCheck(!tip.Contains("左键")&&!tip.Contains("机枪"),"rookie_tip_does_not_restore_bottom_controls");
        rookieCoach=false;
        page=0;panel=0;guide=-1;guestGuideReturn=false;
        EnterLobbyFromTitle();
        SCheck(page==1&&guide==-1&&!rookieCoach,"guest_second_start_not_forced");

        // Replay from settings still works for a guest who has already seen it.
        page=0;panel=3;guide=0;guestGuideReturn=false;
        Probe(1132,121);
        SCheck(guide==-1&&panel==3,"guest_replay_from_settings");
        BackSettings();page=0;panel=0;

        // Accounts keep their own briefed flag; guest completion never marks them.
        yield return LoadProfileForTest("学员甲","Test-pass-123",0);
        SCheck(PilotStore.Current!=null&&!PilotStore.Current.briefed,"fresh_account_still_has_own_guide");
        guide=0;page=0;panel=3;guestGuideReturn=false;
        Probe(1132,121);
        SCheck(PilotStore.Current!=null&&PilotStore.Current.briefed,"account_guide_completion_persists");
        SCheck(PilotStore.GuestBriefed,"account_guide_does_not_clear_guest_flag");
        PilotStore.SignOut();
        yield return LoadProfileForTest("学员乙","Test-pass-456",1);
        SCheck(PilotStore.Current!=null&&!PilotStore.Current.briefed,"second_account_independent");
        PilotStore.SignOut();
        var login=PilotStore.Enter(false,"学员甲","Test-pass-123",0);
        while(!login.IsCompleted)yield return null;
        SCheck(login.Result==""&&PilotStore.Current!=null&&PilotStore.Current.briefed,"first_account_remembers_its_guide");
        PilotStore.SignOut();

        // Restore the machine's real guest preference and remove test-only profiles.
        if(hadGuest)PlayerPrefs.SetInt(PilotStore.GuestGuideKey,oldGuest);else PlayerPrefs.DeleteKey(PilotStore.GuestGuideKey);
        PlayerPrefs.Save();
        PilotStore.TestFolder=oldFolder;
        try{if(Directory.Exists(folder))Directory.Delete(folder,true);}catch{}
        page=0;panel=0;guide=-1;rookieCoach=false;guestGuideReturn=false;
        Debug.Log("SETTINGS_SUMMARY onboarding failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }
}
#endif

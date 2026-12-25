#if JET_QA
using System.Collections;
using UnityEngine;

public partial class Sortie {
    IEnumerator DisplayTest(){
        yield return new WaitForSecondsRealtime(.65f);
        bool had=PlayerPrefs.HasKey(FullscreenPreferenceKey);
        int old=PlayerPrefs.GetInt(FullscreenPreferenceKey,1);
        bool oldField=fullscreen;
        SCheck(DisplayArgsOverride(new[]{"jet.exe","-screen-fullscreen","0"}),"display_cli_fullscreen_override_detected");
        SCheck(DisplayArgsOverride(new[]{"jet.exe","-batchmode"}),"display_cli_batchmode_override_detected");
        SCheck(!DisplayArgsOverride(new[]{"jet.exe"}),"display_plain_launch_uses_preference");
        PlayerPrefs.DeleteKey(FullscreenPreferenceKey);PlayerPrefs.Save();
        LoadOptions();
        SCheck(fullscreen,"display_defaults_to_fullscreen_when_unset");
        SaveFullscreen(false);LoadOptions();
        SCheck(!fullscreen&&PlayerPrefs.GetInt(FullscreenPreferenceKey,1)==0,"display_window_choice_persists");
        SaveFullscreen(true);LoadOptions();
        SCheck(fullscreen&&PlayerPrefs.GetInt(FullscreenPreferenceKey,1)==1,"display_fullscreen_choice_persists");
        int w,h;WindowedSize(1920,1080,out w,out h);
        SCheck(w==1600&&h==900,"display_window_size_1600x900_on_full_hd");
        WindowedSize(1366,768,out w,out h);
        SCheck(w<=1366&&h<=688,"display_window_size_fits_smaller_desktop");
        page=0;panel=3;yield return null;
        Probe(1073,397);
        SCheck(!fullscreen&&PlayerPrefs.GetInt(FullscreenPreferenceKey,1)==0,"display_settings_window_button");
        Probe(961,397);
        SCheck(fullscreen&&PlayerPrefs.GetInt(FullscreenPreferenceKey,1)==1,"display_settings_fullscreen_button");
        panel=0;
        if(had)PlayerPrefs.SetInt(FullscreenPreferenceKey,old);else PlayerPrefs.DeleteKey(FullscreenPreferenceKey);
        PlayerPrefs.Save();fullscreen=oldField;
        Debug.Log("SETTINGS_SUMMARY display failures="+settingsFailures);
        Application.Quit(settingsFailures==0?0:1);
    }

    IEnumerator DisplaySmokeTest(){
        var args=System.Environment.GetCommandLineArgs();
        if(System.Array.IndexOf(args,"--display-live-window")>=0){SetFullscreenOption(false);yield return new WaitForSecondsRealtime(.8f);}
        else if(System.Array.IndexOf(args,"--display-live-fullscreen")>=0){SetFullscreenOption(true);yield return new WaitForSecondsRealtime(.8f);}
        else yield return new WaitForSecondsRealtime(1.4f);
        Debug.Log("DISPLAY_SMOKE fullscreen="+Screen.fullScreen+" mode="+Screen.fullScreenMode+" size="+Screen.width+"x"+Screen.height+
            " display="+Display.main.systemWidth+"x"+Display.main.systemHeight+" pref="+fullscreen);
        Application.Quit(0);
    }
}
#endif

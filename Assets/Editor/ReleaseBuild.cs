using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Clean player build of the hand-edited Sortie scene.  Unlike BuildMatch.Build
// this never regenerates the scene, and unlike Step01QA.Build it omits JET_QA
// so test flags and test-only code are not part of the shipped assembly.
public static class ReleaseBuild {
    public static void Build(){
        const string scene="Assets/Scenes/Sortie.unity";
        const string output="Builds/Release/jet.exe";
        if(!System.IO.File.Exists(scene))throw new Exception("Missing scene: "+scene);
        System.IO.Directory.CreateDirectory("Builds/Release");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{scene},
            locationPathName=output,
            target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.None,
            extraScriptingDefines=new string[0]
        });
        if(report.summary.result!=BuildResult.Succeeded)
            throw new Exception("Release build failed: "+report.summary.result);
        Debug.Log("RELEASE_BUILD_OK "+output);
    }
}

using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Step 01 only: build the existing hand-edited Sortie scene as the JET_QA binary.
// Deliberately does NOT use BuildMatch.Build, which regenerates Sortie from Fleet.
public static class Step01QA {
    public static void Build(){
        const string scene="Assets/Scenes/Sortie.unity";
        const string output="Builds/Step01QA/jet.exe";
        if(!System.IO.File.Exists(scene))throw new Exception("Missing scene: "+scene);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{scene},
            locationPathName=output,
            target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.None,
            extraScriptingDefines=new[]{"JET_QA"}
        });
        if(report.summary.result!=BuildResult.Succeeded)
            throw new Exception("Step01QA build failed: "+report.summary.result);
        Debug.Log("STEP01_QA_BUILD_OK "+output);
    }
}

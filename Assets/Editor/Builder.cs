using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System;
public static class Builder {
    [MenuItem("Last Lord/Build Android")]
    public static void Build(){
        Check();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        EditorSceneManager.SaveScene(scene,"Assets/Frontier.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene.path,true)};
        PlayerSettings.companyName="LastLord";
        PlayerSettings.productName="最后的领主·青松峡谷";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"game.lastlord.pine");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)35;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android,Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3});
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        EditorUserBuildSettings.buildAppBundle=false;
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Build");
        var result=BuildPipeline.BuildPlayer(new[]{"Assets/Frontier.unity"},"Build/PinePass.apk",BuildTarget.Android,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception("APK failed");
    }
    [MenuItem("Last Lord/Check balance")]
    public static void Check(){
        for(int stage=0;stage<1;stage++)for(int mode=0;mode<3;mode++){
            var s=new Siege(stage);s.mounted=mode==2;
            int target=0;
            for(int t=0;t<18000&&s.phase!=Siege.Phase.Won&&s.phase!=Siege.Phase.Lost;t++){
                if(s.phase==Siege.Phase.Choice){
                    int best=0;
                    for(int i=0;i<3;i++)if(s.options[i]<2&&s.perks[s.options[i]]==0)best=i;
                    s.Pick(best);
                }
                var v=Vector2.zero;
                if(mode>0){
                    int j=new[]{1,0,3,2}[target%4];
                    var dest=s.ore>=s.towers[j].Cost?s.towers[j].p:s.mines[0];
                    v=dest-s.lord;
                    if(v.magnitude<1&&s.Near()==j&&s.Buy())target++;
                    if(s.enemies.Count>=6||s.wave==10)for(int i=0;i<3;i++)s.Cast(i);
                }
                s.Step(1f/30,v.normalized);
            }
            Debug.Log($"BALANCE stage={stage+1} mode={mode} wave={s.wave} kills={s.kills} time={s.clock:F1} hp={s.gate} {s.phase}");
            if(mode>0&&s.phase!=Siege.Phase.Won)Debug.LogWarning("Walking strategy failed");
            if(mode==0&&s.phase==Siege.Phase.Won)Debug.LogWarning("Idle strategy won: stage too easy");
        }
    }
}

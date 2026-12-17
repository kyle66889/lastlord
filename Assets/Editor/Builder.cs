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
        // mode 0 stands still; mode 1 mines the rich cart and walks onto build markers in turn.
        for(int mode=0;mode<2;mode++){
            var s=new Siege(0,0);int builds=0;
            for(int t=0;t<40000&&s.phase!=Siege.Phase.Won&&s.phase!=Siege.Phase.Lost;t++){
                if(s.phase==Siege.Phase.Choice){
                    int best=0;
                    for(int i=0;i<3;i++)if(s.options[i]<2&&s.perks[s.options[i]]==0)best=i;
                    s.Pick(best);
                }
                var v=Vector2.zero;
                if(mode>0){
                    // Walk to the next tower when the ore covers it, otherwise pick up nearby
                    // loot or wait by the rich mine for chunks.
                    int j=new[]{1,0,3,2}[builds%4],before=s.towers[j].level;
                    bool want=s.towers[j].level<5&&s.ore>=(s.towers[j].level==0?Siege.Price[j]:s.towers[j].Cost);
                    var dest=want?s.towers[j].p+new Vector2(0,-.6f):s.mines[1];
                    if(!want){float best=4;foreach(var l in s.loot)if(l.source<0&&Vector2.Distance(l.p,s.lord)<best){best=Vector2.Distance(l.p,s.lord);dest=l.p;}}
                    v=dest-s.lord;if(v.magnitude<.25f)v=Vector2.zero;
                    if(want&&s.Near()==j){if(s.towers[j].level==0)s.Build(j);else s.Upgrade(s.towers[j].level%2);}
                    if(s.enemies.Count>=6||s.wave==10)s.Cast();
                    s.Step(1f/30,v.normalized);
                    if(s.towers[j].level>before)builds++;
                }else s.Step(1f/30,v);
            }
            Debug.Log($"BALANCE mode={mode} wave={s.wave} kills={s.kills} time={s.clock:F1} hp={s.gate} picked={s.picked} {s.phase}");
            if(mode>0&&s.phase!=Siege.Phase.Won)Debug.LogWarning("Building strategy failed");
            if(mode==0&&s.phase==Siege.Phase.Won)Debug.LogWarning("Idle strategy won: stage too easy");
        }
    }
}

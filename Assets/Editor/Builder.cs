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
        TrialChecks.Run();
    }
}

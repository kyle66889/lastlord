param([string]$Editor = "E:\Apps\LastLordUnity\6000.7.1f1\Editor\Unity.exe")
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$build = Join-Path $project Build
New-Item -ItemType Directory -Force $build | Out-Null
if (!(Test-Path -LiteralPath $Editor)) { throw "Set -Editor to the Unity.exe path" }
$log = Join-Path $build unity-build.log
$argsList = "-batchmode -nographics -quit -buildTarget Android -projectPath `"$project`" -executeMethod Builder.Build -logFile `"$log`""
$job = Start-Process -FilePath $Editor -ArgumentList $argsList -WindowStyle Hidden -Wait -PassThru
if ($job.ExitCode -ne 0) {
    if (!(Select-String -LiteralPath $log -Pattern 'NoSuchFileException: .*stripped_native_libs.*libil2cpp\.so' -Quiet)) {
        Get-Content $log -Tail 45
        throw "Build failed. See $log"
    }
    # Repackage the Unity-generated project outside its deep intermediate directory.
    $android = Join-Path (Split-Path $Editor) 'Data\PlaybackEngines\AndroidPlayer'
    $src = Join-Path $project 'Library\Bee\Android\Prj\IL2CPP\Gradle'
    $stage = Join-Path $env:TEMP ("LL-" + [guid]::NewGuid().ToString('N').Substring(0,8))
    robocopy $src $stage /E /XD .gradle build /R:1 /W:1
    if ($LASTEXITCODE -ge 8) { throw "Copy failed. See $stage" }
    $launcher = Get-ChildItem "$android\Tools\gradle\lib\gradle-launcher-*.jar" | Select-Object -First 1
    Push-Location $stage
    try {
        & "$android\OpenJDK\bin\java.exe" -classpath $launcher.FullName org.gradle.launcher.GradleMain '-Dorg.gradle.jvmargs=-Xmx2048m' --max-workers=4 :launcher:assembleRelease
        if ($LASTEXITCODE -ne 0) { throw "Gradle failed. See $stage" }
        Copy-Item 'launcher\build\outputs\apk\release\launcher-release.apk' (Join-Path $build PinePass.apk) -Force
    } finally { Pop-Location }
}
Get-Item (Join-Path $build PinePass.apk)

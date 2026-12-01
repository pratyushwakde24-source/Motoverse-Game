using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MotoVerse.Editor
{
    /// <summary>
    /// Cross-platform build pipeline for Windows (Mono/IL2CPP), Android prototype APK,
    /// and iOS Xcode project export. Emits all artifacts to <c>E:\MOTO-VERSE\Builds\</c>
    /// and restores <c>ProjectSettings</c> in a <c>finally</c> block so settings are never
    /// permanently mutated.
    /// </summary>
    public static class PlatformBuildPipeline
    {
        public const string BuildRootDirectory = @"E:\MOTO-VERSE\Builds";
        public const string WinDevOutputPath = @"E:\MOTO-VERSE\Builds\Win64\Dev\MotoVerse_Dev.exe";
        public const string WinReleaseOutputPath = @"E:\MOTO-VERSE\Builds\Win64\Release\MotoVerse.exe";
        public const string AndroidProtoOutputPath = @"E:\MOTO-VERSE\Builds\Android\Prototype\MotoVerse_Proto.apk";
        public const string IosXcodeOutputPath = @"E:\MOTO-VERSE\Builds\iOS\XcodeProject";

        private static readonly string[] CanonicalScenePaths =
        {
            "Assets/MotoVerse/Scenes/TestTrack_Greybox.unity",
            "Assets/MotoVerse/Scenes/City_Greybox.unity",
            "Assets/MotoVerse/Scenes/Mountain_Greybox.unity",
            "Assets/MotoVerse/Scenes/RacingCircuit_Greybox.unity"
        };

        [MenuItem("MotoVerse/Build/Windows/Development (Mono)")]
        public static void BuildWindowsDevelopment()
        {
            BuildProfile(
                profileName: "Win64 Development (Mono)",
                namedTarget: NamedBuildTarget.Standalone,
                buildTarget: BuildTarget.StandaloneWindows64,
                locationPathName: WinDevOutputPath,
                scriptingBackend: ScriptingImplementation.Mono2x,
                strippingLevel: ManagedStrippingLevel.Minimal,
                il2CppConfig: Il2CppCompilerConfiguration.Debug,
                stripEngineCode: false,
                buildOptions: BuildOptions.Development | BuildOptions.AllowDebugging);
        }

        [MenuItem("MotoVerse/Build/Windows/Release (IL2CPP)")]
        public static void BuildWindowsRelease()
        {
            BuildProfile(
                profileName: "Win64 Release (IL2CPP)",
                namedTarget: NamedBuildTarget.Standalone,
                buildTarget: BuildTarget.StandaloneWindows64,
                locationPathName: WinReleaseOutputPath,
                scriptingBackend: ScriptingImplementation.IL2CPP,
                strippingLevel: ManagedStrippingLevel.Medium,
                il2CppConfig: Il2CppCompilerConfiguration.Release,
                stripEngineCode: true,
                buildOptions: BuildOptions.CompressWithLz4HC);
        }

        [MenuItem("MotoVerse/Build/Android/Prototype (APK)")]
        public static void BuildAndroidPrototype()
        {
            AndroidArchitecture prevArch = PlayerSettings.Android.targetArchitectures;
            try
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

                BuildProfile(
                    profileName: "Android Prototype (ARM64 IL2CPP)",
                    namedTarget: NamedBuildTarget.Android,
                    buildTarget: BuildTarget.Android,
                    locationPathName: AndroidProtoOutputPath,
                    scriptingBackend: ScriptingImplementation.IL2CPP,
                    strippingLevel: ManagedStrippingLevel.Medium,
                    il2CppConfig: Il2CppCompilerConfiguration.Release,
                    stripEngineCode: true,
                    buildOptions: BuildOptions.Development);
            }
            finally
            {
                PlayerSettings.Android.targetArchitectures = prevArch;
            }
        }

        [MenuItem("MotoVerse/Build/iOS/Prepare Xcode Project")]
        public static void PrepareIosXcodeProject()
        {
            BuildProfile(
                profileName: "iOS Xcode Project (IL2CPP)",
                namedTarget: NamedBuildTarget.iOS,
                buildTarget: BuildTarget.iOS,
                locationPathName: IosXcodeOutputPath,
                scriptingBackend: ScriptingImplementation.IL2CPP,
                strippingLevel: ManagedStrippingLevel.Medium,
                il2CppConfig: Il2CppCompilerConfiguration.Release,
                stripEngineCode: true,
                buildOptions: BuildOptions.None);
        }

        private static void BuildProfile(
            string profileName,
            NamedBuildTarget namedTarget,
            BuildTarget buildTarget,
            string locationPathName,
            ScriptingImplementation scriptingBackend,
            ManagedStrippingLevel strippingLevel,
            Il2CppCompilerConfiguration il2CppConfig,
            bool stripEngineCode,
            BuildOptions buildOptions)
        {
            string[] scenes = ResolveExistingScenes();
            if (scenes.Length == 0)
            {
                Debug.LogError($"[PlatformBuildPipeline] {profileName}: No canonical scenes found under Assets/MotoVerse/Scenes/. Aborting build.");
                ExitBatchmodeOnFailure();
                return;
            }

            EnsureOutputDirectory(locationPathName, buildTarget == BuildTarget.iOS);

            ScriptingImplementation prevBackend = PlayerSettings.GetScriptingBackend(namedTarget);
            ManagedStrippingLevel prevStripping = PlayerSettings.GetManagedStrippingLevel(namedTarget);
            Il2CppCompilerConfiguration prevIl2CppConfig = PlayerSettings.GetIl2CppCompilerConfiguration(namedTarget);
            bool prevStripEngineCode = PlayerSettings.stripEngineCode;

            try
            {
                PlayerSettings.SetScriptingBackend(namedTarget, scriptingBackend);
                PlayerSettings.SetManagedStrippingLevel(namedTarget, strippingLevel);
                if (scriptingBackend == ScriptingImplementation.IL2CPP)
                {
                    PlayerSettings.SetIl2CppCompilerConfiguration(namedTarget, il2CppConfig);
                }
                PlayerSettings.stripEngineCode = stripEngineCode;

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = locationPathName,
                    target = buildTarget,
                    options = buildOptions
                };

                Debug.Log($"[PlatformBuildPipeline] Starting {profileName} -> '{locationPathName}' ({scenes.Length} scene(s))");
                BuildReport report = BuildPipeline.BuildPlayer(options);
                LogBuildReport(profileName, report);

                if (report == null || report.summary.result != BuildResult.Succeeded)
                {
                    ExitBatchmodeOnFailure();
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                ExitBatchmodeOnFailure();
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(namedTarget, prevBackend);
                PlayerSettings.SetManagedStrippingLevel(namedTarget, prevStripping);
                PlayerSettings.SetIl2CppCompilerConfiguration(namedTarget, prevIl2CppConfig);
                PlayerSettings.stripEngineCode = prevStripEngineCode;
            }
        }

        private static string[] ResolveExistingScenes()
        {
            var resolved = new List<string>(CanonicalScenePaths.Length);
            for (int i = 0; i < CanonicalScenePaths.Length; i++)
            {
                string scenePath = CanonicalScenePaths[i];
                if (File.Exists(scenePath))
                {
                    resolved.Add(scenePath);
                }
                else
                {
                    Debug.LogWarning($"[PlatformBuildPipeline] Canonical scene not found on disk (skipping): {scenePath}");
                }
            }

            return resolved.ToArray();
        }

        private static void EnsureOutputDirectory(string locationPathName, bool isDirectoryTarget)
        {
            string dir = isDirectoryTarget ? locationPathName : Path.GetDirectoryName(locationPathName);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        private static void LogBuildReport(string profileName, BuildReport report)
        {
            if (report == null)
            {
                Debug.LogError($"[PlatformBuildPipeline] {profileName}: BuildReport was null.");
                return;
            }

            BuildSummary summary = report.summary;
            string message =
                $"[PlatformBuildPipeline] {profileName} finished | Result: {summary.result} | " +
                $"Size: {summary.totalSize / (1024f * 1024f):F2} MB | Time: {summary.totalTime.TotalSeconds:F1}s | " +
                $"Errors: {summary.totalErrors} | Warnings: {summary.totalWarnings}";

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
        }

        private static void ExitBatchmodeOnFailure()
        {
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EcoSphere.Editor
{
    // Release builds for testers: a Windows .exe and an Android .apk, never Development Builds (DEV mode stays off, so nothing
    // DEV grants reaches a tester's save). Each build first applies the shared player settings: the package id from the
    // company and product names, the app icons (AppIconTools), and Android's IL2CPP on 64-bit ARM, which current phones need.
    // Output goes to Builds/ (ignored by git). Android builds raise the version code each time, so a new APK installs over
    // the old one and keeps the tester's saves.
    public static class AlphaBuildTools
    {
        public const string Folder = "Builds";
        public static string WindowsPath => Path.Combine(Folder, "Windows", PlayerSettings.productName + ".exe");
        public static string AndroidPath => Path.Combine(Folder, "Android", PlayerSettings.productName + "-" + PlayerSettings.bundleVersion + ".apk");

        // "com.<company>.<product>", lowercase letters and digits only (Android's rule for each part).
        public static string PackageId => "com." + Part(PlayerSettings.companyName) + "." + Part(PlayerSettings.productName);
        static string Part(string name)
        {
            string part = Regex.Replace((name ?? "").ToLowerInvariant(), "[^a-z0-9]", "");
            if (part.Length == 0) throw new InvalidOperationException("Set the company and product names in Player Settings");
            return char.IsDigit(part[0]) ? "x" + part : part;
        }

        [MenuItem("EcoSphere/Build Alpha/Windows and Android")]
        public static void BuildBoth() { BuildWindows(); BuildAndroid(); }

        [MenuItem("EcoSphere/Build Alpha/Windows")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, WindowsPath);

        [MenuItem("EcoSphere/Build Alpha/Android")]
        public static void BuildAndroid()
        {
            PlayerSettings.Android.bundleVersionCode++;
            Build(BuildTarget.Android, BuildTargetGroup.Android, AndroidPath);
        }

        public static void Configure()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, PackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;   // an .apk testers can install directly
            EditorUserBuildSettings.development = false;
            AppIconTools.Apply();
            AssetDatabase.SaveAssets();
        }

        static void Build(BuildTarget target, BuildTargetGroup group, string path)
        {
            Configure();
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0 || scenes[0] != BuildSceneOrder.Opening[0]) throw new InvalidOperationException("The build must open on the title scene");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = target, targetGroup = group, options = BuildOptions.None });
            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded) throw new Exception(target + " build " + summary.result + " with " + summary.totalErrors + " errors");
            Debug.Log("ECOSPHERE_ALPHA_BUILD_PASSED " + target + ": " + Path.GetFullPath(path) + " (" + (summary.totalSize / 1048576f).ToString("0.0") + " MB, " + PackageId + ")");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(path);
        }
    }
}

using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif
using UnityEngine;

namespace Spike.EditorTools
{
    /// <summary>
    /// Permanent guard against External Dependency Manager for Unity (EDM4U / Firebase Android Resolver)
    /// generating unescaped spaces inside `file:///...` Maven repository URIs when the Unity project path
    /// contains whitespace (e.g. "presentation layer/TheSpike/My project").
    ///
    /// Runs at three stages:
    /// 1. Editor domain load ([InitializeOnLoad]) to keep Assets/Plugins/Android/*Template.gradle clean.
    /// 2. IPreprocessBuildWithReport (callbackOrder = 10000, after EDM4U Auto-Resolver) before Unity expands templates.
    /// 3. IPostGenerateGradleAndroidProject (callbackOrder = 10000) directly on the generated Gradle project
    ///    (settings.gradle & build.gradle) right before Gradle executes.
    /// </summary>
    [InitializeOnLoad]
    public sealed class AndroidGradleUriSpaceFixer :
        IPreprocessBuildWithReport
#if UNITY_ANDROID
        , IPostGenerateGradleAndroidProject
#endif
    {
        // Matches EDM4U's generated dollar-slashy file URI line when .replace(" ", "%20") is not yet appended.
        private static readonly Regex Edm4uFileUriReplaceRegex = new Regex(
            @"(\$/file:///[^$]*?/\$)\.replace\(\s*""\\\\""\s*,\s*""/""\s*\)(?!\s*\.replace\(\s*"" ""\s*,\s*""%20""\s*\))",
            RegexOptions.Compiled);

        public int callbackOrder => 10000;

        static AndroidGradleUriSpaceFixer()
        {
            EditorApplication.delayCall += PatchProjectGradleTemplatesSilently;
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report != null && report.summary.platform == BuildTarget.Android)
            {
                PatchProjectGradleTemplates();
            }
        }

#if UNITY_ANDROID
        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            PatchProjectGradleTemplates();

            if (string.IsNullOrWhiteSpace(unityLibraryPath))
            {
                return;
            }

            PatchSingleGradleFileIfPresent(Path.Combine(unityLibraryPath, "build.gradle"));
            PatchSingleGradleFileIfPresent(Path.Combine(unityLibraryPath, "settings.gradle"));

            DirectoryInfo parentDir = Directory.GetParent(unityLibraryPath);
            if (parentDir != null && parentDir.Exists)
            {
                PatchSingleGradleFileIfPresent(Path.Combine(parentDir.FullName, "settings.gradle"));
                PatchSingleGradleFileIfPresent(Path.Combine(parentDir.FullName, "build.gradle"));
            }
        }
#endif

        [MenuItem("Tools/Spike/Fix Android Firebase Gradle URI Spaces")]
        public static void PatchProjectGradleTemplates()
        {
            string androidPluginsDir = Path.Combine(Application.dataPath, "Plugins", "Android");
            if (Directory.Exists(androidPluginsDir))
            {
                PatchSingleGradleFileIfPresent(Path.Combine(androidPluginsDir, "settingsTemplate.gradle"));
                PatchSingleGradleFileIfPresent(Path.Combine(androidPluginsDir, "mainTemplate.gradle"));
                PatchSingleGradleFileIfPresent(Path.Combine(androidPluginsDir, "baseProjectTemplate.gradle"));
            }

            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            if (!string.IsNullOrEmpty(projectRoot))
            {
                string beeAndroidDir = Path.Combine(projectRoot, "Library", "Bee", "Android");
                if (Directory.Exists(beeAndroidDir))
                {
                    string[] cachedSettings = Directory.GetFiles(beeAndroidDir, "settings.gradle", SearchOption.AllDirectories);
                    for (int i = 0; i < cachedSettings.Length; i++)
                    {
                        PatchSingleGradleFileIfPresent(cachedSettings[i]);
                    }
                }
            }
        }

        private static void PatchProjectGradleTemplatesSilently()
        {
            try
            {
                PatchProjectGradleTemplates();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AndroidGradleUriSpaceFixer] Non-fatal template check error: " + ex.Message);
            }
        }

        private static bool PatchSingleGradleFileIfPresent(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return false;
            }

            string original = File.ReadAllText(filePath, Encoding.UTF8);
            string patched = SanitizeGradleFileUriSpaces(original);
            if (string.Equals(original, patched, StringComparison.Ordinal))
            {
                return false;
            }

            File.WriteAllText(filePath, patched, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Debug.Log("[AndroidGradleUriSpaceFixer] Encoded spaces (%20) in Maven file:/// URI: " + filePath);
            return true;
        }

        public static string SanitizeGradleFileUriSpaces(string gradleContent)
        {
            if (string.IsNullOrEmpty(gradleContent))
            {
                return gradleContent;
            }

            return Edm4uFileUriReplaceRegex.Replace(
                gradleContent,
                "$1.replace(\"\\\\\", \"/\").replace(\" \", \"%20\")");
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EditorTests
{
    public static class GameBuilder
    {
        public const string GameplayScene = "Assets/Resources/New Scene.unity";
        public const string AndroidSoPath = "Assets/Plugins/Android/libs/arm64-v8a/libSpikeCrossCore.so";
        public const string MappingPath = "Assets/StreamingAssets/button_mapping.json";
        public const string DefaultAppIconAssetPath = "Assets/Resources/NightTicketSprites/store_icon_512x512.png";
        public const string FallbackAppIconAssetPath = "Assets/Resources/NightTicketSprites/volleyball_icon.png";
        public const string TargetCompanyName = "VolleyAceStudio";
        public const string TargetProductName = "Volley Ace 2D";
        public const string TargetApplicationIdentifier = "com.volleyace.sports2d";

        [InitializeOnLoadMethod]
        private static void RegisterBrandingSyncOnLoad()
        {
            EditorApplication.delayCall += SyncGraduationBrandingSettings;
        }

        public static void SyncGraduationBrandingSettings()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool dirty = false;

            if (PlayerSettings.companyName != TargetCompanyName)
            {
                PlayerSettings.companyName = TargetCompanyName;
                dirty = true;
            }
            if (PlayerSettings.productName != TargetProductName)
            {
                PlayerSettings.productName = TargetProductName;
                dirty = true;
            }
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone) != TargetApplicationIdentifier)
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, TargetApplicationIdentifier);
                dirty = true;
            }
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != TargetApplicationIdentifier)
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, TargetApplicationIdentifier);
                dirty = true;
            }
            if (PlayerSettings.SplashScreen.show)
            {
                PlayerSettings.SplashScreen.show = false;
                dirty = true;
            }
            if (!PlayerSettings.Android.optimizedFramePacing)
            {
                PlayerSettings.Android.optimizedFramePacing = true;
                dirty = true;
            }

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultAppIconAssetPath);
            if (iconTex == null)
            {
                iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FallbackAppIconAssetPath);
            }
            Texture2D[] curIcons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (iconTex != null && (curIcons == null || curIcons.Length == 0 || curIcons[0] != iconTex))
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                dirty = true;
            }

            if (dirty)
            {
                AssetDatabase.SaveAssets();
            }

            // Always restore in-memory keystore passwords on Editor load/domain reload so File > Build never fails
            TryApplyReleaseKeystoreInMemory(logConfigured: false);
        }

        public static bool TryApplyReleaseKeystoreInMemory(bool logConfigured)
        {
            string ksPath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            if (string.IsNullOrWhiteSpace(ksPath)) ksPath = ReleaseKeystorePath;
            if (!File.Exists(ksPath)) return false;

            string ksPass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            if (string.IsNullOrWhiteSpace(ksPass))
            {
                string passFile = Path.ChangeExtension(ksPath, ".pass");
                if (File.Exists(passFile))
                {
                    ksPass = File.ReadAllText(passFile).Trim();
                }
            }
            if (string.IsNullOrWhiteSpace(ksPass)) return false;
            string aliasName = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
            if (string.IsNullOrWhiteSpace(aliasName)) aliasName = "upload";
            string aliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");
            if (string.IsNullOrWhiteSpace(aliasPass)) aliasPass = ksPass;

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ksPath;
            PlayerSettings.Android.keystorePass = ksPass;
            PlayerSettings.Android.keyaliasName = aliasName;
            PlayerSettings.Android.keyaliasPass = aliasPass;

            if (logConfigured)
            {
                Debug.Log("[BUILDER] Configured Release Upload Keystore: " + ksPath + " (alias=" + aliasName + ")");
            }
            return true;
        }

        public static string GooglePlayReleaseFolderDir =>
            Path.GetFullPath(Path.Combine(WorkspaceRootPath, "Release", "GooglePlay_Release_Folder"));

        private static readonly string[] FallbackOrderedScenePaths =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/PvECampaign.unity",
            "Assets/Scenes/PvPArena.unity",
            "Assets/Scenes/ShopScouting.unity",
            "Assets/Scenes/PlayerManagement.unity",
            "Assets/Scenes/PlayerUpgrade.unity",
            "Assets/Scenes/InventoryVault.unity",
            GameplayScene
        };

        public static string WorkspaceRootPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", ".."));

        public static string ReleaseApkPath =>
            Path.GetFullPath(Path.Combine(WorkspaceRootPath, "Release", "Android", "VolleyAce2D-v1.0.1-vc2-arm64.apk"));

        public static string ReleaseAabPath =>
            Path.GetFullPath(Path.Combine(WorkspaceRootPath, "Release", "Android", "VolleyAce2D-v1.0.1-vc2.aab"));

        public static string ReleaseKeystorePath =>
            Path.GetFullPath(Path.Combine(WorkspaceRootPath, "Release", "Keystore", "volley_ace_upload.keystore"));

        public static string WindowsDevOutputPath =>
            Path.GetFullPath(Path.Combine(WorkspaceRootPath, "Builds", "WindowsDev", "TheSpikeCross.exe"));

        public static string StandaloneOutputDir =>
            Path.GetFullPath(Path.Combine(WorkspaceRootPath, "Builds", "TheSpikeCross"));

        /// <summary>
        /// Collects all enabled scenes from EditorBuildSettings.scenes (MainMenu.unity [0] .. New Scene.unity [7]),
        /// falling back cleanly to the canonical 8-scene list if EditorBuildSettings is empty.
        /// </summary>
        public static string[] GetEnabledBuildScenes()
        {
            var scenes = new List<string>();
            EditorBuildSettingsScene[] configured = EditorBuildSettings.scenes;
            if (configured != null)
            {
                for (int i = 0; i < configured.Length; i++)
                {
                    if (configured[i] != null &&
                        configured[i].enabled &&
                        !string.IsNullOrWhiteSpace(configured[i].path) &&
                        File.Exists(configured[i].path))
                    {
                        scenes.Add(configured[i].path);
                    }
                }
            }

            if (scenes.Count == 0)
            {
                for (int i = 0; i < FallbackOrderedScenePaths.Length; i++)
                {
                    if (File.Exists(FallbackOrderedScenePaths[i]))
                    {
                        scenes.Add(FallbackOrderedScenePaths[i]);
                    }
                }
            }

            if (scenes.Count == 0)
            {
                scenes.Add(GameplayScene);
            }

            return scenes.ToArray();
        }

        public static void BuildWindows() => BuildStandalonePlayer();
        public static void BuildAndroid() => BuildAndroidApk();

        /// <summary>Development Windows player (enables the env-var gated self-test / diagnostics).</summary>
        public static void BuildWindowsDevPlayer()
        {
            SyncGraduationBrandingSettings();
            string outputPath = WindowsDevOutputPath;
            string outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            string[] scenes = GetEnabledBuildScenes();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            Debug.Log($"[BUILDER] Windows dev player ({scenes.Length} scenes): {report.summary.result} size={report.summary.totalSize} errors={report.summary.totalErrors} -> {outputPath}");
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Fails the build early if the Android native library is not a genuine AArch64 ELF or the mapping is missing.</summary>
        private static string AndroidPreflight()
        {
            if (!File.Exists(AndroidSoPath)) return "missing " + AndroidSoPath;
            byte[] h = new byte[20];
            using (var f = File.OpenRead(AndroidSoPath)) f.Read(h, 0, h.Length);
            bool elf = h[0] == 0x7F && h[1] == (byte)'E' && h[2] == (byte)'L' && h[3] == (byte)'F';
            bool is64 = h[4] == 2;
            int machine = h[18] | (h[19] << 8);
            if (!elf || !is64 || machine != 0xB7) return $"{AndroidSoPath} is not an ELF64 AArch64 shared object (elf={elf} class64={is64} e_machine=0x{machine:X})";
            if (!File.Exists(MappingPath)) return "missing " + MappingPath;
            return null;
        }

        private static void VerifyApk(string apk)
        {
            var lines = new List<string>();
            using (var zip = System.IO.Compression.ZipFile.OpenRead(apk))
            {
                foreach (var e in zip.Entries)
                {
                    if (e.FullName.StartsWith("lib/") || e.FullName.Contains("button_mapping") || e.FullName == "AndroidManifest.xml")
                        lines.Add($"{e.FullName}  {e.Length} bytes");
                }
            }
            bool hasSo = lines.Exists(l => l.StartsWith("lib/arm64-v8a/libSpikeCrossCore.so"));
            bool hasMap = lines.Exists(l => l.StartsWith("assets/button_mapping.json"));
            lines.Insert(0, $"APK {apk} size={new FileInfo(apk).Length} libSpikeCrossCore.so={hasSo} button_mapping.json={hasMap}");
            File.WriteAllLines(Path.ChangeExtension(apk, ".contents.txt"), lines);
            foreach (var l in lines) Debug.Log("[BUILDER][APK] " + l);
            if (!hasSo || !hasMap) throw new Exception("APK verification failed: native library or button mapping not packaged");
        }

        public static void BuildStandalonePlayer()
        {
            Debug.Log("==================================================================");
            Debug.Log("[BUILDER] Building The Spike Cross Standalone Windows Player...");
            Debug.Log("==================================================================");

            SyncGraduationBrandingSettings();
            string[] scenes = GetEnabledBuildScenes();
            string outputDir = StandaloneOutputDir;
            string outputPath = Path.Combine(outputDir, "TheSpikeCross.exe");

            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BUILDER] Standalone build succeeded ({scenes.Length} scenes)! Size: {summary.totalSize} bytes. Location: {outputPath}");

                // Copy SpikeCrossCore.dll to build directory next to executable as an extra safeguard
                string pluginSrc = Path.Combine(Application.dataPath, "Plugins", "x86_64", "SpikeCrossCore.dll");
                string pluginDstExe = Path.Combine(outputDir, "SpikeCrossCore.dll");
                string pluginDstPlugins = Path.Combine(outputDir, "TheSpikeCross_Data", "Plugins", "x86_64", "SpikeCrossCore.dll");

                try
                {
                    if (File.Exists(pluginSrc))
                    {
                        File.Copy(pluginSrc, pluginDstExe, true);
                        Debug.Log($"[BUILDER] Copied native library next to exe: {pluginDstExe}");

                        string pluginsDir = Path.GetDirectoryName(pluginDstPlugins);
                        if (pluginsDir != null && !Directory.Exists(pluginsDir))
                        {
                            Directory.CreateDirectory(pluginsDir);
                        }
                        File.Copy(pluginSrc, pluginDstPlugins, true);
                        Debug.Log($"[BUILDER] Copied native library to Plugins folder: {pluginDstPlugins}");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BUILDER] Note on copying DLL: {ex.Message}");
                }

                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[BUILDER] Standalone build failed with result: {summary.result}");
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Tools/Build/Build Signed Android APK (Phone Test)")]
        public static void MenuBuildAndroidApk()
        {
            BuildAndroidApkInternal(exitEditorOnFinish: Application.isBatchMode);
        }

        public static void BuildAndroidApk()
        {
            BuildAndroidApkInternal(exitEditorOnFinish: Application.isBatchMode);
        }

        private static void BuildAndroidApkInternal(bool exitEditorOnFinish)
        {
            Debug.Log("==================================================================");
            Debug.Log("[BUILDER] Building Volley Ace 2D Signed Android APK...");
            Debug.Log("==================================================================");

            string androidPlaybackRoot = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            string ndkPath = Path.Combine(androidPlaybackRoot, "NDK");
            string sdkPath = Path.Combine(androidPlaybackRoot, "SDK");
            string jdkPath = Path.Combine(androidPlaybackRoot, "OpenJDK");

            if (Directory.Exists(ndkPath))
            {
                EditorPrefs.SetString("AndroidNdkRoot", ndkPath);
                EditorPrefs.SetString("AndroidNdkRootR27", ndkPath);
                Environment.SetEnvironmentVariable("ANDROID_NDK_ROOT", ndkPath);
                Environment.SetEnvironmentVariable("ANDROID_NDK_HOME", ndkPath);
            }
            if (Directory.Exists(sdkPath))
            {
                EditorPrefs.SetString("AndroidSdkRoot", sdkPath);
                Environment.SetEnvironmentVariable("ANDROID_HOME", sdkPath);
                Environment.SetEnvironmentVariable("ANDROID_SDK_ROOT", sdkPath);
            }
            if (Directory.Exists(jdkPath))
            {
                EditorPrefs.SetString("JdkPath", jdkPath);
                Environment.SetEnvironmentVariable("JAVA_HOME", jdkPath);
            }

            TelemetryEnvBuildSync.SyncAllFromEnv(logSummary: true);
            SyncGraduationBrandingSettings();

            PlayerSettings.bundleVersion = "1.0.1";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.stripEngineCode = true;

            if (!TryApplyReleaseKeystoreInMemory(logConfigured: true))
            {
                Debug.LogError("[BUILDER] Release Upload Keystore missing at: " + ReleaseKeystorePath);
                if (exitEditorOnFinish) EditorApplication.Exit(4);
                return;
            }

            string[] scenes = GetEnabledBuildScenes();
            string outputPath = ReleaseApkPath;
            string outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            string preflight = AndroidPreflight();
            if (preflight != null)
            {
                Debug.LogError("[BUILDER] Android preflight failed: " + preflight);
                if (exitEditorOnFinish) EditorApplication.Exit(2);
                return;
            }

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.Generic;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

            if (!TelemetryEnvBuildSync.ShouldIncludeLocalVpsSecretInBundle())
            {
                TelemetryEnvBuildSync.StashLocalVpsSecretOutOfStreamingAssets();
            }
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
            }
            finally
            {
                TelemetryEnvBuildSync.RestoreLocalVpsSecretToStreamingAssets();
            }

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded && File.Exists(outputPath))
            {
                Debug.Log($"[BUILDER] Android APK build succeeded ({scenes.Length} scenes)! Size: {new FileInfo(outputPath).Length} bytes. Location: {outputPath}");
                try
                {
                    VerifyApk(outputPath);
                    if (Directory.Exists(GooglePlayReleaseFolderDir))
                    {
                        string mirrorApk = Path.Combine(GooglePlayReleaseFolderDir, Path.GetFileName(outputPath));
                        File.Copy(outputPath, mirrorApk, overwrite: true);
                        Debug.Log("[BUILDER] Mirrored APK to: " + mirrorApk);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError("[BUILDER] " + ex.Message);
                    if (exitEditorOnFinish) EditorApplication.Exit(3);
                    return;
                }
                if (exitEditorOnFinish) EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[BUILDER] Android APK build failed with result: {summary.result}");
                if (exitEditorOnFinish) EditorApplication.Exit(1);
            }
        }

        [MenuItem("Tools/Build/Build Google Play Release AAB")]
        public static void MenuBuildAndroidAab()
        {
            BuildAndroidAabInternal(exitEditorOnFinish: Application.isBatchMode);
        }

        public static void BuildAndroidAab()
        {
            BuildAndroidAabInternal(exitEditorOnFinish: Application.isBatchMode);
        }

        private static void BuildAndroidAabInternal(bool exitEditorOnFinish)
        {
            Debug.Log("==================================================================");
            Debug.Log("[BUILDER] Building Volley Ace 2D Google Play Release AAB...");
            Debug.Log("==================================================================");

            string androidPlaybackRoot = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            string ndkPath = Path.Combine(androidPlaybackRoot, "NDK");
            string sdkPath = Path.Combine(androidPlaybackRoot, "SDK");
            string jdkPath = Path.Combine(androidPlaybackRoot, "OpenJDK");

            if (Directory.Exists(ndkPath))
            {
                EditorPrefs.SetString("AndroidNdkRoot", ndkPath);
                EditorPrefs.SetString("AndroidNdkRootR27", ndkPath);
                Environment.SetEnvironmentVariable("ANDROID_NDK_ROOT", ndkPath);
                Environment.SetEnvironmentVariable("ANDROID_NDK_HOME", ndkPath);
            }
            if (Directory.Exists(sdkPath))
            {
                EditorPrefs.SetString("AndroidSdkRoot", sdkPath);
                Environment.SetEnvironmentVariable("ANDROID_HOME", sdkPath);
                Environment.SetEnvironmentVariable("ANDROID_SDK_ROOT", sdkPath);
            }
            if (Directory.Exists(jdkPath))
            {
                EditorPrefs.SetString("JdkPath", jdkPath);
                Environment.SetEnvironmentVariable("JAVA_HOME", jdkPath);
            }

            TelemetryEnvBuildSync.SyncAllFromEnv(logSummary: true);
            SyncGraduationBrandingSettings();

            PlayerSettings.bundleVersion = "1.0.1";
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.stripEngineCode = true;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Configure Release Upload Keystore signing (mandatory for Google Play Console AAB upload)
            string ksPath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            if (string.IsNullOrWhiteSpace(ksPath)) ksPath = ReleaseKeystorePath;
            string ksPass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            if (string.IsNullOrWhiteSpace(ksPass))
            {
                string passFile = Path.ChangeExtension(ksPath, ".pass");
                if (File.Exists(passFile))
                {
                    ksPass = File.ReadAllText(passFile).Trim();
                }
            }
            string aliasName = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
            if (string.IsNullOrWhiteSpace(aliasName)) aliasName = "upload";
            string aliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");
            if (string.IsNullOrWhiteSpace(aliasPass)) aliasPass = ksPass;

            if (File.Exists(ksPath) && !string.IsNullOrWhiteSpace(ksPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = aliasName;
                PlayerSettings.Android.keyaliasPass = aliasPass;
                Debug.Log("[BUILDER] Configured Release Upload Keystore: " + ksPath + " (alias=" + aliasName + ")");
            }
            else
            {
                Debug.LogError("[BUILDER] Release Upload Keystore missing at: " + ksPath);
                if (exitEditorOnFinish) EditorApplication.Exit(4);
                return;
            }

            string preflight = AndroidPreflight();
            if (preflight != null)
            {
                Debug.LogError("[BUILDER] Android preflight failed: " + preflight);
                if (exitEditorOnFinish) EditorApplication.Exit(2);
                return;
            }

            string[] scenes = GetEnabledBuildScenes();
            string outputPath = ReleaseAabPath;
            string outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.Generic;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

            if (!TelemetryEnvBuildSync.ShouldIncludeLocalVpsSecretInBundle())
            {
                TelemetryEnvBuildSync.StashLocalVpsSecretOutOfStreamingAssets();
            }
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
            }
            finally
            {
                TelemetryEnvBuildSync.RestoreLocalVpsSecretToStreamingAssets();
                EditorUserBuildSettings.buildAppBundle = false;
            }

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded && File.Exists(outputPath))
            {
                long sizeBytes = new FileInfo(outputPath).Length;
                Debug.Log($"[BUILDER] Google Play AAB build SUCCEEDED ({scenes.Length} scenes)! Size: {sizeBytes} bytes -> {outputPath}");
                try
                {
                    if (Directory.Exists(GooglePlayReleaseFolderDir))
                    {
                        string mirrorAab = Path.Combine(GooglePlayReleaseFolderDir, Path.GetFileName(outputPath));
                        File.Copy(outputPath, mirrorAab, overwrite: true);
                        Debug.Log("[BUILDER] Mirrored AAB to: " + mirrorAab);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[BUILDER] Mirror AAB warning: " + ex.Message);
                }
                if (exitEditorOnFinish) EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[BUILDER] Google Play AAB build FAILED: {summary.result} (errors={summary.totalErrors})");
                if (exitEditorOnFinish) EditorApplication.Exit(1);
            }
        }
    }
}

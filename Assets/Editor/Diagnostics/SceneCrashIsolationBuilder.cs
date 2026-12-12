using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Diagnostics
{
    // Batch-only diagnostic builds. Original scenes and Build Settings are never saved or changed.
    public static class SceneCrashIsolationBuilder
    {
        [Serializable]
        private sealed class Catalog
        {
            public string scenePath;
            public int buildIndex;
            public ComponentEntry[] components;
        }

        [Serializable]
        private sealed class ComponentEntry
        {
            public string key;
            public string objectPath;
            public string siblingPath;
            public int componentIndex;
            public string type;
            public string componentGlobalId;
            public string scriptGlobalId;
            public string scriptAssetPath;
            public string scriptGuid;
            public long scriptLocalId;
            public string prefabSource;
            public bool missingScript;
        }

        [Serializable]
        private sealed class IsolationBuildResult
        {
            public string runId;
            public string originalScene;
            public int targetIndex;
            public string bootstrapSubstitution;
            public string output;
            public string target;
            public bool development;
            public bool temporaryStandaloneIl2Cpp;
            public string[] removedKeys;
            public string status;
            public string error;
        }

        private const string GeneratedDirectory = "Assets/Scripts/Diagnostics/GeneratedScenes";

        public static void ExportCatalog()
        {
            RequireBatchMode();
            string scenePath = Arg("-isoScene", true);
            string output = Arg("-isoManifest", true);
            Catalog catalog = Collect(scenePath);
            WriteJson(output, catalog);
            Debug.Log("[SCENE_ISO] catalog=" + output + " components=" + catalog.components.Length);
        }

        public static void BuildFromCommandLine()
        {
            RequireBatchMode();
            string scenePath = Arg("-isoScene", true);
            string removeFile = Arg("-isoRemoveKeys", false);
            string output = Path.GetFullPath(Arg("-isoOutput", true));
            string runId = Arg("-isoRunId", true);
            string targetName = Arg("-isoTarget", true);
            bool development = string.Equals(Arg("-isoDevelopment", false), "true", StringComparison.OrdinalIgnoreCase);
            bool temporaryStandaloneIl2Cpp = string.Equals(
                Arg("-isoTemporaryStandaloneIl2Cpp", false), "true", StringComparison.OrdinalIgnoreCase);
            string resultPath = Arg("-isoResult", true);
            var result = new IsolationBuildResult
            {
                runId = runId, originalScene = scenePath, output = output,
                target = targetName, development = development,
                temporaryStandaloneIl2Cpp = temporaryStandaloneIl2Cpp,
                status = "BUILD_FAILED", error = "Build did not complete."
            };
            string targetCopy = null;
            string bootstrap = null;
            BuildTargetGroup backendGroup = BuildTargetGroup.Unknown;
            ScriptingImplementation previousBackend = default;
            bool backendChanged = false;
            try
            {
                if (runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || string.IsNullOrWhiteSpace(runId))
                    throw new ArgumentException("Invalid run ID.");
                Catalog catalog = Collect(scenePath);
                result.targetIndex = catalog.buildIndex;
                if (catalog.buildIndex == 0)
                    throw new InvalidOperationException("Target index 0 cannot use a bootstrap while preserving its index.");
                var removals = new HashSet<string>(
                    removeFile == null ? Array.Empty<string>() : File.ReadAllLines(removeFile)
                        .Select(s => s.Trim()).Where(s => s.Length > 0), StringComparer.Ordinal);
                var selected = catalog.components.Where(c => removals.Contains(c.key)).ToArray();
                if (selected.Length != removals.Count)
                    throw new InvalidOperationException("Removal list contains unknown or duplicate component keys.");
                result.removedKeys = selected.Select(c => c.key).ToArray();

                if (!AssetDatabase.IsValidFolder(GeneratedDirectory))
                    AssetDatabase.CreateFolder("Assets/Scripts/Diagnostics", "GeneratedScenes");
                targetCopy = GeneratedDirectory + "/Target_" + runId + ".unity";
                bootstrap = GeneratedDirectory + "/Bootstrap_" + runId + ".unity";
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(targetCopy) != null ||
                    AssetDatabase.LoadAssetAtPath<SceneAsset>(bootstrap) != null)
                    throw new IOException("Temporary scene name already exists: " + runId);
                if (!AssetDatabase.CopyAsset(scenePath, targetCopy))
                    throw new IOException("Could not copy target scene.");
                AssetDatabase.ImportAsset(targetCopy);
                Scene copiedScene = EditorSceneManager.OpenScene(targetCopy, OpenSceneMode.Single);
                RemoveSelected(copiedScene, selected);
                EditorSceneManager.SaveScene(copiedScene);

                Scene bootScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var bootObject = new GameObject("SceneCrashIsolationBootstrap");
                bootObject.AddComponent<SceneCrashIsolationProbe>().Configure(catalog.buildIndex, runId);
                EditorSceneManager.SaveScene(bootScene, bootstrap);
                result.bootstrapSubstitution = "build index 0 -> " + bootstrap;

                string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                scenes[catalog.buildIndex] = targetCopy;
                scenes[0] = bootstrap;
                BuildTarget target = ParseTarget(targetName);
                BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
                ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(group);
                if (backend != ScriptingImplementation.IL2CPP)
                {
                    if (target != BuildTarget.StandaloneWindows64 || !temporaryStandaloneIl2Cpp)
                        throw new InvalidOperationException("Diagnostic player requires IL2CPP for " + group +
                            "; use -isoTemporaryStandaloneIl2Cpp true for a Windows-only temporary switch.");
                    backendGroup = group;
                    previousBackend = backend;
                    backendChanged = true;
                    PlayerSettings.SetScriptingBackend(group, ScriptingImplementation.IL2CPP);
                    if (PlayerSettings.GetScriptingBackend(group) != ScriptingImplementation.IL2CPP)
                        throw new InvalidOperationException("Temporary Standalone IL2CPP switch did not take effect.");
                }
                if (target == BuildTarget.Android && EditorUserBuildSettings.buildAppBundle)
                    throw new InvalidOperationException("Android App Bundle mode is active; diagnostic APK build refused to avoid changing project settings.");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = target,
                    options = development ? BuildOptions.Development : BuildOptions.None
                });
                if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                    throw new InvalidOperationException("BuildPipeline result: " + report.summary.result);
                result.status = "BUILD_OK";
                result.error = null;
                Debug.Log("[SCENE_ISO] BUILD_OK run=" + runId + " targetIndex=" + catalog.buildIndex);
            }
            catch (Exception e)
            {
                result.error = e.ToString();
                Debug.LogError("[SCENE_ISO] BUILD_FAILED run=" + runId + " " + e);
                throw;
            }
            finally
            {
                Exception restoreError = null;
                if (backendChanged)
                {
                    try
                    {
                        PlayerSettings.SetScriptingBackend(backendGroup, previousBackend);
                        if (PlayerSettings.GetScriptingBackend(backendGroup) != previousBackend)
                            throw new InvalidOperationException("Original Standalone scripting backend was not restored.");
                        Debug.Log("[SCENE_ISO] restored " + backendGroup + " backend to " + previousBackend);
                    }
                    catch (Exception e)
                    {
                        restoreError = e;
                        result.status = "RESTORE_FAILED";
                        result.error = (result.error ?? "") + "\nBackend restore failed: " + e;
                        Debug.LogError("[SCENE_ISO] backend restore failed: " + e);
                    }
                }
                if (bootstrap != null) AssetDatabase.DeleteAsset(bootstrap);
                if (targetCopy != null) AssetDatabase.DeleteAsset(targetCopy);
                WriteJson(resultPath, result);
                if (restoreError != null)
                    throw new InvalidOperationException("Diagnostic build could not restore Standalone scripting backend.", restoreError);
            }
        }

        private static BuildTarget ParseTarget(string name)
        {
            if (name == "Android") return BuildTarget.Android;
            if (name == "StandaloneWindows64") return BuildTarget.StandaloneWindows64;
            throw new ArgumentException("Supported targets: Android, StandaloneWindows64.");
        }

        private static Catalog Collect(string scenePath)
        {
            if (!scenePath.StartsWith("Assets/", StringComparison.Ordinal) ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
                throw new ArgumentException("-isoScene must be an existing Assets/...unity scene.");
            string[] enabled = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            int buildIndex = Array.IndexOf(enabled, scenePath);
            if (buildIndex < 0) throw new ArgumentException("Target scene is not enabled in Build Settings: " + scenePath);
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var entries = new List<ComponentEntry>();
            foreach (GameObject root in scene.GetRootGameObjects()) CollectObject(root.transform, entries);
            return new Catalog { scenePath = scenePath, buildIndex = buildIndex, components = entries.ToArray() };
        }

        private static void CollectObject(Transform transform, List<ComponentEntry> entries)
        {
            Component[] components = transform.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component != null && !(component is MonoBehaviour)) continue;
                MonoScript script = component == null ? null : MonoScript.FromMonoBehaviour((MonoBehaviour)component);
                string siblingPath = SiblingPath(transform);
                string globalId = component == null ? "missing" : GlobalObjectId.GetGlobalObjectIdSlow(component).ToString();
                string key = siblingPath + "#" + i + "@" + globalId;
                string guid = null;
                long localId = 0;
                if (script != null) AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out guid, out localId);
                entries.Add(new ComponentEntry
                {
                    key = key,
                    objectPath = ObjectPath(transform), siblingPath = siblingPath,
                    componentIndex = i,
                    type = component == null ? "<missing MonoBehaviour>" : component.GetType().FullName,
                    componentGlobalId = globalId,
                    scriptGlobalId = script == null ? null : GlobalObjectId.GetGlobalObjectIdSlow(script).ToString(),
                    scriptAssetPath = script == null ? null : AssetDatabase.GetAssetPath(script),
                    scriptGuid = guid, scriptLocalId = localId,
                    prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject) == null
                        ? null : AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject)),
                    missingScript = component == null
                });
            }
            for (int i = 0; i < transform.childCount; i++) CollectObject(transform.GetChild(i), entries);
        }

        private static void RemoveSelected(Scene scene, ComponentEntry[] selected)
        {
            var localScripts = new HashSet<MonoScript>();
            string sceneGuid = AssetDatabase.AssetPathToGUID(scene.path);
            var groups = selected.GroupBy(e => e.siblingPath);
            foreach (var group in groups)
            {
                Transform transform = Resolve(scene, group.Key);
                if (transform == null) throw new InvalidOperationException("Object missing in copied scene: " + group.Key);
                foreach (ComponentEntry entry in group.Where(e => !e.missingScript).OrderByDescending(e => e.componentIndex))
                {
                    Component[] components = transform.GetComponents<Component>();
                    if (entry.componentIndex >= components.Length)
                        throw new InvalidOperationException("Component index changed: " + entry.key);
                    Component component = components[entry.componentIndex];
                    if (!(component is MonoBehaviour) || component.GetType().FullName != entry.type)
                        throw new InvalidOperationException("Component identity changed: " + entry.key);
                    MonoScript script = MonoScript.FromMonoBehaviour((MonoBehaviour)component);
                    if (script != null &&
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(script, out string scriptGuid, out long _) &&
                        scriptGuid == sceneGuid)
                        localScripts.Add(script);
                    UnityEngine.Object.DestroyImmediate(component, true);
                }
                int selectedMissing = group.Count(e => e.missingScript);
                if (selectedMissing > 0)
                {
                    int actualMissing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                    if (selectedMissing != actualMissing)
                        throw new InvalidOperationException("All missing-script slots on an object must be selected together: " + group.Key);
                    GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
                }
            }
            foreach (MonoScript localScript in localScripts)
            {
                bool stillReferenced = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
                    .Any(behaviour => behaviour != null && MonoScript.FromMonoBehaviour(behaviour) == localScript);
                if (!stillReferenced)
                {
                    UnityEngine.Object.DestroyImmediate(localScript, true);
                    Debug.Log("[SCENE_ISO] removed orphan scene-local MonoScript " + localScript.name);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static Transform Resolve(Scene scene, string siblingPath)
        {
            int[] indices = siblingPath.Split('/').Select(int.Parse).ToArray();
            GameObject[] roots = scene.GetRootGameObjects();
            if (indices.Length == 0 || indices[0] >= roots.Length) return null;
            Transform t = roots[indices[0]].transform;
            for (int i = 1; i < indices.Length; i++)
            {
                if (indices[i] >= t.childCount) return null;
                t = t.GetChild(indices[i]);
            }
            return t;
        }

        private static string SiblingPath(Transform transform)
        {
            var indices = new List<int>();
            for (Transform t = transform; t != null; t = t.parent) indices.Add(t.GetSiblingIndex());
            indices.Reverse();
            return string.Join("/", indices.Select(i => i.ToString()).ToArray());
        }

        private static string ObjectPath(Transform transform)
        {
            var names = new List<string>();
            for (Transform t = transform; t != null; t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names.ToArray());
        }

        private static string Arg(string key, bool required)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == key) return args[i + 1];
            if (required) throw new ArgumentException("Missing " + key);
            return null;
        }

        private static void RequireBatchMode()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Scene crash isolation commands run only in Unity batch mode.");
        }

        private static void WriteJson(string path, object value)
        {
            string fullPath = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllText(fullPath, JsonUtility.ToJson(value, true));
        }
    }
}

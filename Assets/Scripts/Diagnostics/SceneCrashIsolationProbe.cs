using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Diagnostics
{
    // Lives only in the generated bootstrap scene of a diagnostic player.
    public sealed class SceneCrashIsolationProbe : MonoBehaviour
    {
        [SerializeField] private int targetSceneIndex;
        [SerializeField] private string runId;

        private string checkpointPath;

        public void Configure(int sceneIndex, string id)
        {
            targetSceneIndex = sceneIndex;
            runId = id;
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            checkpointPath = Path.Combine(Application.persistentDataPath, "SceneCrashIsolation", runId + ".log");
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.logMessageReceived += OnLog;
            Mark("BOOTSTRAP_AWAKE", "target=" + targetSceneIndex);
        }

        private IEnumerator Start()
        {
            Mark("LOAD_REQUEST", "target=" + targetSceneIndex);
            SceneManager.LoadScene(targetSceneIndex, LoadSceneMode.Single);
            yield return null;
            Mark("FIRST_FRAME", SceneManager.GetActiveScene().name);
            for (int i = 0; i < 60; i++) yield return null;
            Mark("STABLE_60_FRAMES", SceneManager.GetActiveScene().name);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Mark("SCENE_LOADED", scene.buildIndex + ":" + scene.name);
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            Mark("UNITY_ERROR", message + " | " + stack);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Application.logMessageReceived -= OnLog;
        }

        private void Mark(string phase, string detail)
        {
            string line = "[SCENE_ISO] run=" + runId + " phase=" + phase + " detail=" + detail;
            Debug.Log(line);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(checkpointPath));
                File.AppendAllText(checkpointPath, DateTime.UtcNow.ToString("o") + " " + line + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SCENE_ISO] checkpoint write failed: " + e.Message);
            }
        }
    }
}

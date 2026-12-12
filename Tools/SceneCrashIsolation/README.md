# Scene crash isolation

Before migrating scene-local `CourtTrapezoidMesh` components, run `Export-CourtSceneData.ps1` with `-ProjectPath` set to the Unity project and `-PreservedPath` set to `report/scene_crash_isolation/preserved`. It copies the four exact court scenes byte for byte, checks SHA256 hashes, and exports matching component, GameObject, Transform, and local MonoScript YAML to JSON. Inspect `index.json` and the per-scene counts before editing any source scene.

Run only after the interactive Unity Editor is closed and QA grants the editor mutex. The harness never saves an original scene or changes Build Settings. It copies the target scene, removes selected `MonoBehaviour` components from that copy, and builds a temporary bootstrap at build index 0. All other enabled build indices, including the target index, keep their positions. The generated scenes are deleted after each build.

```powershell
pwsh -File .\Tools\SceneCrashIsolation\Run-Isolation.ps1 `
  -UnityPath '<Unity.exe>' `
  -ProjectPath 'Y:\Learn\ProjectTotNghiep\presentation layer\TheSpike\My project' `
  -ScenePath 'Assets/<exact enabled scene path>.unity' `
  -Platform Android -AndroidPackage '<application.id>' `
  -CandidateType 'CourtTrapezoidMesh$' `
  -OutputRoot 'Y:\Learn\ProjectTotNghiep\report\scene-isolation' -Resume
```

Use `-Platform StandaloneWindows64 -DevelopmentPlayer -TemporaryStandaloneIl2Cpp` for a Windows IL2CPP Development Player when the existing Standalone backend is Mono. The builder restores the original backend in `finally` and records a restore failure in its build result. The runner first builds an unmodified target copy, then a copy with all matching candidates removed, then shrinks a passing removal set with `ddmin`. Each run writes `outcome.json`, `outcome.md`, a Unity build log, and a player log. Successful searches also write `summary.json` and `summary.md`. `-Resume` reuses completed runs. The catalog includes component IDs, prefab source, and scene-local `MonoScript` IDs for review.

Outcomes identify suspect components only. A build or runtime exception with its inner cause is needed to prove the actual crash mechanism. If the baseline passes, or removing all candidates does not pass, the runner stops and retains all results.

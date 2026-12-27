@echo off
rem Build BatchRunner.exe (khong dung CMake, khong dung Source/). Ket qua: build\batch\BatchRunner.exe
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
pushd %~dp0..\..
if not exist build\batch mkdir build\batch
set S=Source
set SRC=Headless\BatchRunner.cpp %S%\System\DatasetLogger.cpp %S%\AI\MlFeaturesV1.cpp %S%\AI\MlFeaturesV2.cpp %S%\AI\ModelFile.cpp %S%\Simulation\SpikeNativeApi.cpp %S%\Simulation\SimulationApi.cpp %S%\Simulation\SimulationRuntime.cpp %S%\Simulation\Diagnostics\SimSnapshotJson.cpp %S%\Simulation\Diagnostics\SimDiagnostics.cpp %S%\Input\InputMapping.cpp %S%\ECSCore\ComponentStorage\ComponentStorage.cpp %S%\System\FramePreparationSystem.cpp %S%\System\PlayerInputSystem.cpp %S%\System\Player2InputSystem.cpp %S%\System\UpdateCharacterActionStateSystem.cpp %S%\System\JumpStartSystem.cpp %S%\System\UpdateTrajectory.cpp %S%\System\VelocityIntentSystem.cpp %S%\System\GameRuleEvaluationSystem.cpp %S%\System\Trajectory\TrajectoryMath.cpp %S%\System\Trajectory\TrajectoryUpdate.cpp %S%\System\Trajectory\RallyStateUtils.cpp %S%\System\Trajectory\UpdateTrajectoryFromIntent.cpp %S%\System\Trajectory\UpdateTrajectoryByCollision.cpp
cl /nologo /MP4 /std:c++20 /O2 /Ob2 /GL /MD /EHsc /utf-8 /bigobj /DNDEBUG /DWIN32 /D_WINDOWS /D_CRT_SECURE_NO_WARNINGS /DSIM_BUILD_DLL /DGAME_VERSION=\"core-0df3fae-runner\" /DSPIKE_AI_ACTION_MODEL_HEADER=\"%CD:\=/%/Source/AI/GeneratedAuto/spike_ai_action_random_forest.h\" /I%S% /I%S%\ThirdParty /IHeadless /FI"%CD%\Headless\BatchPrefix.h" %SRC% /Fobuild\batch\ /Fe:build\batch\BatchRunner.exe /link /LTCG /OPT:REF
set RC=%ERRORLEVEL%
popd
exit /b %RC%

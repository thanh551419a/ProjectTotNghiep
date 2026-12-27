@echo off
call "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
pushd %~dp0..\..
set G=%CD%
set O=%G%\build\ReplayRunner.dir\RelWithDebInfo
cl /nologo /std:c++20 /O2 /MD /EHsc /utf-8 /bigobj /D_CRT_SECURE_NO_WARNINGS /DSIM_BUILD_DLL /DGAME_VERSION=\"mongo\" /I%G%\Source /I%G%\Source\ThirdParty /I%G%\Headless Headless\SyncReplay.cpp /Fobuild\SyncReplay.obj /Fe:build\SyncReplay.exe /link %O%\AIInputSystem.obj %O%\ComponentStorage.obj %O%\DatasetLogger.obj %O%\FramePreparationSystem.obj %O%\GameRuleEvaluationSystem.obj %O%\InputMapping.obj %O%\JumpStartSystem.obj %O%\MlFeaturesV1.obj %O%\MlFeaturesV2.obj %O%\ModelFile.obj %O%\Player2InputSystem.obj %O%\PlayerInputSystem.obj %O%\RallyStateUtils.obj %O%\ReplayFile.obj %O%\SimDiagnostics.obj %O%\SimSnapshotJson.obj %O%\SimulationApi.obj %O%\SimulationRuntime.obj %O%\SpikeNativeApi.obj %O%\TrajectoryMath.obj %O%\TrajectoryUpdate.obj %O%\UpdateCharacterActionStateSystem.obj %O%\UpdateTrajectory.obj %O%\UpdateTrajectoryByCollision.obj %O%\UpdateTrajectoryFromIntent.obj %O%\VelocityIntentSystem.obj
popd

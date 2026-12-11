@echo off
rem Vong TU HOC tren core moi: MatchRunner tu choi -> train -> export -> build lai -> do. Chay o repo AI.
rem usage: train_selfplay.bat [so_vong] [config]
rem   train_selfplay.bat 5                      doi thu la MODEL (selfplay_core_v2, mac dinh)
rem   train_selfplay.bat 5 selfplay_core_v1     doi thu la bot luat
rem Config o ProjectTotNghiep-AI\configs\<config>.yaml (log vao SpikeMerged\Logs\auto)
setlocal
set ITER=%1
if "%ITER%"=="" set ITER=5
set CFG=%2
if "%CFG%"=="" set CFG=selfplay_core_v2
set SPIKE_MODEL_FILE=
cd /d %~dp0..\ProjectTotNghiep-AI
.venv\Scripts\python.exe -X utf8 -m spike_ai.selfplay --config configs/%CFG%.yaml --iterations %ITER%
endlocal

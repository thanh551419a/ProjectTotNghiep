@echo off
rem Bot luat (trai) dau bot ML (phai) tren CORE MOI, KHONG cua so, KHONG Axmol. In ket qua tung tran va toc do.
rem usage: run_headless.bat [so_tran] [seed] [tham so them cho MatchRunner...]
rem   vd: run_headless.bat 20 1
rem       run_headless.bat 20 1 --random-stats
rem       run_headless.bat 20 1 --left-model F:\duong\dan\model.bin   (san trai la model thay bot luat)
rem Moi tran co seed rieng = seed + so thu tu tran; chay le "run_headless.bat 1 5" ra dung tran seed 5 cua lo.
rem Log CSV (schema v3) ghi vao Logs\auto\headless; log day du o Logs\auto\headless\debug.txt
setlocal
set myDir=%~dp0
cd /d %myDir%
set MATCHES=%1
if "%MATCHES%"=="" set MATCHES=10
set SEED=%2
if "%SEED%"=="" set SEED=1
set EXTRA=
:collect
if "%~3"=="" goto run
set EXTRA=%EXTRA% %3
shift /3
goto collect
:run
set RUNNER=build\runner\RelWithDebInfo\MatchRunner.exe
if not exist %RUNNER% (
  echo Chua build MatchRunner. Chay: cmake --build build --config RelWithDebInfo --target MatchRunner
  exit /b 1
)
if exist %myDir%Content\ai\spike_model.bin if "%SPIKE_USE_BIN%"=="1" set SPIKE_MODEL_FILE=%myDir%Content\ai\spike_model.bin
if not exist Logs\auto\headless mkdir Logs\auto\headless
%RUNNER% --out Logs\auto\headless --matches %MATCHES% --seed %SEED% --tag headless%EXTRA% > Logs\auto\headless\debug.txt 2>&1
findstr /B /C:"MatchRunner:" /C:"  headless_" /C:"TONG" /C:"TOC DO" /C:"Model" /C:"Bot profile" Logs\auto\headless\debug.txt
endlocal

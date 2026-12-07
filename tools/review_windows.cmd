@echo off
setlocal
set "REVIEW_DIR=%LOCALAPPDATA%\JoistDetailer\UI-Review\%RANDOM%-%RANDOM%"
if not exist "%~dp0JoistDetailer.exe" (
  echo Run this file from the extracted preview package beside JoistDetailer.exe.
  pause
  exit /b 1
)
echo Rendering the drawing and dialogs. The app will close when finished.
start "" /wait "%~dp0JoistDetailer.exe" --ui-review "%REVIEW_DIR%"
set "REVIEW_EXIT=%ERRORLEVEL%"
if exist "%REVIEW_DIR%\review-results.json" (
  type "%REVIEW_DIR%\review-results.json"
  echo.
  echo Captures saved in "%REVIEW_DIR%"
  start "" explorer.exe "%REVIEW_DIR%"
) else (
  echo No review report was produced. Check %%LOCALAPPDATA%%\JoistDetailer\startup-error.log
  set "REVIEW_EXIT=1"
)
pause
exit /b %REVIEW_EXIT%

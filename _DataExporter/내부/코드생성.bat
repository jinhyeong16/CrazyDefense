@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo.
echo ====================================
echo    DataLoader C# Codegen (CS only)
echo ====================================
echo.

:: Developer-only script. Run it from Unity: Tools/GameData/Generate Code (Ctrl+G).
:: Input : _DataExporter\GameData\                    (excel source; git tracked)
:: Output: Assets\Scripts\DataLoader\Generated\       (data classes + Containers.Generated.cs)
:: Only _Enum.json is written here - it is the input for Unity GameEnum codegen,
:: not runtime data. Other table JSON is left alone; data staff run 데이터_내보내기.bat for that.
set "SCRIPT_DIR=%~dp0..\"
set "GAMEDATA_PATH=%SCRIPT_DIR%GameData\"
:: Only _Enum.json lands here. Other table JSON is untouched by code mode.
set "JSON_OUTPUT_PATH=%SCRIPT_DIR%..\Assets\GameData\"
set "CS_OUTPUT_PATH=%SCRIPT_DIR%..\Assets\Scripts\DataLoader\Generated\"
set "CONFIG_PATH=%SCRIPT_DIR%config.json"
set "NODE_SCRIPT=%SCRIPT_DIR%smart_exporter.js"

where node >nul 2>nul
if %errorlevel% neq 0 (
    echo [ERROR] Node.js is not installed.
    echo    https://nodejs.org
    exit /b 1
)

if not exist "%NODE_SCRIPT%" (
    echo [ERROR] smart_exporter.js file not found: %NODE_SCRIPT%
    exit /b 1
)

if not exist "%SCRIPT_DIR%node_modules" (
    echo [INSTALL] Installing dependency packages...
    cd /d "%SCRIPT_DIR%"
    npm install
    if %errorlevel% neq 0 (
        echo [ERROR] Package installation failed.
        exit /b 1
    )
)

set "VERBOSE="
if /i "%~1"=="--verbose" set "VERBOSE=--verbose"
if /i "%~1"=="-v" set "VERBOSE=--verbose"

echo [START] Starting Codegen...
echo    Input (GAMEDATA_PATH): %GAMEDATA_PATH%
echo    Output CS (CS_OUTPUT_PATH): %CS_OUTPUT_PATH%
echo    Config (CONFIG_PATH): %CONFIG_PATH%
echo.

cd /d "%SCRIPT_DIR%"
node "%NODE_SCRIPT%" code %VERBOSE%

set "RESULT=%errorlevel%"

:: 시트가 없어진 생성 클래스를 치운다.
:: Generated 밖에서 한 번이라도 등장하면 (주석이라도) 안 지운다 — 빌드가 깨진다.
if %RESULT% equ 0 (
    echo.
    echo [CLEAN] 미사용 생성 C# 정리 - 시트가 없어진 클래스
    where python >nul 2>nul
    if errorlevel 1 (
        echo    [SKIP] Python 이 없다. 나중에 이것만 돌리면 된다:
        echo           python "_DataExporter\내부\게이트\미사용정리.py" --cs --apply
    ) else (
        python "%SCRIPT_DIR%내부\게이트\미사용정리.py" --cs --apply
    )
)

echo.
echo ====================================
if %RESULT% equ 0 (
    echo    [SUCCESS] Codegen completed.
) else (
    echo    [ERROR] Codegen failed. Check the log above.
)
echo ====================================
exit /b %RESULT%

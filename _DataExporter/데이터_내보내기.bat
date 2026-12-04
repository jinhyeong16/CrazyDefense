@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

:: 색 — WARNING 은 노랑, ERROR 는 빨강. 노랑은 뽑힌 것이고 빨강은 안 뽑힌 것이다.
:: ESC 문자를 못 얻는 콘솔에서는 변수가 비어 글자만 그대로 나온다.
for /f %%a in ('echo prompt $E ^| cmd') do set "ESC=%%a"
set "CW=%ESC%[93m"
set "CE=%ESC%[91m"
set "CG=%ESC%[92m"
set "C0=%ESC%[0m"

echo.
echo ====================================
echo    Excel to JSON Exporter (JSON only)
echo ====================================
echo.

:: Path settings (this folder is the project root)
set "SCRIPT_DIR=%~dp0"
:: This folder lives at the repo root (outside Assets\), so Unity ignores it entirely.
:: Input : _DataExporter\GameData\                    (excel source; git tracked)
:: Output: Assets\GameData\                           (json · Addressables group 'GameData', label 'game_data')
:: C# codegen is NOT part of this script. Run it from Unity: Tools/GameData/Generate Code (Ctrl+G).
:: 번역도 이 파일이 아니다. 번역 시트 최신화와 번들 굽기는 번역_내보내기.bat 이 따로 든다.
set "GAMEDATA_PATH=%SCRIPT_DIR%GameData\"
set "JSON_OUTPUT_PATH=%SCRIPT_DIR%..\Assets\GameData\"
set "CONFIG_PATH=%SCRIPT_DIR%config.json"
set "NODE_SCRIPT=%SCRIPT_DIR%smart_exporter.js"

:: Check Node.js installation
where node >nul 2>nul
if %errorlevel% neq 0 (
    echo %CE%[ERROR] Node.js is not installed. - 아무것도 못 뽑는다%C0%
    echo    Please install Node.js 14 or newer and try again.
    echo    https://nodejs.org
    pause
    exit /b 1
)

:: Check required files
if not exist "%NODE_SCRIPT%" (
    echo %CE%[ERROR] smart_exporter.js file not found: %NODE_SCRIPT% - 아무것도 못 뽑는다%C0%
    pause
    exit /b 1
)

if not exist "%SCRIPT_DIR%package.json" (
    echo %CE%[ERROR] package.json file not found: %SCRIPT_DIR%package.json - 아무것도 못 뽑는다%C0%
    pause
    exit /b 1
)

:: Check and install node_modules
if not exist "%SCRIPT_DIR%node_modules" (
    echo [INSTALL] Installing dependency packages...
    cd /d "%SCRIPT_DIR%"
    npm install
    if %errorlevel% neq 0 (
        echo %CE%[ERROR] Package installation failed. - 아무것도 못 뽑는다%C0%
        pause
        exit /b 1
    )
)

:: Parameter processing
set "COMMAND=all"
set "VERBOSE="
set "FILES="
set "CUSTOM_IN="
set "CUSTOM_OUT="
set "CUSTOM_CONFIG="

:parse_args
if "%~1"=="" goto end_parse

if /i "%~1"=="--in" (
    set "CUSTOM_IN=%~2"
    shift
    shift
    goto parse_args
)
if /i "%~1"=="--out" (
    set "CUSTOM_OUT=%~2"
    shift
    shift
    goto parse_args
)
if /i "%~1"=="--config" (
    set "CUSTOM_CONFIG=%~2"
    shift
    shift
    goto parse_args
)

if /i "%~1"=="--modified" set "COMMAND=modified"
if /i "%~1"=="-m" set "COMMAND=modified"
if /i "%~1"=="--verbose" set "VERBOSE=--verbose"
if /i "%~1"=="-v" set "VERBOSE=--verbose"
if /i "%~1"=="--help" goto show_help
if /i "%~1"=="-h" goto show_help

:: Check if it's an .xlsx file
echo %~1| findstr /i "\.xlsx$" >nul
if %errorlevel% equ 0 (
    set "COMMAND=file"
    set "FILES=!FILES! %~1"
)

shift
goto parse_args

:end_parse

:: Apply custom paths (if provided)
if not "%CUSTOM_IN%"=="" set "GAMEDATA_PATH=%CUSTOM_IN%"
if not "%CUSTOM_OUT%"=="" set "JSON_OUTPUT_PATH=%CUSTOM_OUT%"
if not "%CUSTOM_CONFIG%"=="" set "CONFIG_PATH=%CUSTOM_CONFIG%"

:: Create output directory (after overrides)
if not exist "%JSON_OUTPUT_PATH%" (
    echo [CREATE] Creating JSON output folder: %JSON_OUTPUT_PATH%
    mkdir "%JSON_OUTPUT_PATH%" 2>nul
)

:: Execute
echo [START] Starting Export...
echo    Command: %COMMAND%
echo    Input (GAMEDATA_PATH): %GAMEDATA_PATH%
echo    Output JSON (JSON_OUTPUT_PATH): %JSON_OUTPUT_PATH%
echo    Config (CONFIG_PATH): %CONFIG_PATH%
echo.

cd /d "%SCRIPT_DIR%"

:: Pass paths via environment variables (smart_exporter.js reads these)
set "GAMEDATA_PATH=%GAMEDATA_PATH%"
set "JSON_OUTPUT_PATH=%JSON_OUTPUT_PATH%"
set "CS_OUTPUT_PATH="
set "CONFIG_PATH=%CONFIG_PATH%"

if "%COMMAND%"=="file" (
    node "%NODE_SCRIPT%" file %FILES% %VERBOSE%
) else (
    node "%NODE_SCRIPT%" %COMMAND% %VERBOSE%
)

set "RESULT=%errorlevel%"

:: 전수 모드일 때만 미사용 JSON 을 정리한다.
:: file / --modified 는 전체 시트 목록을 모르므로 돌리면 안 된다 (안 바뀐 표까지 지운다).
if %RESULT% equ 0 if "%COMMAND%"=="all" (
    echo.
    echo [CLEAN] 미사용 JSON 정리 - 엑셀에 그 이름의 출력이 없는 것
    where python >nul 2>nul
    if errorlevel 1 (
        echo    %CW%[SKIP] Python 이 없어 미사용 JSON 정리만 건너뛴다 - JSON 은 이미 뽑았다%C0%
        echo           나중에 이것만 돌리면 된다:
        echo           python "_DataExporter\내부\게이트\미사용정리.py" --json --apply
    ) else (
        python "%SCRIPT_DIR%내부\게이트\미사용정리.py" --json --apply
    )
)

echo.
echo ====================================
if %RESULT% equ 0 (
    echo    %CG%[SUCCESS] Export completed. - 뽑았다%C0%
) else (
    echo    %CE%[ERROR] Export failed. Check the log above. - 실패한 표는 안 뽑혔다%C0%
)
echo ====================================
echo.

:: enum 이름이 UnityEngine/UnityEditor/System/TMPro 직속 타입과 겹치면 그 타입이
:: Game.* 전 파일에서 가려진다 (namespace Game 바로 아래에 나므로).
:: 런타임 어셈블리는 0 에러고 에디터 어셈블리만 깨져서 늦게 발견된다 - 그래서 여기서 잡는다.
:: 내보내기 자체는 이미 끝났다. 이름을 고치라는 알림이라 마지막에 보이게 배너 뒤에 둔다.
if %RESULT% equ 0 if "%COMMAND%"=="all" (
    where python >nul 2>nul
    if not errorlevel 1 (
        python "%SCRIPT_DIR%내부\게이트\이름과enum검사.py"
        if errorlevel 1 (
            echo %CE%####################################%C0%
            echo  %CE%[STOP] enum 이름이 Unity/System 타입과 겹친다.%C0%
            echo         %CE%내보내기는 끝났다 - JSON 은 뽑혔다. 그대로 두면 유니티 에디터 어셈블리가 깨진다.%C0%
            echo         엑셀에서 이름을 바꾸고 다시 돌려라.
            echo         겹친 이름은 바로 위 [예약 이름 충돌] 목록에 있다.
            echo %CE%####################################%C0%
            echo.
        )
    )
)

echo Press any key to close this window...
pause >nul
exit /b %RESULT%

:show_help
echo.
echo Usage: 데이터_내보내기.bat [options] [files...]
echo.
echo Options:
echo   --modified, -m   Process modified files only
echo   --verbose, -v    Show detailed logs
echo   --in PATH        Input folder containing .xlsx files (default: .\GameData\)
echo   --out PATH       Output folder to write .json files (default: ..\Assets\GameData\)
echo   --config PATH    Config file path (default: .\config.json)
echo   --help, -h       Show this help
echo.
echo File specification:
echo   *.xlsx           Process specific Excel files (from input folder) only
echo.
pause
exit /b 0


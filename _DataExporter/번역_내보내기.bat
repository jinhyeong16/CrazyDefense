@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

:: 번역만 굽는다 — 시트 최신화(sync) 뒤 번들 굽기(export). 둘 다 translation.exe 가 한다.
::   입력 : _DataExporter\Localization\LocalizationData.xlsx  (UI 문자열 · 손으로 쓴다)
::          _DataExporter\Localization\DB\<표이름>.xlsx        (DB 컬럼 · sync 가 채운다)
::   출력 : Assets\GameData\Localization\{Korean,English,LocalizationManifest}.json
::          Assets\Scripts\Localization\LocalKey.cs            (개발이 올린다)
::
:: 데이터_내보내기.bat 과 따로 돈다 - 서로 부르지 않는다.
:: sync 는 디스크의 Assets\GameData\*.json 을 읽으므로 게임 DB 엑셀을 고쳤으면 그것을 먼저 누른다.

for /f %%a in ('echo prompt $E ^| cmd') do set "ESC=%%a"
set "CW=%ESC%[93m"
set "CE=%ESC%[91m"
set "CG=%ESC%[92m"
set "C0=%ESC%[0m"

set "TRANSLATION_EXE=%~dp0Translation\bin\publish\translation.exe"
set "TRANSLATION_CONFIG=%~dp0Translation\translation.config.json"

echo.
echo ====================================
echo    Translation Exporter - 번역만
echo ====================================
echo.
echo    시트   : %~dp0Localization\
echo    설정   : %TRANSLATION_CONFIG%
echo    출력   : %~dp0..\Assets\GameData\Localization\
echo.
echo    %CW%sync 는 Assets\GameData\*.json 의 원문을 읽는다 - 지금 디스크에 있는 그대로다.%C0%
echo    %CW%게임 DB 엑셀을 고쳤으면 데이터_내보내기.bat 을 먼저 돌려야 새 행이 시트에 들어간다.%C0%
echo.

:: exe 는 git 에 없다 (bin/ 무시) — 없으면 .NET SDK 로 처음 한 번 빌드한다.
if not exist "%TRANSLATION_EXE%" (
    where dotnet >nul 2>nul
    if errorlevel 1 (
        echo    %CE%[ERROR] translation.exe 가 없고 dotnet 도 없다 - 번역을 못 굽는다%C0%
        echo            .NET SDK 8 이상을 깔고 다시 돌려라.
        echo.
        echo Press any key to close this window...
        pause >nul
        exit /b 1
    )
    echo    [BUILD] translation.exe 가 없어 처음 한 번 빌드한다 ...
    dotnet publish "%~dp0Translation\Translation.Cli\Translation.Cli.csproj" -c Release -o "%~dp0Translation\bin\publish" --self-contained false -p:PublishSingleFile=true >nul
)

if not exist "%TRANSLATION_EXE%" (
    echo.
    echo    %CE%[ERROR] translation.exe 빌드가 실패했다 - 번역을 못 굽는다%C0%
    echo            위 로그를 본다.
    echo.
    echo Press any key to close this window...
    pause >nul
    exit /b 1
)

:: sync 는 게임 JSON 에서 원문을 끌어와 Localization\DB\<표이름>.xlsx 에 채운다.
:: 기존 번역은 지우지 않고 원문이 바뀐 칸만 앞에 [번역수정필요] 를 붙인다.
:: 바뀐 것이 없는 시트는 파일을 아예 쓰지 않는다.
echo.
echo [TRANSLATION] 번역 시트 최신화 - DB 원문을 시트에 채운다
"%TRANSLATION_EXE%" sync -c "%TRANSLATION_CONFIG%"
if errorlevel 1 (
    echo    %CE%[ERROR] 번역 시트 최신화 실패 - 번역 번들을 안 굽고 멈춘다%C0%
    echo            위 로그를 본다. 엑셀이 시트를 열고 있으면 먼저 닫는다.
    echo.
    echo Press any key to close this window...
    pause >nul
    exit /b 1
)

echo.
echo [TRANSLATION] 번역 번들 굽기 - LocalKey.cs 도 같이 굽는다 (개발이 올린다)
"%TRANSLATION_EXE%" export -c "%TRANSLATION_CONFIG%" --strict
if errorlevel 1 (
    echo    %CE%[ERROR] 번역 번들 굽기 실패 - 번역 번들을 안 굽는다%C0%
    echo            위 로그를 본다.
    echo.
    echo Press any key to close this window...
    pause >nul
    exit /b 1
)

echo.
echo ====================================
echo    %CG%[SUCCESS] 번역을 굽었다%C0%
echo ====================================
echo.
echo Press any key to close this window...
pause >nul
exit /b 0

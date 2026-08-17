@echo off
chcp 65001 >nul
title SysMask - Release Build

echo =======================================================
echo          SysMask - Zero-Trace File Disguiser
echo              Release Build Generator
echo =======================================================
echo.

set OUTPUT_DIR=.\Publish_Release

echo [*] Cleaning previous release folder...
if exist "%OUTPUT_DIR%" (
    rd /s /q "%OUTPUT_DIR%"
)

echo [*] Building SysMask in Release mode (.NET 9 Windows)...
echo.

dotnet build "FolderLocker.csproj" -c Release -o "%OUTPUT_DIR%" --no-incremental

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [!] ERROR: Release build failed with error code %ERRORLEVEL%.
    echo.
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo =======================================================
echo [✓] SUCCESS! Release build completed successfully.
echo.
echo Output Folder : %OUTPUT_DIR%
echo Executable    : %OUTPUT_DIR%\SysMask.exe
echo =======================================================
echo.

echo [*] Opening Release folder in Windows Explorer...
start "" explorer "%OUTPUT_DIR%"

echo.
pause

@echo off
chcp 65001 >nul
title SysMask - Professional Installer Generator

echo =======================================================
echo          SysMask - Zero-Trace File Disguiser
echo           Windows Installer (Setup.exe) Builder
echo =======================================================
echo.

set RELEASE_DIR=.\Publish_Release
set INSTALLER_DIR=.\Output_Installer
set ISCC_PATH="C:\Program Files (x86)\Inno Setup 6\ISCC.exe"

if not exist %ISCC_PATH% (
    set ISCC_PATH="C:\Program Files\Inno Setup 6\ISCC.exe"
)

if not exist %ISCC_PATH% (
    echo [!] Inno Setup Compiler (ISCC.exe) was not found in Program Files.
    echo Please ensure Inno Setup is installed.
    echo.
    pause
    exit /b 1
)

echo [*] Step 1: Building Release binaries...
dotnet build "FolderLocker.csproj" -c Release -o "%RELEASE_DIR%" --no-incremental

if %ERRORLEVEL% NEQ 0 (
    echo [!] Build failed!
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo [*] Step 2: Compiling Windows Installer with Inno Setup...
echo.

if exist "%INSTALLER_DIR%" (
    rd /s /q "%INSTALLER_DIR%"
)

%ISCC_PATH% "SysMask_Setup.iss"

if %ERRORLEVEL% NEQ 0 (
    echo [!] Installer creation failed!
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo =======================================================
echo [✓] SUCCESS! Setup Installer created successfully!
echo.
echo Installer File: %INSTALLER_DIR%\SysMask_Setup_v1.0.exe
echo =======================================================
echo.

echo [*] Opening installer directory in Windows Explorer...
start "" explorer "%INSTALLER_DIR%"

echo.
pause

@echo off
chcp 65001 >nul
title SysMask - GitHub Sync & Push Tool

echo =======================================================
echo          SysMask - GitHub Automation Script
echo =======================================================
echo.

set REPO_URL=https://github.com/samadbfoxpro/Sysmask.git

where git >nul 2>nul
if %ERRORLEVEL% NEQ 0 (
    echo [!] ERROR: Git is not installed or not added to PATH.
    echo Please install Git from https://git-scm.com and try again.
    echo.
    pause
    exit /b 1
)

echo [*] Checking Git repository initialization...
if not exist ".git" (
    echo [*] Initializing new Git repository...
    git init -b main
)

echo [*] Checking remote repository origin...
git remote remove origin >nul 2>nul
git remote add origin %REPO_URL%

echo [*] Staging project files (respecting .gitignore)...
git add .

echo [*] Committing changes...
set /p COMMIT_MSG="Enter commit message (Press Enter for default 'Initial commit: SysMask v1.0.0'): "
if "%COMMIT_MSG%"=="" set COMMIT_MSG=Initial commit: SysMask v1.0.0 - Zero-Trace File Disguiser

git commit -m "%COMMIT_MSG%"

echo.
echo [*] Pushing to GitHub (%REPO_URL%)...
echo.
git push -u origin main --force

if %ERRORLEVEL% EQU 0 (
    echo.
    echo =======================================================
    echo [✓] SUCCESS! Project successfully pushed to GitHub:
    echo     https://github.com/samadbfoxpro/Sysmask
    echo =======================================================
) else (
    echo.
    echo [!] Push failed. If this is a private repo or requires authentication,
    echo     please ensure you are logged into Git / GitHub CLI.
)

echo.
pause

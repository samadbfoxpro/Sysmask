@echo off
set PATH=C:\Program Files\Git\cmd;C:\Program Files\Git\bin;%PATH%

echo =======================================================
echo          SysMask - GitHub Push Tool
echo =======================================================
echo.

set REPO_URL=https://github.com/samadbfoxpro/Sysmask.git

echo [*] Setting up Git branch...
git branch -M main >nul 2>nul

echo [*] Setting up remote origin...
git remote remove origin >nul 2>nul
git remote add origin %REPO_URL%

echo [*] Adding project files...
git add -A

echo [*] Committing...
git commit -m "Initial release: SysMask v1.0.0" >nul 2>nul

echo.
echo [*] Uploading to GitHub (%REPO_URL%)...
echo.

git push -u origin main --force

echo.
echo =======================================================
echo Done!
echo =======================================================
pause

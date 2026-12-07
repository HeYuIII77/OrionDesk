@echo off
setlocal
cd /d "%~dp0"

echo ============================================
echo   OrionDesk 一键发布  -^>  publish\
echo ============================================

:: 发布产物是单文件 exe，若 OrionDesk 正在运行会被文件锁挡住
tasklist /fi "imagename eq OrionDesk.UI.exe" 2>nul | find /i "OrionDesk.UI.exe" >nul
if not errorlevel 1 (
    echo [错误] 检测到 OrionDesk 正在运行，请先退出托盘程序再发布。
    pause
    exit /b 1
)

echo.
echo 正在发布 Release 自包含单文件（约需半分钟）...
:: 本机 NuGet 还原异常，依赖已有 obj\project.assets.json，故用 --no-restore
:: 若日后新增了 NuGet 包，先手动执行一次 dotnet restore 再发布
dotnet publish "src\OrionDesk.UI\OrionDesk.UI.csproj" -c Release --no-restore -o "publish"
if errorlevel 1 (
    echo.
    echo [错误] 发布失败，请检查上方输出。
    pause
    exit /b 1
)

echo.
echo [完成] 已发布: %~dp0publish\OrionDesk.UI.exe
pause
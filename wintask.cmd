@echo off
setlocal
pushd "%~dp0"
set "DOTNET_ROLL_FORWARD=Major"
rem Reuse an existing restore so a repeat run does not need network access.
if exist "src\WinTaskCli\obj\project.assets.json" (
    dotnet run --no-restore --project "src\WinTaskCli\WinTaskCli.csproj" -- %*
) else (
    dotnet run --project "src\WinTaskCli\WinTaskCli.csproj" -- %*
)
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%

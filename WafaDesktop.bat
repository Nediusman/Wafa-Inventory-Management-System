@echo off
setlocal
set PORT=5055
set URL=http://localhost:%PORT%

cd /d "%~dp0Wafa.Web.Mvc"
start "WafaInventoryServer" /MIN dotnet run --urls "%URL%"

timeout /t 4 /nobreak >nul
where msedge >nul 2>nul && (start "" msedge --app=%URL% --window-size=1360,860 & exit /b)
where chrome >nul 2>nul && (start "" chrome --app=%URL% --window-size=1360,860 & exit /b)
start "" "%URL%"

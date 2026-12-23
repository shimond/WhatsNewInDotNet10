@echo off
rem Checks every claim of the File-based Apps lesson and writes the results to verify.log.
rem Double-click it. Takes a few minutes the first time (restore + native AOT publish).
setlocal
cd /d "%~dp0"
set "LOG=%~dp0verify.log"
for %%r in ("%~dp0..") do set "ROOT=%%~fr"
set "WORK=%ROOT%\video\filebased-work"
set "APIPROJ=%ROOT%\src\EfCore10"
set "PRODUCTS_API=http://localhost:5086"
echo File-based apps lesson checks, %DATE% %TIME% > "%LOG%"

call :h "1. SDK version (10.0.300 or later is needed for #:include)"
dotnet --version >> "%LOG%" 2>&1
dotnet --list-sdks >> "%LOG%" 2>&1

call :h "2. What the scripts inherit from the parent folder"
echo --- %ROOT%\Directory.Build.props >> "%LOG%"
type "%ROOT%\Directory.Build.props" >> "%LOG%"
echo --- %ROOT%\global.json >> "%LOG%"
type "%ROOT%\global.json" >> "%LOG%"
echo --- evaluated properties of check-stock.cs >> "%LOG%"
dotnet build check-stock.cs -getProperty:TargetFramework -getProperty:Nullable -getProperty:ImplicitUsings -getProperty:LangVersion -getProperty:PublishAot -getProperty:PackAsTool -getProperty:OutputType >> "%LOG%" 2>&1

call :h "3. A token for tenant acme: dotnet user-jwts create --claim tenant_id=acme"
set "PRODUCTS_TOKEN="
dotnet user-jwts create --project "%APIPROJ%" --claim tenant_id=acme --output token < nul > "%WORK%\token.txt" 2> "%WORK%\token-err.txt"
echo user-jwts exit code: %ERRORLEVEL% >> "%LOG%"
type "%WORK%\token-err.txt" >> "%LOG%"
for /f "usebackq delims=" %%t in ("%WORK%\token.txt") do set "PRODUCTS_TOKEN=%%t"
if defined PRODUCTS_TOKEN (echo token created >> "%LOG%") else (echo FAILED to create a token >> "%LOG%")

call :h "4. Start the Products API (src\EfCore10, in-memory SQLite) on %PRODUCTS_API%"
start "ProductsApi-verify" /min cmd /c "dotnet run --project "%APIPROJ%" --launch-profile http -- --in-memory > "%WORK%\api.log" 2>&1"
set n=0
:wait
set /a n+=1
curl -s -o nul %PRODUCTS_API%/products && goto up
if %n% geq 120 goto noapi
ping -n 2 127.0.0.1 > nul
goto wait
:noapi
echo The API did not start. See %WORK%\api.log >> "%LOG%"
goto stopapi
:up
echo API is up (try %n%) >> "%LOG%"
curl -s -o nul -w "GET /products without a token: %%{http_code}\n" %PRODUCTS_API%/products >> "%LOG%"

call :h "5. dotnet run seed.cs  (Bearer token from PRODUCTS_TOKEN)"
dotnet run seed.cs >> "%LOG%" 2>&1
echo seed.cs exit code: %ERRORLEVEL% >> "%LOG%"

call :h "6. dotnet run check-stock.cs -- 10"
dotnet run check-stock.cs -- 10 >> "%LOG%" 2>&1
echo check-stock.cs exit code: %ERRORLEVEL% (1 = low stock found) >> "%LOG%"

call :h "7. Build once, run many: dotnet build check-stock.cs, then dotnet run check-stock.cs --no-build"
dotnet build check-stock.cs >> "%LOG%" 2>&1
echo build exit code: %ERRORLEVEL% >> "%LOG%"
dotnet run check-stock.cs --no-build >> "%LOG%" 2>&1
echo run --no-build exit code: %ERRORLEVEL% >> "%LOG%"

call :h "8. dotnet run --file check-stock.cs -- 5"
dotnet run --file check-stock.cs -- 5 >> "%LOG%" 2>&1
echo exit code: %ERRORLEVEL% >> "%LOG%"

:stopapi
taskkill /FI "WINDOWTITLE eq ProductsApi-verify*" /T /F > nul 2>&1
for /f "tokens=5" %%p in ('netstat -ano ^| findstr ":5086 " ^| findstr LISTENING') do taskkill /PID %%p /T /F > nul 2>&1

call :h "9. Code from stdin: echo ... piped into dotnet run -"
echo Console.WriteLine("hello from stdin"); | dotnet run - >> "%LOG%" 2>&1
echo exit code: %ERRORLEVEL% >> "%LOG%"

call :h "10. #:include shared/Format.cs (video\filebased-work\include-demo)"
dotnet run "%WORK%\include-demo\app.cs" >> "%LOG%" 2>&1
echo exit code: %ERRORLEVEL% >> "%LOG%"

call :h "11. health.cs: one-file Minimal API, health.run.json + appsettings.json"
start "HealthApi-verify" /min cmd /c "dotnet run health.cs > "%WORK%\health.log" 2>&1"
set n=0
:waith
set /a n+=1
curl -s http://localhost:5090/health >> "%LOG%" && goto uph
if %n% geq 90 goto noh
ping -n 2 127.0.0.1 > nul
goto waith
:noh
echo health.cs did not start, see %WORK%\health.log >> "%LOG%"
goto stoph
:uph
echo. >> "%LOG%"
:stoph
taskkill /FI "WINDOWTITLE eq HealthApi-verify*" /T /F > nul 2>&1
for /f "tokens=5" %%p in ('netstat -ano ^| findstr ":5090 " ^| findstr LISTENING') do taskkill /PID %%p /T /F > nul 2>&1

call :h "12. dotnet project convert on a copy of seed.cs (video\filebased-work\convert-demo)"
copy /y seed.cs "%WORK%\convert-demo\seed.cs" > nul
pushd "%WORK%\convert-demo"
if exist seed rmdir /s /q seed
dotnet project convert seed.cs >> "%LOG%" 2>&1
echo convert exit code: %ERRORLEVEL% >> "%LOG%"
echo --- files: >> "%LOG%"
dir /b /s >> "%LOG%"
for %%f in (seed\*.csproj) do (echo --- %%f & type "%%f") >> "%LOG%"
popd

call :h "13. dotnet publish: default (native AOT) vs PublishAot=false (video\filebased-work\publish-demo)"
set "PUB=%WORK%\publish-demo"
copy /y health.cs "%PUB%\" > nul
copy /y health-aot.cs "%PUB%\" > nul
copy /y appsettings.json "%PUB%\" > nul
findstr /v /c:"#:property PublishAot" health.cs > "%PUB%\health-default.cs"
pushd "%PUB%"
if exist artifacts rmdir /s /q artifacts
echo --- a) health-default.cs: anonymous type, no PublishAot line (the default) >> "%LOG%"
dotnet publish health-default.cs >> "%LOG%" 2>&1
echo exit code: %ERRORLEVEL% >> "%LOG%"
echo --- b) health.cs: anonymous type, #:property PublishAot=false >> "%LOG%"
dotnet publish health.cs >> "%LOG%" 2>&1
echo exit code: %ERRORLEVEL% >> "%LOG%"
echo --- c) health-aot.cs: record + JsonSerializerContext, native AOT >> "%LOG%"
dotnet publish health-aot.cs >> "%LOG%" 2>&1
echo exit code: %ERRORLEVEL% >> "%LOG%"
echo --- output folders (an artifacts folder next to the file): >> "%LOG%"
dir /b artifacts >> "%LOG%" 2>&1
for /d %%d in (artifacts\*) do (echo --- %%d & dir /b "%%d") >> "%LOG%" 2>&1
popd

call :h "14. dotnet pack check-stock.cs (PackAsTool is true by default)"
dotnet pack check-stock.cs -o "%WORK%\pack-demo" >> "%LOG%" 2>&1
echo exit code: %ERRORLEVEL% >> "%LOG%"
dir /b "%WORK%\pack-demo" >> "%LOG%" 2>&1

echo. >> "%LOG%"
echo Done, %TIME% >> "%LOG%"
echo Done. See verify.log
endlocal
goto :eof

:h
echo.>> "%LOG%"
echo ==================== %~1 >> "%LOG%"
goto :eof

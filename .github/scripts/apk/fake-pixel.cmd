@rem Runs fake-pixel.ps1 in place of pixel.exe; see that script.
@pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0fake-pixel.ps1" %*
@exit /b %ERRORLEVEL%

@echo off
chcp 65001 >nul
title Установка Super Folders
cd /d "%~dp0"

set "CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF_DIR=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

if not exist "%CSC%" (
    echo [Ошибка] Не найден встроенный компилятор Windows .NET Framework 4.
    pause
    exit /b 1
)

echo Выбери папку для установки Super Folders и нажми «Открыть»...
set "CHOSEN_DIR="
for /f "usebackq delims=" %%I in (`powershell -NoProfile -STA -Command "[Console]::OutputEncoding=[System.Text.Encoding]::UTF8; Add-Type -AssemblyName PresentationFramework; $d = New-Object Microsoft.Win32.OpenFileDialog; $d.Title = 'Выбери папку для установки Super Folders'; $d.ValidateNames = $false; $d.CheckFileExists = $false; $d.CheckPathExists = $true; $d.FileName = 'Super Folders'; if ($d.ShowDialog() -eq $true) { Write-Output ([System.IO.Path]::GetDirectoryName($d.FileName)) }"`) do set "CHOSEN_DIR=%%I"

if "%CHOSEN_DIR%"=="" (
    echo Установка отменена.
    timeout /t 2 >nul
    exit /b 0
)

for %%F in ("%CHOSEN_DIR%") do set "LEAF_NAME=%%~nxF"
if /i "%LEAF_NAME%"=="Super Folders" (
    set "INSTALL_DIR=%CHOSEN_DIR%"
) else (
    if "%CHOSEN_DIR:~-1%"=="\" (
        set "INSTALL_DIR=%CHOSEN_DIR%Super Folders"
    ) else (
        set "INSTALL_DIR=%CHOSEN_DIR%\Super Folders"
    )
)

echo [1/4] Создаю папку "%INSTALL_DIR%"...
if not exist "%INSTALL_DIR%" mkdir "%INSTALL_DIR%"

taskkill /f /im "Super Folders.exe" >nul 2>&1
taskkill /f /im "GlassFolders.exe" >nul 2>&1

copy /y "%~dp0Super Folders.ico" "%INSTALL_DIR%\Super Folders.ico" >nul

echo [2/4] Собираю Super Folders.exe...
"%CSC%" /nologo /target:winexe /utf8output /codepage:65001 /optimize+ ^
  /win32icon:"%~dp0Super Folders.ico" ^
  /out:"%INSTALL_DIR%\Super Folders.exe" ^
  /r:"%WPF_DIR%\PresentationCore.dll" ^
  /r:"%WPF_DIR%\PresentationFramework.dll" ^
  /r:"%WPF_DIR%\WindowsBase.dll" ^
  /r:"System.Xaml.dll" ^
  /r:"System.dll" ^
  /r:"System.Core.dll" ^
  /r:"System.Xml.dll" ^
  /r:"System.Drawing.dll" ^
  /r:"System.Windows.Forms.dll" ^
  "%~dp0Super Folders.cs"

if %errorlevel% neq 0 (
    echo.
    echo [Ошибка] Сборка не удалась. Сделай скриншот ошибки выше и пришли мне.
    pause
    exit /b 1
)

echo [3/4] Настраиваю пункт «Super Folder» в меню ПКМ рабочего стола...
reg delete "HKCU\Software\Classes\DesktopBackground\Shell\GlassFoldersNew" /f >nul 2>&1
reg delete "HKCU\Software\Classes\DesktopBackground\Shell\GlassFolders" /f >nul 2>&1
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "GlassFolders" /f >nul 2>&1
reg add "HKCU\Software\Classes\DesktopBackground\Shell\SuperFoldersNew" /ve /d "Super Folder" /f >nul
reg add "HKCU\Software\Classes\DesktopBackground\Shell\SuperFoldersNew" /v "Icon" /d "%INSTALL_DIR%\Super Folders.ico" /f >nul
reg add "HKCU\Software\Classes\DesktopBackground\Shell\SuperFoldersNew\command" /ve /d "\"%INSTALL_DIR%\Super Folders.exe\" --new-folder" /f >nul
reg add "HKCU\Software\Classes\Directory\shell\ConvertToSuperFolder" /ve /d "Превратить в Super Folder" /f >nul
reg add "HKCU\Software\Classes\Directory\shell\ConvertToSuperFolder" /v "Icon" /d "%INSTALL_DIR%\Super Folders.ico" /f >nul
reg add "HKCU\Software\Classes\Directory\shell\ConvertToSuperFolder\command" /ve /d "\"%INSTALL_DIR%\Super Folders.exe\" --convert-folder \"%%1\"" /f >nul

ie4uinit.exe -show >nul 2>&1

echo [4/4] Создаю скрипт полного самоудаления...
(
echo @echo off
echo chcp 65001 ^>nul
echo echo Останавливаю Super Folders и возвращаю все файлы обратно на рабочий стол...
echo taskkill /f /im "Super Folders.exe" ^>nul 2^>^&1
echo "%INSTALL_DIR%\Super Folders.exe" --restore-all
echo reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "Super Folders" /f ^>nul 2^>^&1
echo reg delete "HKCU\Software\Classes\DesktopBackground\Shell\SuperFoldersNew" /f ^>nul 2^>^&1
echo reg delete "HKCU\Software\Classes\DesktopBackground\Shell\GlassFoldersNew" /f ^>nul 2^>^&1
echo reg delete "HKCU\Software\Classes\DesktopBackground\Shell\GlassFolders" /f ^>nul 2^>^&1
echo reg delete "HKCU\Software\Classes\Directory\shell\ConvertToSuperFolder" /f ^>nul 2^>^&1
echo echo Удаляю папку "%INSTALL_DIR%"...
echo set "CLEANUP_SCRIPT=%%TEMP%%\SuperFoldersCleanup_%%RANDOM%%.cmd"
echo ^(
echo @echo off
echo cd /d "%%TEMP%%"
echo for /L %%%%i in ^(1,1,6^) do ^(
echo   timeout /t 1 /nobreak ^>nul
echo   if exist "%INSTALL_DIR%" rmdir /s /q "%INSTALL_DIR%" ^>nul 2^>^&1
echo   if not exist "%INSTALL_DIR%" goto :done_cleanup
echo ^)
echo :done_cleanup
echo del "%%~f0" ^>nul 2^>^&1
echo ^) ^> "%%CLEANUP_SCRIPT%%"
echo cd /d "%%TEMP%%"
echo start "" /b "%%ComSpec%%" /c ""%%CLEANUP_SCRIPT%%""
echo exit /b 0
) > "%INSTALL_DIR%\Удалить Super Folders.bat"

echo.
echo [Готово!] Приложение установлено в: "%INSTALL_DIR%\Super Folders.exe"
echo Теперь можешь удалить папку с установщиком и запустить Super Folders.exe вручную.

timeout /t 3 >nul
exit /b 0

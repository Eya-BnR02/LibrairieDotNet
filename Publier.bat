@echo off
setlocal
cd /d "%~dp0"
title Librairie - Publication

where dotnet >nul 2>nul
if errorlevel 1 (
  echo [ERREUR] SDK .NET introuvable. Installez le SDK .NET : https://dotnet.microsoft.com/download
  pause
  exit /b 1
)

echo [1/4] Restauration des outils et des paquets...
dotnet tool restore
if errorlevel 1 (
  echo [ERREUR] Restauration de l'outil dotnet-ef impossible.
  pause
  exit /b 1
)
dotnet restore Librairie.sln
if errorlevel 1 (
  echo [ERREUR] Restauration des paquets NuGet impossible.
  pause
  exit /b 1
)

if not exist "src\Librairie.Infrastructure\Data\Migrations\*.cs" (
  echo [2/4] Creation de la migration initiale...
  dotnet ef migrations add InitialCreate -p src\Librairie.Infrastructure -s src\Librairie.Web -o Data/Migrations
  if errorlevel 1 (
    echo [ERREUR] Creation de la migration impossible.
    pause
    exit /b 1
  )
)

if exist Publie rmdir /s /q Publie

echo [3/4] Compilation en Release...
dotnet publish src\Librairie.Web -c Release -o Publie
if errorlevel 1 (
  echo [ERREUR] La publication a echoue.
  pause
  exit /b 1
)

> Publie\Demarrer.bat echo @echo off
>> Publie\Demarrer.bat echo cd /d "%%~dp0"
>> Publie\Demarrer.bat echo set ASPNETCORE_ENVIRONMENT=Development
>> Publie\Demarrer.bat echo set ASPNETCORE_URLS=http://localhost:5080
>> Publie\Demarrer.bat echo echo Librairie sur http://localhost:5080  -  admin@librairie.local / Admin@12345
>> Publie\Demarrer.bat echo start "" http://localhost:5080
>> Publie\Demarrer.bat echo Librairie.Web.exe
>> Publie\Demarrer.bat echo pause

echo.
echo ==============================================================
echo  [4/4] Dossier executable cree : Publie\
echo  Double-cliquez sur Publie\Demarrer.bat pour lancer le site.
echo ==============================================================
pause

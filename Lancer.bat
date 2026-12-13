@echo off
setlocal
cd /d "%~dp0"
title Librairie - Lancement

where dotnet >nul 2>nul
if errorlevel 1 (
  echo [ERREUR] SDK .NET introuvable. Installez le SDK .NET : https://dotnet.microsoft.com/download
  pause
  exit /b 1
)

echo.
echo [1/4] Restauration des outils et des paquets...
dotnet tool restore
if errorlevel 1 (
  echo [ERREUR] Restauration de l'outil dotnet-ef impossible ^(connexion internet ?^).
  pause
  exit /b 1
)
dotnet restore Librairie.sln
if errorlevel 1 (
  echo [ERREUR] Restauration des paquets NuGet impossible ^(connexion internet ?^).
  pause
  exit /b 1
)

echo.
echo [2/4] Compilation...
dotnet build Librairie.sln --no-restore
if errorlevel 1 (
  echo.
  echo [ERREUR] La compilation a echoue. Copiez les lignes "error" ci-dessus.
  pause
  exit /b 1
)

if not exist "src\Librairie.Infrastructure\Data\Migrations\*.cs" (
  echo.
  echo [3/4] Creation de la migration initiale ^(une seule fois^)...
  dotnet ef migrations add InitialCreate -p src\Librairie.Infrastructure -s src\Librairie.Web -o Data/Migrations --no-build
  if errorlevel 1 (
    echo [ERREUR] Creation de la migration impossible. Voir le message ci-dessus.
    pause
    exit /b 1
  )
)

dotnet dev-certs https >nul 2>nul

echo.
echo ==============================================================
echo  [4/4] Librairie demarre sur https://localhost:7080
echo  Compte admin : admin@librairie.local  /  Admin@12345
echo  Les e-mails et SMS ^(liens, codes^) s'affichent dans cette fenetre.
echo  Ctrl+C pour arreter le site.
echo ==============================================================
echo.

dotnet run --project src\Librairie.Web --launch-profile https
pause

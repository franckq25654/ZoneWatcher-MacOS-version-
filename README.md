# ZoneWatcher

Capture automatiquement une zone de l’écran lorsqu’un changement visuel est détecté.

## Fonctionnalités
- Sélection d’une zone personnalisée
- Détection de changement avec tolérance réglable
- Sauvegarde automatique des captures
- Envoi des captures par email (SMTP configuré)
- Mode veille désactivé pendant l’enregistrement

## Développeur
**Franck Rebato**

Licence : MIT  
Plateforme : Windows 10/11 (x64)  
Langage : C# / WPF

## Prérequis

```
dotnet --version
dotnet new install Avalonia.Templates
```

## Build & Run

```
dotnet restore
dotnet build
dotnet run
dotnet publish -c Release -r osx-arm64 --self-contained true
```

## Générer le binaire

```
cd bin/Release/net8.0/osx-arm64/publish
chmod +x ZoneWatcher
./ZoneWatcher
```

## Générer le .app

```
mkdir -p ZoneWatcher.app/Contents/MacOS
```
```
cp ZoneWatcher ZoneWatcher.app/Contents/MacOS/
```
```
echo -e '<?xml version="1.0" encoding="UTF-8"?>\n<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">\n<plist version="1.0"><dict>\n<key>CFBundleName</key><string>ZoneWatcher</string>\n<key>CFBundleExecutable</key><string>ZoneWatcher</string>\n<key>CFBundleIdentifier</key><string>fr.rebato.zonewatcher</string>\n<key>CFBundleVersion</key><string>1.0</string>\n<key>CFBundlePackageType</key><string>APPL</string>\n</dict></plist>' > ZoneWatcher.app/Contents/Info.plist
```

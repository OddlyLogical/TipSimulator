# Tip Simulator for Android

A playful tipping-terminal simulator built with C# and .NET MAUI. No real payments are processed.

## Download and install

Download **TipSimulator.apk** from [the latest release](https://github.com/OddlyLogical/TipSimulator/releases/latest), or from [Android/TipSimulator.apk](Android/TipSimulator.apk).

The APK targets **Android arm64**, including the Pixel 7a. Copy it to your phone and open it to install, or enable USB debugging and run:

```powershell
adb install -r TipSimulator.apk
```

The included APK is signed with a development key for local installation. Signing keys are not included. A build signed with a different key cannot update the installed app directly; export your history before uninstalling.

## Features

- White terminal screen with blue 15%, 20%, 25%, Custom tip, and No tip controls.
- Optional bill amount, custom percentages and dollar amounts, decimal calculations, and haptic feedback.
- Centered **Thanks!** popup and optional confirmation sound after a tip is saved.
- Optional **A picture for fun?** prompt. The camera opens only after agreement and permission; cancelling leaves the tip intact. Photos appear in the tip's History details.
- Local history with city/state/date filters, sorting, details, map links, and JSON export.
- Statistics and Hall of Fame calculated from saved records, with sample counts for location rankings.
- **History → Clear log** deletes records and their in-app photos after confirmation.
- History, Statistics, and Settings controls appear in portrait and hide in landscape.

## Privacy and storage

History and preferences are stored in `tips.json` and `settings.json` in the app's private data directory. Photos are stored alongside them in a private `photos` folder. No records or photos are uploaded automatically. Android cloud backup is disabled.

Location defaults off. Enable **Settings → Record location with tips**, save, and accept the disclosure to request location during explicit tip actions. Denied permission, disabled GPS, offline use, and timeouts do not prevent saving. Reverse geocoding may use the device's online provider. External maps receive coordinates only when you choose to open a map.

JSON export includes any recorded coordinates and photo filenames, but not photo image bytes. Uninstalling the app removes its private data.

## Build

Open `TipSimulator.slnx` in Visual Studio with .NET 10 and .NET MAUI Android tooling. The tested setup uses .NET SDK 10.0.403, MAUI 10.0.110, and Android workload 36.1.118.

```powershell
dotnet build TipSimulator/TipSimulator.csproj -f net10.0-android
dotnet run --project TipSimulator.Tests
dotnet publish TipSimulator/TipSimulator.csproj -f net10.0-android -c Release -r android-arm64 -p:AndroidPackageFormats=apk -p:EmbedAssembliesIntoApk=true
```

`Directory.Build.props` redirects generated files to a local D: build folder when that folder exists; other machines use normal `bin` and `obj` folders.

## Project layout and verification

- `TipSimulator`: MAUI Android app, XAML pages, MVVM view models, location/camera/audio services.
- `TipSimulator.Core`: records, decimal calculations, JSON persistence, location policy, and statistics.
- `TipSimulator.Tests`: dependency-free console test runner; **34 checks passed**, including concurrency, corrupt-file recovery, photo associations, photo cleanup, location failures, and statistics. It exits with an error if a check fails.
- `Android`: signed APK and SHA-256 checksum.

The release build was installed and launched on a Pixel 7a. The centered popup, portrait/landscape navigation, GPS recording, and supplied MP3 playback were exercised on the device. Full emulator and camera permission/cancellation/capture testing remain to be completed.

## Sound asset

`TipSimulator/Resources/Raw/Apple Pay Success Sound Effect.mp3` is the supplied sound asset. It is packaged unchanged as `payment_confirmation.mp3`. **Settings → Sound effects** controls playback, which uses the current Android media volume and audio output.

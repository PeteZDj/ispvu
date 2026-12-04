<div align="center">

# ISPvu

### Know the connection you actually get.

Private, independent internet-performance monitoring for Windows, macOS, Linux and the web.

[Download ISPvu for Android](https://afrosoftware.com/downloads/android/com.afrosoftware.ispvu/1/ISPvu-1.0.0.apk) · [AfroSoftware Android store](https://afrosoftware.com/downloads/android/AfroSoftware.apk)

The Android app measures download, upload, latency and jitter against the ISPvu speed service. It keeps the most recent 20 results on your phone and can share a measurement. Build the [Android project](android) with JDK 17 and Android SDK 36 using `gradlew assembleRelease`.

[Website](https://ispvu.afrosoftware.com) · [Installers and updates](https://github.com/PeteZDj/ispvu/releases/latest) · [Methodology](docs/MEASUREMENT-METHODOLOGY.md) · [IIS deployment](docs/DEPLOY-IIS.md)

<img src="docs/screenshots/android-test.png" alt="ISPvu on Android showing download, upload, latency and jitter after a connection test" width="280">

</div>

![ISPvu website](docs/screenshots/web-home.png)

ISPvu periodically measures connection quality, keeps a tamper-evident local history, compares observations with the plan you pay for, and exports evidence you can share. It reports what a device observed without pretending to know why a connection was slow.

## Product screenshots

### Cross-platform desktop dashboard

![ISPvu desktop dashboard showing a real measurement](docs/screenshots/desktop-dashboard.png)

### Browser speed test

![ISPvu browser speed test](docs/screenshots/web-test.png)

### Responsive mobile website

<img src="docs/screenshots/web-mobile.png" alt="ISPvu mobile website" width="390" />

## What works today

- Real download, upload, latency and jitter measurements
- Scheduled checks in a separate .NET background agent
- System-tray controls to run a test, choose a 15-minute to 6-hour schedule, pause automatic checks, restore the dashboard or exit
- Minimize-to-tray, close-to-tray and single-instance desktop behavior
- Windows, macOS and Linux desktop UI powered by Avalonia
- Local SQLite history with a SHA-256 hash chain
- Plan-delivery and sampled-availability calculations
- Reachability checks for Google, YouTube, Netflix, Microsoft and Amazon
- Modern browser speed test with device-local history
- CSV evidence export
- Static Next.js website served by the ASP.NET Core API
- One-package IIS deployment
- Automated cross-platform release archives

Major platforms are used for reachability and response-time checks only. Throughput measurements use Cloudflare's published speed-test endpoints or the ISPvu server endpoints.

## Architecture

```text
src/Ispvu.Core      measurement models, statistics and test engine
src/Ispvu.Agent     local scheduler, SQLite history and localhost API
src/Ispvu.Desktop   Avalonia cross-platform desktop experience
src/Ispvu.Api       public speed-test endpoints and production web host
web/                Next.js/React website and browser test
tests/              calculation and domain tests
deploy/             background-monitor and IIS deployment assets
```

The desktop application talks only to `127.0.0.1:5137`. The local agent protects its API with a random 256-bit token stored in the current user's application-data directory.

## Run locally

Requirements: .NET 10 SDK and Node.js 22 or newer.

```powershell
dotnet run --project src/Ispvu.Agent
dotnet run --project src/Ispvu.Desktop
dotnet run --project src/Ispvu.Api --urls http://127.0.0.1:5074
```

In another terminal:

```powershell
cd web
npm install
npm run dev -- --webpack
```

Open `http://localhost:3000`.

## Build and test

```powershell
dotnet test ISPvu.slnx -c Release
cd web
npm ci
npm run build
```

Install the packaged desktop app for automatic update downloads at startup and every four hours. Downloaded updates apply the next time you launch ISPvu. The tray menu opens the dashboard and checks for updates. Windows Setup includes the local monitor and the .NET runtime.

To build an update-enabled package on its native platform, install vpk 1.2.161 and run scripts/package-updates.ps1 with the target RID.

Create standalone archives for every desktop platform:

```powershell
./scripts/build-release.ps1 -Version 0.2.0
```

Archives are written to `artifacts/releases` and are uploaded automatically by the release workflow when a `v*` tag is pushed.

## Deploy to Windows IIS

ISPvu's web build is exported as static files and bundled into the ASP.NET Core API, so production requires one IIS application and no Node.js process.

```powershell
./scripts/publish-iis.ps1
```

Deploy the generated `artifacts/iis` folder as the IIS site for `ispvu.afrosoftware.com`. See the complete [IIS deployment guide](docs/DEPLOY-IIS.md).

## Data and privacy

Desktop history stays in the local application-data folder by default. Browser-test history stays in that browser. ISPvu does not include advertising trackers and does not require an account for local monitoring.

An uptime percentage is based on scheduled samples; it is not a claim that every second between samples was available. VPNs, Wi-Fi quality, device load, endpoint load and other conditions can affect a result.

## Status

This repository contains the first public MVP. The core monitor, desktop UI, tray scheduling, web test, exports and deployment pipeline are working. Planned work includes signed installers, PDF reports, optional encrypted synchronization and regulator-specific report templates.

## License

MIT © 2026 PeteZDj / Afrosoftware.

## AfroSoftware Suite for Windows

Install ISPvu or locate an existing Windows installation in [AfroSoftware Suite](https://github.com/PeteZDj/afrosoftware-suite). The installed ISPvu app checks its Windows release channel from the notification area.

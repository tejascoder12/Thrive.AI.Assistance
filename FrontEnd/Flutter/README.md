# AI Assistant — Flutter client

Mobile + Desktop + Web frontend for the ASP.NET Core backend at `../AIAssistant`.
Single Dart codebase targeting **Android, Windows, and Web** out of the box.

## Stack

- **Flutter** (Dart 3.3+)
- **Riverpod** — state management
- **go_router** — routing with auth-guarded shell
- **Dio** — HTTP with JWT bearer interceptor + automatic refresh-token rotation
- **fl_chart** — bar / line / pie charts
- **flutter_secure_storage** + **shared_preferences** — token storage (secure on
  mobile/desktop, sp on web)

## Project layout

```
lib/
├── main.dart                 # entrypoint, wraps app in ProviderScope
├── app/
│   ├── app.dart              # MaterialApp.router + bootstrap of auth state
│   ├── router.dart           # go_router config with auth-redirect
│   ├── shell.dart            # bottom-nav (mobile) / side-rail (desktop)
│   └── theme.dart            # M3 light + dark themes
├── core/
│   ├── api/                  # Dio client + refresh interceptor + ApiException
│   ├── constants/            # AppConstants (API URL, poll interval, keys)
│   ├── storage/              # cross-platform TokenStorage
│   └── providers.dart        # central Riverpod providers (repos, api, storage)
└── features/
    ├── auth/                 # login, register, AuthController
    ├── dashboard/            # composite screen with charts + auto-poll
    ├── activity/             # daily + weekly + create form + bar chart
    ├── study/                # sessions + analytics + line chart + add form
    ├── health/               # runs + sleeps + summary + log form
    ├── food/                 # logs + nutrition pie + log form
    └── reminder/             # pending + all tabs + create / toggle / delete
```

Each feature follows the same shape: `data/models/`, `data/repositories/`,
`providers/`, `screens/`, optional `widgets/`.

## Bootstrap (one-time)

The lib/ folder is complete, but the platform runners (`android/`, `windows/`,
`web/`) and `pubspec.lock` aren't generated yet — they come from
`flutter create`. Run these from `G:\PROJECT\BE\FE` once Flutter is installed:

```powershell
# 1. Generate platform runners without touching lib/ or pubspec.yaml
flutter create . --platforms=android,windows,web --project-name ai_assistant

# 2. Fetch packages
flutter pub get

# 3. Enable desktop + web targets if not already enabled
flutter config --enable-windows-desktop --enable-web

# 4. Verify everything looks good
flutter doctor
```

## Running

The backend must be running on `http://localhost:5059`. From `G:\PROJECT\BE\AIAssistant`:

```powershell
dotnet run --project AIAssistant.API
```

Then run the client per platform:

```powershell
# Chrome (web) — easiest first test
flutter run -d chrome

# Windows desktop
flutter run -d windows

# Android emulator or attached device
flutter run -d emulator-5554
# Android emulator hits the host via 10.0.2.2 by default — already wired in
# lib/core/constants/app_constants.dart.
```

### Quick start on this machine (PowerShell)

Flutter SDK is installed at `G:\flutter`. If `flutter` isn't on your PATH yet,
either add `G:\flutter\bin` to PATH **or** use the full path shown below.

From `G:\PROJECT\BE\FE` (the folder with `pubspec.yaml`):

```powershell
# 1. Fetch packages (first run / after pubspec changes)
G:\flutter\bin\flutter.bat pub get

# 2. List devices to confirm Chrome / Windows / Edge are detected
G:\flutter\bin\flutter.bat devices

# 3. Run on Chrome in debug mode (UI check, fastest)
G:\flutter\bin\flutter.bat run -d chrome --web-port=8080

# Alternatives:
G:\flutter\bin\flutter.bat run -d windows   # native desktop
G:\flutter\bin\flutter.bat run -d edge      # Microsoft Edge
```

While the app is running, in the same terminal:
- `r` — hot reload
- `R` — hot restart
- `q` — quit

To point at a different backend host:

```powershell
flutter run -d chrome --dart-define=API_BASE_URL=http://192.168.1.50:5059
```

## What works end-to-end

- Register / login → JWT stored securely → bootstrap on app start
- 401 → automatic refresh-token rotation, retries the failed request
  transparently. If refresh also fails, the user is logged out.
- **Dashboard** — productivity gauge, stat cards, AI insights, upcoming
  reminders, auto-refreshes every 30s
- **Activity** — weekly bar chart, today's list, create form
- **Study** — analytics, last-7-days line chart, by-subject breakdown,
  recommendation banner, add session form
- **Health** — Run + Sleep tabs, 7-day summary cards, recommendation banner,
  per-tab log form (segmented control)
- **Food** — calorie pie chart, recent logs, recommendation banner,
  log form with auto calorie/junk detection
- **Reminder** — Pending + All tabs, create / mark-done / delete, overdue
  highlighting

## Real-time data

The Dashboard polls `/api/dashboard` every 30s (configurable at
`AppConstants.dashboardPollInterval`). Other screens use pull-to-refresh and
invalidate their Riverpod providers when forms save.

If you want push-style updates instead, the natural next step is wiring
SignalR on the backend and `signalr_netcore` on the client — out of scope for
this iteration.

## What's *not* here

- Firebase / FCM push notifications — needs a real Firebase project +
  `google-services.json`. Reminders show locally via the API instead.
- iOS — needs a Mac to build.
- Background tracker (the Windows service that auto-logs app usage) — that's a
  separate native project, not Flutter.

## Common issues

- **"Cannot reach server"** on Android: the emulator can't see `localhost` —
  use `10.0.2.2` (already the default in `app_constants.dart`). Physical
  device: use your machine's LAN IP and pass it via `--dart-define`.
- **CORS** on web: backend already enables a permissive CORS policy in
  `Program.cs` — no extra config needed.
- **HTTPS** on web with self-signed cert: skip HTTPS, hit `http://localhost:5059`
  directly. The backend exposes both.

# 🌱 AgroGuard

> Smart greenhouse monitoring and control that **predicts overheating 2 hours before it happens**.

**Group:** SW 1-24 · Team OnePlus · TOO "Apec PetroTechnical Higher College" (Atyrau)  
**Team:** Artur Kurmashev · Maxim Li · Nurdaulet Zhumabay · Ilnur Garifov  
**Repository:** https://github.com/ArtD1808/AgroGuard  
**Figma Prototype:** https://www.figma.com/design/9NNmGFH6OFR9xb7BcEw9Jh/AgroGuard-%E2%80%94-Interactive-UI-Prototype--Maxim-n-Ilnur-?t=3QxbebN2A01O0MHn-0  
**Current stage:** Week 5, Automation, Alerts, History, Settings and Recovery (M4–M8)

---

## 📖 About

AgroGuard helps commercial greenhouse farmers to monitor and control the microclimate of all their greenhouses remotely and to prevent crop-destroying overheating 2 hours before it happens.

Most greenhouse apps are **reactive** - they raise an alarm when it is already too hot. AgroGuard is **preventive**:
its signature feature **Heat Guard** runs OLS linear regression `T(t) = a + b*t` over a 2-hour temperature window every 5 minutes (`R^2 >= 0.6`), calculates `ETA = (T_max - T_now) / b`, and opens ventilation *before* the crop is damaged. Ready-made **Crop Profiles** (Tomatoes, Cucumbers, Strawberries, Greens) + **Learning mode** (`T_max - 2 C`) solve the cold-start problem from minute one.

### Key Documents
- 📄 [Project Charter (Week 1)](docs/PROJECT_CHARTER.md)
- 📘 [Week 2 Design Summary PDF](docs/AgroGuard_Week2_Design.pdf)
- 📱 [Interactive Clickable Prototype (390x844, Russian UI)](prototype/index.html)
- 🎨 [Brand Guide & Logo](docs/design/BRAND_GUIDE.md)
- 🗺️ [Navigation Flow & Figma Guide](docs/design/FIGMA_FLOW.md)
- 🏗️ [System Architecture & Stack Justification](docs/design/ARCHITECTURE.md)
- 🔌 [REST API Contract (M1-M8 + Heat Guard)](docs/design/API_CONTRACT.md)
- 🗄️ [PostgreSQL Database Schema & SQL Demo Queries](docs/design/DATABASE_SCHEMA.md)
- 🎤 [Week 2 Defense Guide & Q&A](docs/design/DEFENSE_GUIDE.md)

---

## 🛠️ Tech Stack

| Layer | Technology |
|---|---|
| **Mobile frontend** | .NET MAUI (C#, XAML, MVVM, Android) |
| **Backend API** | FastAPI (Python 3.12), Pydantic v2, SQLAlchemy 2.0 (async) |
| **Database** | PostgreSQL 16 (no external simulator; SQL testing via `psql` / `DBeaver`) |
| **Security** | JWT + bcrypt (strict `owner_id` isolation) |
| **Analytics** | Linear regression (least squares) - Heat Guard |
| **Collaboration** | Git + GitHub (feature branches, pull requests) |

---

## ✨ Key Features

| Feature | Description |
|---|---|
| 🔥 **Heat Guard** | 2-hour overheating forecast (linear regression, `R^2 >= 0.6`) + preventive ventilation |
| 🌿 **Crop Profiles** | One-tap optimal thresholds for Tomatoes, Cucumbers, Strawberries, Greens + Learning mode |
| 📊 **Multi-greenhouse dashboard** | 3 greenhouses of Serik, 5-sec status banner, 4 live parameters |
| 🔔 **Smart alerts & offline resilience** | Actionable alerts (tap -> Devices) + M8 offline banner without crashing |

---

## 🧩 Required Modules (M1-M8)

| # | Module |
|---|---|
| **M1** | Authentication (`JWT + bcrypt`, `owner_id` isolation) |
| **M2** | Dashboard (4 parameters, 3 greenhouses, update timestamp) |
| **M3** | Remote Control (4 devices: irrigation, ventilation, lamps, heating) |
| **M4** | Operating Modes (Auto / Manual) |
| **M5** | Notifications (Warning / Critical alerts) |
| **M6** | History and Charts (8+ days seeded history, 2 charts, Day/Week/Month) |
| **M7** | Settings (Crop Profiles, thresholds, schedules, C/F, RU/KZ, validation) |
| **M8** | Failure Handling (Offline banner, locked commands, auto-recovery) |

**Chosen Track: Agro-intelligence** - crop knowledge + predictive analytics on top of the required modules.

---

## 👥 Team & Roles

| Member | Role | Week 2 Design Ownership | Core Modules |
|---|---|---|---|
| **Artur Kurmashev** | Team Lead · Backend Developer | Architecture diagram, API Contract, Stack justification, PDF, README | M1 (backend), Heat Guard engine |
| **Maxim Li** | Mobile Developer (.NET MAUI) | Navigation flow, Figma guide, Prototype shell & screens 01, 02, 03, 05 | M1 (UI), M2, M3, M8 |
| **Nurdaulet Zhumabay** | Database & Automation Engineer | PostgreSQL ER diagram (9 tables), DB Schema & SQL demo queries | M4, M5, Crop Profiles data |
| **Ilnur Garifov** | UI/UX Designer · QA · Docs | Original logo, Brand Guide, Defense Guide, screens 04, 06, 07, 08 | M6, M7 |

---

## 📂 Repository Structure

```text
AgroGuard/
├── backend/
│   ├── app/
│   │   ├── main.py
│   │   ├── config.py
│   │   ├── database.py
│   │   ├── models.py
│   │   ├── schemas.py
│   │   ├── routers/
│   │   │   ├── health.py
│   │   │   ├── greenhouses.py
│   │   │   └── crop_profiles.py
│   │   └── services/
│   │       └── heat_guard.py
│   ├── .env.example
│   └── requirements.txt
├── database/
│   ├── schema.sql
│   ├── seed.sql
│   └── demo_queries.sql
├── mobile/
│   ├── AgroGuard.Mobile.csproj
│   ├── MauiProgram.cs
│   ├── App.xaml / App.xaml.cs
│   ├── AppShell.xaml / AppShell.xaml.cs
│   ├── Models/
│   │   └── ApiDtos.cs
│   ├── Services/
│   │   ├── ApiClient.cs
│   │   └── AppState.cs
│   ├── Drawables/
│   │   ├── HeatGuardChartDrawable.cs
│   │   └── HistoryChartDrawable.cs
│   ├── ViewModels/
│   │   ├── BaseViewModel.cs
│   │   ├── LoginViewModel.cs
│   │   ├── DashboardViewModel.cs
│   │   ├── OfflineViewModel.cs
│   │   ├── DevicesViewModel.cs
│   │   ├── HeatGuardViewModel.cs
│   │   ├── AlertsViewModel.cs
│   │   ├── HistoryViewModel.cs
│   │   └── SettingsViewModel.cs
│   ├── Views/
│   │   ├── LoginPage.xaml
│   │   ├── DashboardPage.xaml
│   │   ├── OfflinePage.xaml
│   │   ├── DevicesPage.xaml
│   │   ├── HeatGuardPage.xaml
│   │   ├── AlertsPage.xaml
│   │   ├── HistoryPage.xaml
│   │   └── SettingsPage.xaml
│   ├── Platforms/Android/
│   └── Resources/
├── docs/
│   ├── PROJECT_CHARTER.md
│   ├── AgroGuard_Week2_Design.pdf
│   └── design/
│       ├── BRAND_GUIDE.md
│       ├── FIGMA_FLOW.md
│       ├── ARCHITECTURE.md
│       ├── API_CONTRACT.md
│       ├── DATABASE_SCHEMA.md
│       ├── DEFENSE_GUIDE.md
│       └── assets/
│           ├── logo.svg
│           ├── logo_mark.svg
│           ├── architecture.svg / architecture.png
│           ├── er_diagram.svg / er_diagram.png
│           └── navigation_flow.svg / navigation_flow.png
├── prototype/
│   ├── index.html
│   └── screens/
│       ├── 01_login.html
│       ├── 02_dashboard.html
│       ├── 03_dashboard_offline.html
│       ├── 04_heat_guard.html
│       ├── 05_devices_modes.html
│       ├── 06_alerts.html
│       ├── 07_history_charts.html
│       └── 08_settings_profiles.html
├── .gitignore
└── README.md
```

---

## Week 5 setup

The Android app uses .NET 10 MAUI. The API uses FastAPI and PostgreSQL.
The classroom demo uses test readings and simulated devices. No hardware is required.

1. Use a PostgreSQL database and an account with permission to create a schema.
2. Create a Python virtual environment in backend/.venv, install backend/requirements.txt
   and configure backend/.env from .env.example. Use a private JWT secret.
3. From backend run `python week5_demo.py`. On Windows, Start-Week5.cmd
   uses the existing virtual environment. It creates a separate schema named
   week5 on the first run. Leave the server running. The console shows a
   temporary password for serik.abenov and aidar.nurgaliyev.
4. Install the signed APK. Use http://10.0.2.2:8055 on an Android emulator
   with host loopback forwarding. For USB, run `adb reverse tcp:8055 tcp:8055`
   and select http://127.0.0.1:8055. The demo binds to localhost by default.
5. Run database/week5_demo.sql one statement at a time in DBeaver.
   Keep auto-commit enabled. The SQL uses the week5 schema explicitly.
   The first statement resets demo settings and adds a normal reading.
   Switch to Auto in the app before statement 1.

For an existing Week 4 database outside the demo, apply database/week5.sql
once to the intended schema before running the regular API on port 8055.
Do not run schema.sql or seed.sql against a populated database. They reset tables.

### Behavior

* The FastAPI lifespan task checks each greenhouse every two seconds.
  Greenhouse row locks serialize automatic decisions with manual commands.
  The greenhouse row is the source of truth for settings. The older
  automation_rules rows are seed examples and do not drive the worker.
* Irrigation stops at the threshold or timer. After expiry, the automatic
  cycle waits for recovery before rearming. Leaving Auto keeps device states
  under manual control and preserves the irrigation safety timer.
* Temperature, soil, air humidity and light violations create in-app alerts.
  Recovery closes alerts. The owner can tap through to device controls.
* History uses stored readings relative to the newest timestamp. Settings
  use Celsius, a local UTC+5 lighting schedule and a display unit per account.
* The client checks for changes every three seconds. The HTTP timeout is
  five seconds. The dashboard distinguishes cached data from live results.

### Checks and packaging

From backend, install httpx and run `python check_week5.py` against a development
database. The test creates a unique schema and removes only that schema.
From the repository root, run

```powershell
dotnet publish mobile/AgroGuard.Mobile.csproj -c Release -f net10.0-android -p:AndroidPackageFormats=apk -p:RunAOTCompilation=false -p:PublishTrimmed=false
```

Use the signed APK under mobile/bin/Release/net10.0-android/publish.
This classroom build uses HTTP and local signing. Keep it on a trusted test setup.

## 🗓️ Progress

| Stage | Status | Tag |
|---|---|---|
| Week 1 - Idea and Team | ✅ Done | `v0.1-week1` |
| Week 2 - Design & Architecture | ✅ Done | `v0.2-week2` |
| Week 3 - App Skeleton & Data | ✅ Ready for Review | `v0.3-week3` |
| Week 4 - Login, Dashboard, Control | Implemented | M1–M3 |
| Week 5 - Automation and recovery | Local build | M4–M8 |

---

*Educational project - Group SW 1-24, Atyrau 2026.*

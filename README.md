<div align="center">

# 🌱 Thrive.AI

### *Your AI coach for study, fitness, food, sleep & goals — just talk to it.*

**Log your day in plain English, get a personalized daily routine, track calories in vs. burned with real MET science, and stay consistent with streaks and smart nudges.**

![.NET](https://img.shields.io/badge/Backend-.NET%208-512BD4?logo=dotnet&logoColor=white)
![Flutter](https://img.shields.io/badge/Frontend-Flutter-02569B?logo=flutter&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/DB-PostgreSQL-4169E1?logo=postgresql&logoColor=white)
![Groq](https://img.shields.io/badge/AI-Groq%20LLaMA%203.3%2070B-F55036)
![Firebase](https://img.shields.io/badge/Push-Firebase%20FCM-FFCA28?logo=firebase&logoColor=black)
![Platform](https://img.shields.io/badge/Platform-Android%20%7C%20Windows%20%7C%20Web-success)

📲 **[Download the APK](releases/AI-Assistant-v2.0.apk)** and try it.

</div>

---

## ✨ Why Thrive.AI

Most trackers make *you* do the work — open the app, tap through menus, fill forms. Thrive.AI flips it:

> **You:** *"I ran 8k this morning and had chicken biryani for lunch"*
> **Thrive.AI:** *Logged both! That's ~740 kcal burned and 490 consumed — nice deficit. You're 2 days into your workout streak 🔥*

> **You:** *"I want to burn fat and gain muscle, I'm 75kg and 5'11". Suggest a daily routine."*
> **Thrive.AI:** *Builds a full time-blocked plan — and automatically schedules push reminders for each item (workout, meals, water, sleep) that fire at the right time, every day.*

No forms. No menus. Just talk.

---

## 🚀 Features

| | Feature | What it does |
|---|---|---|
| 🤖 | **Natural-language logging** | "ate 2 rotis and dal", "slept 7 hours", "ran 5km" → auto-parsed and saved |
| 📅 | **AI Daily Routine Planner** | Describe a goal → AI generates a schedule **and** creates daily reminders |
| 🔥 | **Real calorie science** | Burn = **MET × your body weight**; food = **1,094-item macro database** (cal/protein/carbs/fat/fiber) |
| 🎯 | **Goals** | study, run, walk, exercise, sleep, water, calories, **weight** — live progress bars |
| 🏆 | **Streaks & achievements** | 5 streak types, badges, XP + levels — rewards consistency over perfection |
| 📊 | **Analytics dashboard** | Consumed vs burned, weight/water/activity trends, Today/Week/Month/Year filters, interactive charts |
| 🔔 | **Smart nudges** | Time-aware water/run/meal/sleep reminders with AI-personalized copy + deep-links |
| 👤 | **Profile** | Weight/height/age/gender → BMI + BMR (Mifflin-St Jeor), captured at sign-up |
| 📈 | **Weekly AI report** | Charts + an AI-written analysis of your week + tips for the next one |

---

## 🧩 How the AI works

A **hybrid intent engine** — fast, smart, and degrades gracefully.

```
Your message ──▶ Fast Parser (regex, instant, common "log X")
                     └─(question / ambiguous)─▶ AI Router
                                                  ├─ Groq · LLaMA 3.3 70B  (primary)
                                                  └─ Ollama (local fallback)
             ──▶ JSON { intent, data, reply }  ──▶ dispatch to service ──▶ saved
   intents: log_study/run/sleep/food/activity · create/complete_reminder
            · set_goal · set_profile · plan_routine · query
```

Every reply is **grounded in your real data** (stats, goals, profile) and your **local time of day**. Nutrition is **DB-first** (the food database wins over LLM guesses); the assistant asks for missing profile info **once** and never again.

---

## 🏗️ Architecture

```
AIAssistant/                     ← repository root
├── AIAssistant.API/             ← ASP.NET Core Web API (controllers, middleware, JWT, DI)
├── AIAssistant.BAL/             ← Business logic: services, AI providers, background jobs
├── AIAssistant.DAL/             ← EF Core: entities, DbContext, migrations, food seeder
├── FrontEnd/Flutter/            ← Flutter app (Riverpod · go_router · Dio · fl_chart · FCM)
├── tools/FoodImport/            ← CLI to bulk-import a food-nutrition CSV
└── releases/                    ← Installable APK
```

Clean **3-layer backend** (API → Business → Data) + a **feature-first Flutter app**. Three background jobs keep working while you're away: reminder delivery (30s), smart nudges (5m), and weekly report + routine scheduling (30m). All timezone-aware — timestamps stored in UTC, shown in your local time.

### Tech stack
| Layer | Technology |
|---|---|
| **Backend** | .NET 8, ASP.NET Core, EF Core, JWT (roles), hosted background services |
| **Database** | PostgreSQL (Neon serverless) |
| **AI** | Groq `llama-3.3-70b-versatile` (primary) · Ollama (local fallback) |
| **Push** | Firebase Cloud Messaging (HTTP v1, service-account signed) |
| **Frontend** | Flutter 3, Riverpod, go_router, Dio, fl_chart, flutter_markdown |

---

## 📲 Try it now (APK)

1. Download **[`releases/AI-Assistant-v2.0.apk`](releases/AI-Assistant-v2.0.apk)** onto an Android phone.
2. Allow "install from unknown sources" if prompted, then install.
3. Register (add your body stats) and start typing what you did.

> ℹ️ The app talks to a backend server. The public build points at the hosted API; to run your own backend, rebuild with your URL (below).

---

## 🛠️ Run it yourself

### Prerequisites
.NET 8 SDK · PostgreSQL · Flutter 3.27+ · a free [Groq API key](https://console.groq.com) · (optional) a Firebase project for push

### 1) Backend
```bash
cd AIAssistant.API
cp appsettings.example.json appsettings.json      # then fill in the blanks:
#   ConnectionStrings, Jwt:SecretKey, Ai:Groq:ApiKey
#   (push) drop your Firebase service account as fcm-service-account.json

dotnet ef database update --project ../AIAssistant.DAL --startup-project .
dotnet run                                         # http://localhost:5059 (Swagger at /swagger)
```

### 2) Frontend
```bash
cd FrontEnd/Flutter
flutter pub get
flutter run --dart-define=API_BASE_URL=http://192.168.1.x:5059   # your PC's LAN IP
# or build a release APK:
flutter build apk --release --dart-define=API_BASE_URL=https://your-api-host
```

### 3) (Optional) Load a food dataset
```bash
dotnet run --project tools/FoodImport -- "path/to/foods.csv"
# CSV header: name,calories,protein,carbs,fat,fiber,servingSize,category,isJunk
```

> 🔐 **Secrets are git-ignored on purpose.** `appsettings.json`, `appsettings.Development.json`, `fcm-service-account.json`, keystores, and `google-services.json` are never committed — only `appsettings.example.json` is. Configure them locally.

---

## 🔭 Roadmap

- ⌚ Wearable / Health-app sync (Google Fit / Apple Health) for auto-logging
- 🎙️ Voice input · 📡 real-time updates (SignalR) · 📴 offline-first
- 🗓️ Multi-week progressive plans · 🧑‍🤝‍🧑 social accountability & challenges
- 🍎 iOS build + store distribution · 🌐 custom domain + auto-SSL

---

<div align="center">

**Built with .NET 8 · Flutter · Groq · PostgreSQL**

*Talk to your day. Let the AI handle the tracking.* 🌱

</div>

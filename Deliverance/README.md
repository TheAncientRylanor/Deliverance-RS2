# Deliverance

System for reporting and tracking problems with office devices.

- `Deliverance.WebAPI` – ASP.NET Core 9 API; publishes report events to RabbitMQ
- `Deliverance.Worker` – helper service (separate .NET project and container) that receives messages from RabbitMQ: it updates the report statistics and sends emails (password reset codes)
- `Deliverance.Services` – business logic and database (EF Core, SQL Server)
- `Deliverance.Model` – DTOs
- `UI/deliverance_desktop` – Flutter Windows app for admins
- `UI/deliverance_mobile` – Flutter Android app for users
- `UI/deliverance_scout` – Flutter Windows agent that runs on a device and sends its logs and system info to the API

## Requirements

- Docker Desktop
- Flutter SDK
- Android emulator (for the mobile app)
- Visual Studio 2022 with "Desktop development with C++" (for the Windows apps)

## Run the backend

All settings are in `.env` in the repo root.

```
docker compose up -d
```

This starts SQL Server, RabbitMQ, Ollama (chatbot), Mailpit (test mail server), the API on `http://localhost:5095` and the worker.
On first start the API creates the database and fills it with test data.

When a report is sent, edited, cleared or deleted, the API publishes an event to the `report-events` exchange.
The worker reads it from `report-statistics-queue` and rebuilds that report's statistics rows. Drafts are not counted;
a draft is counted once it is sent. Messages that can't be processed go to `report-statistics-failed`.
The queues can be inspected in the RabbitMQ management page on the `RABBITMQ_MANAGEMENT_PORT` from `.env`.

## Password recovery

On the mobile login screen, "Forgot password?" asks for the account's email. The API stores a 6-digit code
(only its hash, valid for 15 minutes, 5 tries) and publishes an email message to `email-queue`. The worker sends it.

All emails go to Mailpit, which catches them instead of delivering them. Open `http://localhost:8025`
(or the `MAILPIT_UI_PORT` from `.env`) to read the code. To send real emails, point `SMTP_HOST`, `SMTP_PORT`,
`SMTP_FROM_ADDRESS` and optionally `SMTP_USERNAME`/`SMTP_PASSWORD` at a real mail server.

To run the worker outside Docker, add `SMTP_HOST=localhost`, `SMTP_PORT=1025` and `SMTP_FROM_ADDRESS` to `.env`
and publish Mailpit's port 1025.

## Accounts

| App     | Username  | Password |
|---------|-----------|----------|
| Desktop | `desktop` | `test`   |
| Mobile  | `mobile`  | `test`   |

## Run the apps

From the app folder:

```
flutter pub get
flutter run
```

Default API address:

- Mobile: `http://10.0.2.2:5095/` (Android emulator → your PC)
- Desktop and scout: `http://localhost:5095/`

Use a different address with `--dart-define=API_BASE_URL=http://<ip>:5095/`.

## Build

### Mobile (APK)

```
cd UI/deliverance_mobile
flutter build apk --release
```

Output: `UI/deliverance_mobile/build/app/outputs/flutter-apk/app-release.apk`

The default address `10.0.2.2` only works on the emulator. For a real phone, build with your PC's IP:

```
flutter build apk --release --dart-define=API_BASE_URL=http://<pc-ip>:5095/
```

### Desktop (Windows)

Windows limits paths to 260 characters, and the repo path is too long for a release build.
Build from a copy at a short path (Command Prompt):

```
robocopy "<repo>\UI\deliverance_desktop" "C:\dd\deliverance_desktop" /MIR /XD build .dart_tool ephemeral
cd /d C:\dd\deliverance_desktop
flutter pub get
flutter build windows --release
```

Output: `C:\dd\deliverance_desktop\build\windows\x64\runner\Release\`
Copy the whole `Release` folder; the `.exe` needs the files next to it.

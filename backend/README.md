# CEARCS Backend (AI-Enhanced Emergency Response Coordination Engine)

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Clean Architecture](https://img.shields.io/badge/Architecture-Clean%20%2F%20DDD-blue)](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
[![CQRS](https://img.shields.io/badge/Pattern-CQRS%20%2B%20MediatR-teal)](https://github.com/jbogard/MediatR)
[![AI Engine](https://img.shields.io/badge/AI-Google%20Gemma%204%20(Ollama)-8A2BE2?logo=google&logoColor=white)](https://ollama.com/)
[![Database](https://img.shields.io/badge/Database-PostgreSQL%2016%2B-336791?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Real--Time](https://img.shields.io/badge/Real--Time-SignalR%20WebSockets-FF6F00)](https://learn.microsoft.com/en-us/aspnet/core/signalr/introduction)

The **Campus Emergency Alert and Response Coordination System (CEARCS)** Backend is a real-time emergency dispatch coordination and incident analysis platform built on **.NET 10 Core**. Engineered for university campus safety operations, CEARCS integrates local **Google Gemma 4 AI inference**, **CQRS with MediatR**, **real-time SignalR WebSocket broadcasting**, and **automated Telegram bot notifications** to deliver low-latency emergency alert routing and structured dispatcher intelligence.

---

## 🏛️ System Architecture Overview

CEARCS strictly follows **Clean Architecture (Domain-Driven Design)** principles, ensuring total separation of core domain logic from external dependencies, database technologies, and UI/API frameworks.

```mermaid
graph TD
    subgraph Web ["CEARCS.Web (Presentation Layer)"]
        Controllers["API Controllers"]
        Hubs["SignalR AlertHub"]
        Middleware["Global Exception & Auth Middleware"]
    end

    subgraph Application ["CEARCS.Application (CQRS Core)"]
        Commands["MediatR Commands & Queries"]
        Validators["FluentValidation Pipeline"]
        Services["Domain & Feature Services (AlertService, AIService)"]
    end

    subgraph Domain ["CEARCS.Domain (Enterprise Domain Core)"]
        Entities["Domain Entities (EmergencyAlert, AlertAnalysis, Student, Admin)"]
        Enums["Core Enums (AlertType, AlertStatus, Severity, Priority)"]
    end

    subgraph Infrastructure ["CEARCS.Infrastructure (External Gateways)"]
        EF["PostgreSQL EF Core 10 DbContext"]
        Ollama["Ollama AIService & HTTP Client (Gemma 4)"]
        Telegram["TelegramBotListener & Webhook Worker"]
        Firebase["Firebase FCM Notification Service"]
    end

    Controllers --> Commands
    Hubs --> Services
    Commands --> Validators
    Validators --> Services
    Services --> EF
    Services --> Ollama
    Services --> Telegram
    Services --> Firebase
    Application --> Domain
    Infrastructure --> Domain
```

### 📦 Layer Breakdown

1. **`CEARCS.Domain`**: Contains pure domain entities (`EmergencyAlert`, `AlertAnalysis`, `Student`, `Admin`, `MatricRecord`, `AuditLog`), value objects (`CampusBoundary`), and core domain enums. Zero external NuGet dependencies.
2. **`CEARCS.Application`**: Implements business logic using **CQRS (Command Query Responsibility Segregation)** via `MediatR`. Every request is validated by `FluentValidation` pipelines before hitting feature services (`AlertService`, `OllamaAIService`, `MatricRecordService`).
3. **`CEARCS.Infrastructure`**: Houses external API integrations, including **Entity Framework Core 10** for PostgreSQL (`Npgsql`), real-time **SignalR Hubs**, **Ollama AI HTTP clients**, **Telegram Bot Workers**, and **Firebase Cloud Messaging (FCM)**.
4. **`CEARCS.Web`**: The ASP.NET Core 10 host layer providing RESTful APIs, Swagger/OpenAPI documentation, JWT bearer authentication, global error handling, and WebSocket endpoints.

---

## Why Google Gemma 4?

Google Gemma 4 (`gemma4:e2b`) is utilized as the local AI reasoning engine within the emergency reporting workflow. Specifically, Gemma 4 is used to:
- **Classify emergencies** into structured categories (`Fire`, `Medical`, `Security`).
- **Estimate severity** and assign standardized operational priority levels (`Critical`, `High`, `Medium`, `Low`).
- **Generate dispatcher briefs** that condense incident reports into concise summaries for radio and terminal transmission.
- **Identify hazards** associated with the reported situation (e.g., smoke inhalation, chemical exposure, crowd surge).
- **Recommend response units** tailored to the incident type (`Fire Department`, `Campus Security`, `Medical Clinic`).
- **Provide first-aid guidance** and immediate safety steps to the reporting student while responders are en route.

In addition, running Gemma locally through **Ollama** allows AI-assisted emergency analysis to function reliably on on-premise hardware even in environments with unreliable or intermittent internet connectivity.

---

## 🤖 AI Architecture & Google Gemma 4 Integration

CEARCS integrates local **Google Gemma 4** (`gemma4:e2b`) via **Ollama** to serve as an intelligent, automated emergency dispatcher assistant. When a student initiates an AI-assisted report or submits an emergency description, the backend orchestrates a multi-stage analysis pipeline.

### 🧠 AI Dispatcher Analysis Schema (`EmergencyAnalysisResult`)
The AI engine transforms unstructured student descriptions into structured, dispatch-ready JSON containing:
- **Classification**: Categorized emergency type (`Fire`, `Medical`, `Security`).
- **Severity & Priority**: Calculated severity matrix (`Critical`, `High`, `Medium`, `Low`) mapped to operational priorities (`P1`, `P2`, `P3`, `P4`).
- **Confidence Score**: Probability weighting (`0.00` to `1.00`) based on prompt clarity and hazard detection.
- **Response Urgency & Evacuation Assessment**: Binary and categorical guidance (`Immediate`, `RequiresImmediateEvacuation: true/false`).
- **Dispatcher Brief & Incident Summary**: Ultra-concise summaries (`Max 15–20 words`) formatted for immediate radio/terminal readout.
- **Hazards & First-Aid Steps**: Actionable safety steps (`Max 3 items each`) displayed immediately to the reporting student while responders en route.
- **Recommended Response Units**: Targeted unit routing (`Fire Department`, `Campus Security`, `Medical Clinic`).

### ⚡ Structured JSON Inference (`Think: false` Optimization)
To ensure deterministic JSON generation and consistent response times, CEARCS configures Ollama to enforce strict JSON formatting while suppressing internal reasoning traces (`message.thinking`):

```csharp
var request = new OllamaChatRequest(
    Model: _settings.Model, // "gemma4:e2b"
    Messages: messages,
    Options: new OllamaChatOptions(
        Temperature: 0.1,   // Deterministic, low-variance output
        TopP: 0.8,
        NumPredict: 450,    // Hard cap on output tokens
        ContextWindow: 2048
    ),
    Stream: false,
    Format: "json",         // Enforces strict JSON grammar at token level
    Think: false            // CRITICAL: Suppresses internal reasoning traces
);
```
- **Why `Think: false`?** By setting `Think: false` alongside `"format": "json"`, `gemma4:e2b` generates exactly the required structured JSON properties (`done_reason = "stop"`) in **~21 seconds** on standard local CPU hardware. This prevents token budget truncation (`done_reason = "length"`) and ensures reliable, high-speed structured response parsing.

---

## 📡 Real-Time SignalR Communication (`AlertHub`)

CEARCS utilizes ASP.NET Core SignalR to broadcast low-latency emergency notifications and status updates across the campus ecosystem without client polling.

### 🔌 WebSocket Hub Connections & Group Routing
When authenticated users connect to `/hubs/alerts`, they are automatically assigned to role-based target groups:
- **Admins & Dispatchers**: Automatically join the global `Admins` group and receive all incoming alerts (`ReceiveEmergencyAlert`).
- **Students**: Receive instant confirmation when their draft alert transitions to active status (`AlertStatusChanged`) or when specific response units are dispatched (`AlertAssigned`).
- **Emergency Kiosks**: Dedicated terminal kiosks join specialized groups (`FireKiosks`, `MedicalKiosks`, `SecurityKiosks`) to trigger audible sirens and visual strobe alerts exclusively for relevant emergency categories.

---

## 💬 Telegram Bot Integration & Account Linking

To guarantee out-of-band notification delivery across poor Wi-Fi or cellular data conditions, CEARCS runs a background worker service (`TelegramBotListenerService`) supporting both **Long Polling** and **Webhook** modes.

### 🔗 Secure Telegram Account Binding Workflow
1. **Initiate Request**: A student requests a linking token from the mobile/web application (`POST /api/auth/telegram/link`).
2. **Deep Linking (`/start <Token>`)**: The user clicks a generated `tg://resolve?domain=cearcs_alert_bot&start=TOKEN` deep link.
3. **Automated Binding**: The background listener captures the `/start` command, validates the secure token against PostgreSQL, and permanently links the user's Telegram `ChatId` to their `StudentId` or `AdminId`.
4. **Instant Push Dispatch**: When an emergency occurs, the `AlertService` pushes formatted MarkdownV2 alerts (`🚨 CRITICAL EMERGENCY REPORTED: ...`) directly to linked Telegram chats in parallel with WebSocket and Firebase push notifications.

---

## 🗄️ PostgreSQL Database & Geospatial Support

CEARCS relies on **PostgreSQL 16+** with **Entity Framework Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL`)** as its primary relational store.

- **Geospatial & Boundary Verification**: Every alert captures precise `Latitude` and `Longitude` coordinates. The backend validates these coordinates against the configured `CampusBoundary` (`CenterLatitude`, `CenterLongitude`, `RadiusMeters`) to detect off-campus incidents (`IsOffCampus`).
- **Entity Relationships & Foreign Keys**:
  - `EmergencyAlerts` maintains strict foreign key constraints (`FK_EmergencyAlerts_Students_StudentId`) linking every alert to a verified `Student` record.
  - `AlertAnalyses` maintains a one-to-one relationship with `EmergencyAlerts`, storing all raw and parsed Gemma 4 dispatcher assessments.
  - `MatricRecords` tracks pre-verified university matriculation numbers (`RUN/2026/...`) to prevent unauthorized external registration.
  - `AuditLogs` immutably records all administrative actions (`Broadcast`, `MatricUpload`, `AlertResolution`) for compliance and incident forensics.

---

## 🚀 Prerequisites & Local Setup Guide

### 1️⃣ System Requirements
- **.NET SDK**: `10.0` or later ([Download .NET 10](https://dotnet.microsoft.com/))
- **PostgreSQL**: Version `16.0` or later running locally on port `5432`
- **Ollama AI Server**: Local instance running on `http://localhost:11434` ([Download Ollama](https://ollama.com/))
- **Git**: For version control management

### 2️⃣ Install & Configure Ollama (Google Gemma 4)
Open your terminal and pull the lightweight, high-speed **Google Gemma 4 (`gemma4:e2b`)** model:
```bash
# Pull the Gemma 4 model
ollama pull gemma4:e2b

# Verify Ollama is running and responding on localhost:11434
curl http://localhost:11434/api/tags
```

---

## ⚙️ Configuration (`appsettings.json`)

To prevent sensitive credentials and private API keys from being committed to version control, CEARCS uses an ignored `appsettings.json` file paired with a tracked `appsettings.example.json` template.

### Step 1: Create your Local Settings
Copy the safe template file inside `src/CEARCS.Web/`:
```powershell
# On Windows PowerShell
Copy-Item src\CEARCS.Web\appsettings.example.json src\CEARCS.Web\appsettings.json

# On Linux / macOS
cp src/CEARCS.Web/appsettings.example.json src/CEARCS.Web/appsettings.json
```

### Step 2: Configure Environment Parameters
Open `src/CEARCS.Web/appsettings.json` and enter your local database password and secure tokens:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=cearcsai_db;Username=postgres;Password=YOUR_POSTGRES_PASSWORD_HERE"
  },
  "Jwt": {
    "Issuer": "CEARCS",
    "Audience": "CEARCS.Clients",
    "SecretKey": "YOUR_64_CHARACTER_MINIMUM_SECURE_JWT_SECRET_KEY_PLACEHOLDER_HERE",
    "ExpiryMinutes": 60
  },
  "Telegram": {
    "BotToken": "YOUR_TELEGRAM_BOT_TOKEN_HERE",
    "BotUsername": "cearcs_alert_bot",
    "UseLongPolling": true,
    "UseWebhook": false
  },
  "CampusBoundary": {
    // Configure your specific campus center coordinates and geofence radius in meters
    "CenterLatitude": 0.000000,
    "CenterLongitude": 0.000000,
    "RadiusMeters": 5000
  },
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "Model": "gemma4:e2b",
    "Temperature": 0.1,
    "MaxTokens": 450,
    "ContextWindow": 2048,
    "RequestTimeoutSeconds": 300
  }
}
```

> [!CAUTION]
> **Security Verification**: Both `appsettings.json` and any Google/Firebase service account credential files (`*firebase-adminsdk*.json`) are explicitly ignored in `.gitignore`. **Never commit your active `appsettings.json` or private tokens to Git.**

---

## 🗃️ Database Migrations & Seeding

CEARCS uses EF Core Code-First migrations. Run the following command from the repository root to create or update your PostgreSQL database schema:

```powershell
# Apply all pending migrations to PostgreSQL
dotnet ef database update --project src/CEARCS.Infrastructure --startup-project src/CEARCS.Web
```

### 🌱 Automatic Data Seeding (`DbInitializer`)
Upon application startup, `DbInitializer` automatically checks and seeds required default records if they do not already exist:
- **Default System Admin**: Username `admin`, Password `Admin@12345` (`Role = Admin`).
- **Initial Matriculation Records**: Sample verified matric numbers (`RUN/2026/001`, `RUN/2026/888`) ready for student registration and testing.

---

## 🏃 Running the Backend & API Documentation

Start the ASP.NET Core 10 server from the root directory:

```powershell
# Run the application (without rebuild if already compiled)
dotnet run --project src/CEARCS.Web
```

Once started, the backend listens on:
- **HTTP**: `http://localhost:5271`
- **SignalR Hub Endpoint**: `http://localhost:5271/hubs/alerts`

### 📑 Interactive Swagger API Documentation
Navigate to **`http://localhost:5271/swagger`** in your browser to explore all REST endpoints, inspect request/response schemas, and execute live API calls with JWT authorization.

---

## 📌 Core API Endpoints Quick Reference

| Method | Endpoint | Description | Authorization |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/login` | Student login returning JWT access token | Anonymous |
| `POST` | `/api/auth/admin/login` | Administrative login returning JWT token | Anonymous |
| `POST` | `/api/ai/analyze` | Triggers Google Gemma 4 AI dispatcher analysis & creates draft alert | Authenticated Student |
| `POST` | `/api/alerts` | Submits emergency alert with AI assessment | Authenticated Student |
| `PATCH`| `/api/alerts/draft/{id}/activate` | Instantly activates a draft alert without running duplicate AI inference | Authenticated Student |
| `GET` | `/api/alerts` | Retrieves active and historical emergency reports | Admin / Authenticated |
| `POST` | `/api/admin/broadcast` | Manually broadcasts emergency across targeted campus groups & kiosks | Admin Only |
| `POST` | `/api/matric-records/upload` | Batch CSV upload of verified student matriculation records | Admin Only |

---

## 🧪 Running Tests & Verification

CEARCS includes standalone PowerShell verification scripts in the `scratch/` directory for verifying AI inference speed and end-to-end alert workflows:

```powershell
# Test local Ollama Gemma 4 JSON inference with reasoning disabled (Think: false)
powershell -ExecutionPolicy Bypass -File scratch/test_gemma_thinking.ps1

# Execute real end-to-end student emergency reporting flow against live backend
powershell -ExecutionPolicy Bypass -File scratch/run_test_student_ai.ps1
```

---
*CEARCS — Campus Emergency Alert and Response Coordination System Backend.*

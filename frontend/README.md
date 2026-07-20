# CEARCS Frontend

## Overview

The **Campus Emergency Alert and Response Coordination System (CEARCS)** frontend is a modern single-page web application designed for campus emergency reporting, real-time alert broadcasting, and multi-role safety coordination. 

The frontend communicates with the backend through REST APIs and SignalR. The backend performs Google Gemma 4 inference through Ollama, and the frontend displays the structured AI analysis returned by the backend—including severity evaluations, environmental hazard detection, first-aid protocols, and tactical briefs.

This directory contains the frontend application. Backend services, API documentation, and infrastructure are available in the `/backend` directory of this repository.

---

## Features

- **Real-Time Emergency Broadcasting**: Instant reporting for Fire, Medical, and Security incidents across campus zones with automatic GPS coordinate acquisition.
- **Dual-Mode Emergency Buttons**:
  - **Quick Emergency (Hold for 1.5s)**: Immediate live alert dispatch for urgent situations without secondary prompts.
  - **AI-Assisted Report (Tap)**: Guided reporting flow that captures incident descriptions and generates structured safety assessments prior to final submission.
- **Google Gemma 4 Incident Assessment**: Evaluates reported descriptions to deliver confidence scores, priority categorization, evacuation directives, identified hazards, recommended response units, and first-aid instructions.
- **Real-Time SignalR Synchronization**: Bi-directional WebSocket connectivity ensuring instantaneous delivery of campus broadcasts, status updates, and emergency escalations to all connected dashboards.
- **Multi-Role Role-Based Interfaces**: Dedicated views and control panels tailored for Students, Faculty, Administrators, Command Kiosks, and Emergency Response Teams.
- **Responsive User Interface**: Responsive grid layouts, accessible components, and dark mode support built with Tailwind CSS.

---

## Technology Stack

- **React**: UI library for building modular, reactive web interfaces.
- **TypeScript**: Static typing and interface enforcement across all components, API services, and state models.
- **Vite**: Build tool and development server providing fast hot module replacement (HMR) and optimized production bundles.
- **Tailwind CSS**: Utility-first CSS framework for responsive layouts and consistent design tokens.
- **SignalR**: Client library (`@microsoft/signalr`) for real-time WebSocket connection and bi-directional event handling.
- **React Query**: Data fetching, caching, and synchronization library (`@tanstack/react-query`) for REST API interactions.
- **React Router**: Client-side routing (`react-router-dom`) with role-based protected route guards.
- **Zustand**: Lightweight global state management for authentication sessions, active emergency tracking, and UI preferences.
- **Google Gemma 4 Integration**: Structured intelligence workflow transforming natural language reports into actionable emergency recommendations.

---

## Project Structure

```text
src/
├── components/          # Shared, reusable UI components (buttons, badges, modals, layout headers)
├── features/            # Feature-sliced modules organized by functional domain
│   ├── admin/           # Administrator dashboard, user management, and broadcast monitoring
│   ├── ai/              # Google Gemma 4 analysis panels and multi-stage reasoning indicators
│   ├── auth/            # Authentication forms (login, registration) and session guards
│   ├── clinic/          # Campus clinic triage and medical emergency management
│   ├── faculty/         # Faculty monitoring dashboard and classroom safety directives
│   ├── fire/            # Fire response unit dashboard and hazard zone maps
│   ├── kiosk/           # Command kiosk interface for high-visibility campus displays
│   └── student/         # Student emergency reporting dashboard and active incident status
├── hooks/               # Custom React hooks (geolocation, long-press handlers, speech recognition)
├── lib/                 # Core utilities, API client configuration, and constants
├── services/            # API service modules for backend endpoints (auth, alerts, AI analysis)
├── store/               # Zustand global stores (authentication, notifications, SignalR connection state)
├── types/               # TypeScript interfaces, data transfer objects (DTOs), and enum mappings
└── utils/               # Helper functions for date formatting, map URL generation, and theme styling
```

---

## Backend Communication

The frontend communicates with the CEARCS backend through three primary mechanisms:

1. **REST APIs**:
   - The application uses `Axios` (`src/lib/api-client.ts`) to make structured HTTP requests for user authentication, profile data, emergency report submissions, and Google Gemma 4 analysis inference.
   - All REST requests strictly adhere to the defined Data Transfer Object (DTO) contracts shared with the backend.

2. **SignalR**:
   - A persistent, bi-directional WebSocket connection (`src/services/signalr.service.ts`) connects to the backend hub upon successful user login.
   - The connection listens for incoming real-time events, such as `ReceiveAlert`, `AlertStatusUpdated`, and `BroadcastNotification`, triggering automatic state updates across active dashboards without page refreshes.

3. **JWT Authentication**:
   - When a user logs in, the backend issues a JSON Web Token (JWT), which is securely stored in client state.
   - An HTTP interceptor automatically attaches the bearer token (`Authorization: Bearer <token>`) to all outgoing REST API requests.
   - The token is also supplied directly to the SignalR `accessTokenFactory` during WebSocket negotiation to authenticate the real-time stream.

---

## User Workflow

```text
Student Login
↓
Emergency Dashboard
↓
Tap Emergency Button
↓
AI Analysis
↓
Review Assessment
↓
Submit Emergency
```

---

## AI-Assisted Reporting Workflow

When a user taps an emergency button (`FIRE`, `MEDICAL`, or `SECURITY`) instead of holding it for quick dispatch, the application initiates an AI-assisted reporting lifecycle:

1. **Tap emergency card**: The user taps an emergency type on the dashboard. The application transitions immediately to the description input screen with the chosen alert type pre-selected.
2. **Enter description**: The user enters a natural language description of the situation (or uses voice transcript input) detailing specific location details, hazards, or injuries.
3. **AI analyzes incident**: The frontend sends the report text and acquired GPS coordinates to the `/api/ai/analyze` endpoint. While processing, the interface displays sequential reasoning stages (`Understanding the emergency`, `Identifying incident details`, `Assessing severity`, `Detecting hazards`, `Preparing first-aid guidance`, `Building dispatcher recommendations`, and `Finalizing AI response`).
4. **Student reviews assessment**: Once the analysis completes, the user reviews Google Gemma 4's structured output, including calculated priority and severity levels, immediate evacuation requirements, identified environmental hazards, recommended response units, and step-by-step first-aid instructions.
5. **Student submits report**: The user confirms the assessment and clicks **Submit Emergency Report**.
6. **Backend activates Draft Alert**: The final submission payload (`alertId`) is sent to the backend, which converts the pre-created draft alert into an active campus broadcast, making the full AI analysis immediately visible to command kiosks and dispatch units.

---

## Installation

Ensure you have **Node.js 18+** installed on your system.

```bash
# Clone the repository
git clone <repository-url>
cd cearcsfe

# Install project dependencies
npm install
```

---

## Environment Variables

Copy `.env.example` and rename it to `.env.local`, then update the values for your local environment:

| Variable | Description | Default / Example |
| :--- | :--- | :--- |
| `VITE_API_URL` | Base HTTP endpoint for backend REST APIs | `http://localhost:5000` |
| `VITE_HUB_URL` | WebSocket URL for real-time SignalR notifications | `http://localhost:5000/hubs/alert` |

---

## Running the Project

Start the local development server with hot module replacement (HMR):

```bash
npm run dev
```

The application will be accessible at `http://localhost:5173` (or the port specified by Vite).

---

## Build

To verify TypeScript declarations and compile the optimized production bundle:

```bash
npm run build
```

Compiled assets are output directly to the `dist/` directory. You can preview the production bundle locally using:

```bash
npm run preview
```

---

## Repository Structure

This repository contains two primary directories:

- `/frontend` — The client single-page web application.
- `/backend` — Server services, API endpoints, database infrastructure, and Ollama inference integration.

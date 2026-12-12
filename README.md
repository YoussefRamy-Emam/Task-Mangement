# Taskify — Real-Time Team & Task Management System (CS312)

## A. Problem Definition & Requirements

### 1. Project Name
**Taskify** (`Task-Mangement`) — Real-Time Team & Task Management System.

### 2. Project Description
**Taskify** is a multi-client Windows Forms desktop application developed in **C#** on **.NET Framework 4.8** with **SQL Server LocalDB**. The system integrates full project and task management workflows with **custom GDI+ data visualizations**, **asynchronous programming**, **multithreading**, and **bidirectional TCP client/server networking** for instant team collaboration.

### 3. Problem Definition
Small software teams and academic project groups often rely on static spreadsheets, disconnected task trackers, or manual status check-ins, which lead to three core issues:
* **Delayed Collaboration:** Task updates, project assignments, and urgent alerts made by one member are not immediately visible to teammates without manual refreshing.
* **Unresponsive Desktop Interfaces:** Executing database queries, report generation, and network socket operations synchronously on the main UI thread causes the application window to freeze.
* **Fragmented Progress Tracking:** Teams lack a unified visual workspace that combines Kanban task tracking, real-time analytics charts, and instant team messaging.

### 4. Project Objectives
* Provide a centralized desktop platform for creating projects, assigning team members, and managing tasks across workflow stages (**To Do**, **In Progress**, **Done**).
* Eliminate UI freezing by offloading database queries, report generation, and socket I/O onto background threads using `async/await` and `Task.Run`.
* Achieve real-time multi-client synchronization over raw TCP sockets (`TcpListener` / `TcpClient`) with thread-safe resource synchronization (`lock` and `SemaphoreSlim`).
* Deliver clear visual insights into team productivity using custom GDI+ charts and gauges.
* Automate first-time setup, NuGet restoration, build compilation, and dual server/client startup via a one-click launcher.

### 5. Target Users & Main Actors
* **Project Owner / Team Lead:** Creates new projects, assigns team members (`ProjectMembers`), delegates project tasks, monitors dashboard KPIs, and generates team reports.
* **Team Member (Collaborator):** Views assigned tasks, updates task statuses on the Kanban board, receives targeted or broadcast notifications, and collaborates in real time via **Live Sync**.
* **Server Administrator (`TaskifyServer`):** Launches and monitors the TCP synchronization hub, inspects active client sessions, monitors network logs, and sends global system broadcasts.

### 6. Main Functional Requirements
* **User Authentication & Recovery:** Account registration, login credential validation, profile editing, and TCP-verified 6-digit OTP password reset (`Forget pass` + `Change Password`).
* **Project & Member Management:** Create projects with deadlines, add collaborators, and assign project-specific tasks.
* **Kanban Task Workflow:** Create, categorize, prioritize, and move tasks between workflow states with instant database persistence and TCP broadcast updates.
* **Real-Time Analytics & Reporting:** View live GDI+ completion rings and status charts on the Dashboard, and generate asynchronous team/project reports with cancellation support.
* **Notifications & Live Team Sync:** Store persistent alerts in SQL Server and push real-time targeted or broadcast messages across connected clients over TCP.

---

## B. Technical Documentation

### 1. Main Project Modules & Features
* **Authentication & Account Management (`Login`, `CreateAccount`, `Forget pass`, `Change Password`, `ProfileForm`):**
  * Handles user sign-in, registration, profile updates, and two-step password recovery where `Forget pass` verifies the email in SQL Server and requests/verifies a 6-digit OTP directly through `TaskifyServer`.
* **Main Navigation Shell (`MainBarForm`):**
  * Fixed sidebar navigation with active tab state highlighting, active user session info, unread notification badge counter, and a global real-time TCP listener.
* **Dashboard & GDI+ Analytics (`Dashboard`):**
  * Displays live task KPIs and custom-rendered GDI+ charts/progress rings refreshed asynchronously from SQL Server and updated automatically upon incoming network events.
* **Projects & Team Collaboration (`Project`, `New Project`, `New Project Task`, `TeamMember`):**
  * Manages projects, team member assignments (`ProjectMembers`), and project-scoped task creation.
* **Interactive Kanban Workflow (`WorkFlow`, `NewTask`):**
  * Visual task board (**To Do**, **In Progress**, **Done**) with real-time state persistence and cross-client synchronization.
* **Asynchronous Reporting (`ReportForm`, `ReportProjectTeam`):**
  * Compiles project and team reports on background threads (`Task.Run`) with progress feedback and cancellation support.
* **Notifications & Live Sync (`Notifications`, `NetworkForm`, `NetworkClientManager`):**
  * Manages persistent database notifications alongside a real-time TCP console for sending/receiving `TEAM_MSG`, `STATUS_UPDATE`, and `URGENT_ALERT` packets.
* **Standalone Multi-Client TCP Server (`TaskifyServer` — `ServerForm`):**
  * Hosts the central TCP hub (`127.0.0.1:5000`), tracks active sessions, routes targeted/broadcast messages, handles OTP verification requests, and provides an Admin Broadcast console.

### 2. Technologies Used
* **Target Framework:** `.NET Framework 4.8` (`v4.8`)
* **Language & UI:** C# / Windows Forms (WinForms) with custom GDI+ (`System.Drawing`)
* **Database Engine:** SQL Server Express LocalDB (`TaskifyDB.mdf`) via `Microsoft.Data.SqlClient`
* **Networking:** Raw TCP Sockets (`System.Net.Sockets` — `TcpListener` & `TcpClient`)
* **Automation & Launcher:** Windows Batch (`Run_Taskify.bat`), PowerShell WinForms Splash Loader (`SplashLoader.ps1`), and auto-generated shortcut (`Taskify app`)

### 3. Build & Run Instructions

#### Method 1: Automated One-Click Build & Launch (Recommended)
1. **First-Time Launch:**
   * Open the root repository folder and double-click **`Run_Taskify.bat`**.
   * `SplashLoader.ps1` automatically unblocks downloaded files, restores missing NuGet packages (`packages.config`), generates the **`Taskify app`** shortcut with the application icon, compiles both `TaskifyServer` and `Task-Mangement` via `MSBuild`, and launches both applications.
2. **Subsequent Launches:**
   * Double-click the generated **`Taskify app`** shortcut directly.

#### Method 2: Manual Build & Run via Visual Studio
1. Open **`Task-Mangement.slnx`** (or `.sln`) in Visual Studio 2022/2026.
2. Restore NuGet packages if prompted (`Restore NuGet Packages`).
3. Right-click the Solution → **Configure Startup Projects...** → select **Multiple startup projects**, and set both **`TaskifyServer`** and **`Task-Mangement`** to **Start**.
4. Press **`F5`** (or click **Start**).

### 4. Database Setup Instructions
1. Ensure **SQL Server Express LocalDB** (`(localdb)\MSSQLLocalDB`) is installed (included automatically with the Visual Studio *.NET desktop development* workload).
2. The database file **`TaskifyDB.mdf`** is bundled inside the `Task-Mangement` project folder and is attached automatically at runtime via `DbHelper` using `AttachDbFilename=|DataDirectory|\TaskifyDB.mdf`.
3. If you wish to recreate or inspect the schema manually on a standalone SQL Server instance, execute the SQL scripts inside the **`Query/`** folder in SQL Server Management Studio (SSMS) and update the connection string in `DbHelper.cs`.

### 5. Required IP Address & Port Configuration
* **Server Bind Address:** `IPAddress.Any` (`0.0.0.0`) — accepts local and LAN connections.
* **Client Target Host / IP:** `127.0.0.1` (`localhost`) by default (editable in `NetworkForm` for LAN testing).
* **TCP Port:** `5000` (must be open and unused by other local processes).

### 6. Server Startup Instructions
1. When launched via `Run_Taskify.bat` or Visual Studio Multiple Startup Projects, **`TaskifyServer.exe`** opens first and **automatically starts listening on Port `5000`** (`ServerForm_Load`), displaying the green badge `● Listening on Port 5000`.
2. To start or restart the server manually:
   * Run `TaskifyServer\bin\Debug\TaskifyServer.exe`.
   * Verify **TCP Port** is set to `5000` and click **Start Server**.
   * Use the **Broadcast Alert** input box and **Broadcast to All** button at the bottom to send admin announcements to all connected clients.

### 7. Client Connection Instructions
1. Launch **`Task-Mangement.exe`** (automatically opened right after `TaskifyServer`).
2. **Automatic Connection on Login:** Sign in using any registered account (see *Test Accounts* below). Upon entering `MainBarForm`, `NetworkClientManager` automatically connects to `127.0.0.1:5000`, sends an authentication packet (`LOGIN|UserName|UserID|...`), and appears in the server's **Connected Clients** list.
3. **Manual Connection & Live Messaging (`Live Sync`):**
   * Navigate to the **Live Sync** tab in the sidebar (`NetworkForm`).
   * Verify the status indicator displays `● Connected` (or enter the Server IP/Port and click **Connect**).
   * Select a target project or **All Teams (Broadcast)**, choose a message type (`TEAM_MSG`, `STATUS_UPDATE`, `URGENT_ALERT`), type a message, and click **Send Now** (or press **Enter**).
4. **Testing Multi-Client Sync:** Open a second client instance (`Task-Mangement\bin\Debug\Task-Mangement.exe`), sign in with **Account 2**, and observe real-time packet delivery and automatic dashboard/notification refreshes across both windows.

### 8. Description of Multithreading & Asynchronous Programming Features
* **Non-Blocking UI (`async` / `await` & `Task.Run`):** All SQL Server queries, OTP server handshakes, report generation routines, and TCP socket read/write loops run asynchronously off the UI thread.
* **Thread-Safe UI Marshaling (`InvokeRequired` & `BeginInvoke`):** Background socket listeners safely marshal UI updates (packet logs, connected client lists, status badges, and notification counters) onto the WinForms UI thread.
* **Shared State Protection (`lock`):** On `TaskifyServer`, `_connectedClients` and `_pendingOtps` are guarded by `lock (_clientsLock)` during concurrent additions, removals, lookups, and broadcasts.
* **Stream Write Serialization (`SemaphoreSlim`):** Concurrent writes to any `NetworkStream` are serialized using `SemaphoreSlim(1, 1)` (`WaitAsync()`) to prevent interleaved or corrupted TCP frames.

### 9. Description of Network Application Features
* **Bidirectional TCP Request/Reply Protocol:** Built on `TcpListener` and `TcpClient` with `NoDelay = true` and newline-delimited message framing (`TYPE|SENDER_NAME|TARGET_USER_ID|TITLE|DETAILS\n`).
* **Session Identification & Handshake:** Clients receive a `WELCOME` packet upon connection and register their `UserID` and `UserName` via `LOGIN`, receiving an `ACK` confirmation from the server.
* **Targeted & Broadcast Event Routing:** Supports project-specific routing (`TargetUserID > 0`) as well as global team and admin broadcasts (`TargetUserID = 0` / `SERVER_BROADCAST`).
* **Server-Backed OTP Verification:** `Forget pass` communicates over TCP (`OTP_REQUEST` / `OTP_VERIFY`) so `TaskifyServer` generates, logs, and validates 6-digit password reset codes in real time.
* **5-Second Auto-Reconnect Loop:** `NetworkClientManager` runs a background cancellation-token loop that automatically restores the connection if the server restarts.

---

## Test Accounts

| User | Email | Password |
| :--- | :--- | :--- |
| **Account 1** | `yousef@gmail.com` | `Pass1234` |
| **Account 2** | `ismail@gmail.com` | `Pass1234` |
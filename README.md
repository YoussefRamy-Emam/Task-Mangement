# Taskify — Real-Time Team & Task Management System (CS312)

**Taskify** (`Task-Mangement`) is a multi-client Windows Forms desktop application developed in **C#** on **.NET Framework 4.8** with **SQL Server LocalDB**. The system integrates full project/task management workflows with **asynchronous programming**, **multithreading**, and **bidirectional TCP client/server networking** for live team collaboration.

---

## Technology Stack & Version

* **Target Framework:** `.NET Framework 4.8` (`v4.8`)
* **Language & UI:** C# / Windows Forms (WinForms) with custom GDI+ styling
* **Database Engine:** SQL Server Express LocalDB (`TaskifyDB.mdf`) via `Microsoft.Data.SqlClient`
* **Networking:** Raw TCP Sockets (`System.Net.Sockets` — `TcpListener` & `TcpClient`) on Port `5000`
* **Automation & Loader:** Windows Batch (`Run_Taskify.bat`), PowerShell WinForms Splash Screen (`SplashLoader.ps1`), and auto-generated Shortcut (`Taskify app`)

---

## What Was Implemented in the Project

### 1. Core Task & Project Management Modules (Client UI & Database)
* **Authentication & Account Management (`Login`, `CreateAccount`, `Forget pass`, `Change Password`, `ProfileForm`):**
  * Full user registration, credential validation, password recovery/update, and user profile management backed by SQL Server LocalDB.
* **Main Navigation Shell (`MainBarForm`):**
  * Fixed sidebar navigation with active tab state highlighting, user session display, sign-out handling, and a global real-time notification listener.
* **Dashboard & Analytics (`Dashboard`):**
  * Displays live task statistics, completion progress, and charts refreshed asynchronously from the database and updated automatically upon incoming network events.
* **Projects & Team Collaboration (`Project`, `New Project`, `New Project Task`, `TeamMember`):**
  * Create and manage projects, assign team members (`ProjectMembers`), and create project-specific tasks.
* **Interactive Kanban Workflow (`WorkFlow`, `NewTask`):**
  * Visual task board for tracking task statuses (To Do, In Progress, Done) with real-time state updates and instant synchronization across connected clients.
* **Asynchronous Reporting (`ReportForm`, `ReportProjectTeam`):**
  * Generates project and team reports on background threads (`Task.Run`) without freezing the UI thread, complete with progress indicators and cancellation support.
* **Notifications Center (`Notifications`):**
  * Stores and displays personal and project-level alerts (`Notifications` table) with unread badge counters and live pop-up updates.

### 2. Multithreading & Asynchronous Architecture
* **Non-Blocking UI (`async` / `await` & `Task.Run`):**
  * All database queries, report generation, TCP connection handshakes, and packet read/write loops execute off the UI thread.
* **Thread-Safe UI Marshaling:**
  * Background network listeners safely update WinForms controls (`ListBox`, status badges, dashboards, and notification counters) using `InvokeRequired` and `BeginInvoke`.
* **Synchronization Primitives (`lock` & `SemaphoreSlim`):**
  * Shared client session collections (`_connectedClients`) and log buffers are protected with `lock`, while concurrent socket writes are serialized via `SemaphoreSlim` to prevent stream corruption.

### 3. Multi-Client TCP Networking (`TaskifyServer` & `NetworkClientManager`)
* **Standalone Multi-Client TCP Server (`TaskifyServer`):**
  * Automatically starts listening on **`127.0.0.1:5000`** upon launch (`ServerForm_Load`) with `NoDelay = true` for low-latency delivery.
  * Handles each connected client in an independent background task (`HandleSingleClientAsync`), tracking active sessions (`SessionId`, `UserName`, `UserId`, `RemoteEndPoint`).
  * Supports **Targeted Routing** (`TargetUserID > 0` for specific project members) and **Global Broadcasts** (`TargetUserID = 0` or Admin Broadcast console).
* **Resilient Auto-Reconnecting Client (`NetworkClientManager` & `NetworkForm`):**
  * Automatically connects and authenticates (`LOGIN|UserName|UserID|...`) in the background upon user sign-in, and runs a 5-second background auto-reconnect loop if the server restarts.
  * **Live Sync Screen (`NetworkForm`):** Allows users to inspect live TCP packet logs, filter messages by specific projects (`All Teams (Broadcast)` or assigned projects), select message types (`TEAM_MSG`, `STATUS_UPDATE`, `URGENT_ALERT`), and send messages via the **Send Now** button or `Enter` key.

### 4. Automated Build & Splash Screen Launcher
* **`Run_Taskify.bat` + `SplashLoader.ps1` + `Taskify app` Shortcut:**
  * On the first launch, `Run_Taskify.bat` silently invokes `SplashLoader.ps1`, automatically generates the **`Taskify app`** shortcut with the application icon (`Icon.ico`) mapped to the local machine path, and displays a custom navy-blue **Taskify Splash Screen** while `MSBuild` restores packages and compiles both `TaskifyServer` and `Task-Mangement`.

---

## How to Run the Application

### Method 1: Automated Launch (Recommended)
1. **First-Time Setup & Launch:**
   * Open the root folder of the repository and double-click **`Run_Taskify.bat`**.
   * This will automatically generate the **`Taskify app`** shortcut (with the Taskify icon configured for your machine), display the **Taskify Splash Screen** while building the solution, and launch both **`TaskifyServer`** (auto-listening on Port `5000`) and the **`Taskify` Login** window.
2. **Subsequent Launches:**
   * From then on, simply double-click the **`Taskify app`** shortcut directly to build and launch the server and client.

### Method 2: Running via Visual Studio
1. Open **`Task-Mangement.sln`** in Visual Studio 2019/2022.
2. Right-click the Solution → **Configure Startup Projects...** → choose **Multiple startup projects**, and set both **`TaskifyServer`** and **`Task-Mangement`** to **Start**.
3. Press **`F5`** (or click **Start**).

---

## Testing Multi-Client Real-Time Synchronization

1. Verify that **`TaskifyServer`** is open and displays `● Listening on Port 5000`.
2. In the first **`Taskify`** window, log in with **Account 1** (`yousef@gmail.com`). It will connect automatically to the server as `Session #1`.
3. Open a second client instance by **middle-clicking** the Taskify icon on the Windows Taskbar (or running `Task-Mangement\bin\Debug\Task-Mangement.exe`), and log in with **Account 2** (`ismail@gmail.com`) to connect as `Session #2`.
4. Open **Live Sync** (or update tasks in **Dashboard / WorkFlow**) on either client:
   * Choose a project or **All Teams (Broadcast)**, type a message, and click **Send Now** (or press **Enter**).
   * The second client receives the update immediately without manual refreshing.

---

## Test Accounts

| User | Email | Password |
| :--- | :--- | :--- |
| **Account 1** | `yousef@gmail.com` | `Pass1234` |
| **Account 2** | `ismail@gmail.com` | `Pass1234` |
# Retail Leader Election � Prototype

A working prototype that demonstrates **lease-based leader election** for retail store machines. Only one machine per office is the "leader" at any time � it runs scheduled tasks like inventory checks and price updates. If the leader crashes, a standby machine automatically takes over within seconds.

---

## Architecture

```
+--------------------------------------------------------------+
�                    React Dashboard (Vite)                      �
�            polls API every 3�5s � http://localhost:5173        �
+--------------------------------------------------------------+
                           � HTTP
                           ?
+--------------------------------------------------------------+
�                  ASP.NET Core Web API                          �
�                    http://localhost:5174                        �
�                                                                �
�  /api/machines    ? register, heartbeat, list                  �
�  /api/leadership  ? acquire, renew, check                      �
�  /api/tasks       ? start, complete, fail, history             �
�                                                                �
�  Database: SQLite  (RetailLeader.db)                           �
+--------------------------------------------------------------+
                           ?
            +--------------+--------------+
            �              �              �
      +---------+   +---------+   +---------+
      �  POS-01 �   �  POS-02 �   �  POS-06 �
      � (Leader)�   �(Standby)�   �(Standby)�
      +---------+   +---------+   +---------+
       .NET Worker Services (one per machine)
```

---

## Key Concepts

### Lease-Based Leadership
A machine claims leadership by writing its ID and an expiry timestamp into the database. It must renew every 10 seconds. If it crashes and stops renewing, the lease expires and any eligible standby machine claims it.

### Fencing Token (Version Number)
Every leadership change increments a version counter (1 ? 2 ? 3 �). Tasks record the version when they start. The API rejects any task completion that carries a stale version � preventing a crashed-then-recovered leader from corrupting data.

### Online vs Active
- **Active** � machine has registered and not been deactivated (database flag)
- **Online** � last heartbeat was received within the past 30 seconds (computed at query time)

A machine can be Active but Offline if it crashed.

---

## Components

### `RetailLeader.Api` � ASP.NET Core Web API

Central coordination server. All workers talk only to this.

| Endpoint | Purpose |
|----------|---------|
| `POST /api/machines/register` | Register a machine (idempotent) |
| `POST /api/machines/heartbeat` | Update last-seen timestamp |
| `GET  /api/machines?officeId=X` | List machines with online/offline status |
| `GET  /api/leadership/{officeId}` | Current leader, lease expiry, version |
| `POST /api/leadership/acquire` | Claim leadership (fails if lease is active) |
| `POST /api/leadership/renew` | Extend lease (only current leader can do this) |
| `POST /api/tasks/start` | Start a task (validates leader + version) |
| `POST /api/tasks/complete` | Mark task completed |
| `POST /api/tasks/fail` | Mark task failed |
| `GET  /api/tasks/{officeId}/history` | Task execution history |

### `RetailLeader.Worker` � .NET Background Worker Service

Runs on each machine. Three independent background services:

| Service | Interval | What it does |
|---------|----------|-------------|
| `HeartbeatService` | 5 s | Registers on startup, then sends heartbeats |
| `LeaderElectionService` | 10 s | Follower ? tries to acquire. Leader ? renews lease |
| `TaskExecutionService` | per task | If leader ? runs each configured task on its own timer |

**Machine name** defaults to `Environment.MachineName` (real hostname). Override via command line for local testing.

**Multi-task support** � each task has an independent interval and can be enabled/disabled:

```json
"Tasks": [
  { "TaskName": "DailyNetworkSync", "IntervalSeconds": 60,  "Enabled": true },
  { "TaskName": "InventoryCheck",   "IntervalSeconds": 300, "Enabled": true },
  { "TaskName": "PriceUpdate",      "IntervalSeconds": 120, "Enabled": true }
]
```

### `RetailLeader.UI` � React + Vite Dashboard

Live dashboard with three panels:

- **Leadership** � current leader name, lease expiry, fencing token version
- **Machines** � all registered machines with online/offline status; leader shown in amber
- **Task Executions** � history of which machine ran which task and when

---

## Failover Timeline

```
T+0s   POS-01 is leader (version 3), lease valid until T+10s
T+0s   POS-01 renews ? lease extended to T+20s
T+5s   POS-01 CRASHES � stops renewing
T+20s  Lease expires
T+20s  POS-02 election loop detects expired lease
T+20s  POS-02 calls POST /acquire ? SUCCESS (version 4)
T+20s  POS-02 is now leader, resumes tasks
```

**Worst-case failover time � lease duration + election poll interval (~10�20 s)**

---

## Running the Prototype

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/)

### Step 1 � Start the API

```powershell
cd RetailLeader.Api
dotnet run
# API available at http://localhost:5174
```

### Step 2 � Start the Dashboard

```powershell
cd RetailLeader.UI
npm install     # first time only
npm run dev
# Dashboard at http://localhost:5173
```

### Step 3 � Start Workers

```powershell
# Worker 1 (will auto-detect machine name, or override below)
cd RetailLeader.Worker
dotnet run --WorkerSettings:MachineName=POS-01

# Worker 2 (new terminal)
dotnet run --WorkerSettings:MachineName=POS-02

# Worker 3 (new terminal)
dotnet run --WorkerSettings:MachineName=POS-06
```

---

## Demo Script

### 1. Show the running system
Open http://localhost:5173 � point out the leader name, green online dots, task history with completed badges.

### 2. Simulate failover
Kill POS-01 (Ctrl+C in its terminal). On the dashboard:
- Leader dot turns red ? "No Active Leader"
- After ~10 seconds, POS-02 acquires leadership (version increments)
- POS-02 name highlights in amber � it is now the leader

### 3. Show task continuity
Task history shows executions from both POS-01 and POS-02, proving the system recovered and kept running without manual intervention.

### 4. Add a third machine mid-run
Start POS-06 while POS-02 is leader � it registers, appears online in the machines table, and waits as a standby ready to take over.

---

## Configuration Reference

**Worker** (`RetailLeader.Worker/appsettings.json`):

```json
{
  "WorkerSettings": {
    "MachineName": "",
    "OfficeId": "OFFICE-101",
    "MachineType": "Workstation",
    "IsEligible": true,
    "ApiBaseUrl": "http://localhost:5174",
    "HeartbeatIntervalSeconds": 5,
    "LeaseRenewalIntervalSeconds": 10,
    "Tasks": [
      { "TaskName": "DailyNetworkSync", "IntervalSeconds": 60,  "Enabled": true },
      { "TaskName": "InventoryCheck",   "IntervalSeconds": 300, "Enabled": true },
      { "TaskName": "PriceUpdate",      "IntervalSeconds": 120, "Enabled": true }
    ]
  }
}
```

> `MachineName: ""` ? falls back to `Environment.MachineName` (real hostname at runtime)

**Lease duration** (`RetailLeader.Api/Controllers/LeadershipController.cs`):
```csharp
private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(10);
```

---

## Database Schema

| Table | Key Fields |
|-------|-----------|
| `Machines` | MachineId, MachineName, OfficeId, MachineType, IsEligible, IsActive, LastHeartbeatUtc |
| `Leadership` | OfficeId (PK), LeaderMachineId, LeaseExpiresUtc, Version |
| `TaskExecutions` | TaskExecutionId, OfficeId, TaskName, LeaderMachineId, LeadershipVersion, Status, StartedUtc, CompletedUtc |

---

## Production Considerations

| Area | Recommendation |
|------|---------------|
| Database | Replace SQLite with SQL Server / PostgreSQL for concurrent writes and network access |
| Lease duration | Tune based on SLA � shorter = faster failover, more API traffic |
| Machine eligibility | Mark POS terminals as `IsEligible: false` so only back-office workstations compete for leadership |
| Monitoring | Add health checks, alerting on lease expiry gaps longer than expected |
| Security | Add API authentication � currently open for prototype purposes |

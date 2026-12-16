# Two-Machine Host/Client Development & Defense Workflow (`LAPTOP-329J1C6D`)

Status: **active** operational guide for developing VISTA on the client laptop while controlling `LAPTOP-329J1C6D` as the sole MariaDB host and standalone defense F5 machine.

---

## 1. Topology & Role Split

| Machine | Hostname / User | Role | What Runs Here |
| :--- | :--- | :--- | :--- |
| **Client Laptop (Dev)** | Current dev machine | Primary Antigravity workspace + network client | Git repo, `dotnet build`, offline unit tests, UI previews, client-side VISTA apps (`appsettings.json` -> host IP), and `scripts/remote/` orchestration. **Local XAMPP/MariaDB stopped & disabled** so zero `127.0.0.1` bleed occurs. |
| **Host Laptop (Server + Defense F5)** | `LAPTOP-329J1C6D` (`DepEd`) | Sole live MariaDB server + host test node + standalone defense F5 laptop | XAMPP MariaDB (`mysql` service, `Automatic`, `vista_central` + `vista_test`), Windows OpenSSH Server (`sshd`), interactive `VISTA_GuiBridge` Scheduled Task (`tools/vista-uia-cli/`), synced Git repo at `C:\dev\Agri_ERP_Accounting` (`appsettings.json` -> `127.0.0.1`), and `C:\VISTA_Host\`. |

---

## 2. Host Hardware & Software Prerequisites (`LAPTOP-329J1C6D`)

- **Power & Network:** Plugged into AC power, unlocked during interactive GUI troubleshooting, and connected to the same private Wi-Fi network (or Mobile Hotspot fallback) as the client laptop.
- **Automated by `scripts/remote/bootstrap_host.ps1`:**
  1. **Windows OpenSSH Server (`sshd`)** with Ed25519 key auth (`C:\ProgramData\ssh\administrators_authorized_keys`, `PubkeyAuthentication yes`; client enforces key-only via `-o BatchMode=yes` and `IdentitiesOnly yes`), PowerShell default shell, and inbound `TCP 22` firewall rule (`VISTA OpenSSH 22`).
  2. **Git for Windows** (`Git.Git` via `winget`) + **`.NET 10 SDK`** (`Microsoft.DotNet.SDK.10` via `winget`, which also provides `Microsoft.WindowsDesktop.App 10.x`).
  3. **XAMPP MariaDB** (`C:\xampp\mysql\bin\my.ini` hardened with `bind-address = 0.0.0.0`, `skip_name_resolve = 1`, `max_connect_errors = 10000`, `max_connections = 300`, `innodb_lock_wait_timeout = 5`, `default_time_zone = '+00:00'`, strict `sql_mode`, aligning with `db/my.vista.cnf` [which also documents `innodb_buffer_pool_size = 512M` and `innodb_flush_log_at_trx_commit = 1`]; inbound `TCP 3306` firewall rule `VISTA MariaDB 3306`; anonymous users removed; scoped `'vista_qa_admin'@'%'` created for `vista_test.*`, `vista_restore_test.*`, and `SELECT ON mysql.user`).
  4. **AC Sleep Disabled** (`standby-timeout-ac 0`, `hibernate-timeout-ac 0`) and **Interactive GUI Bridge** (`VISTA_GuiBridge` Scheduled Task under `DepEd`).
- **Manual Install Required for School Defense F5:**
  - Install **Visual Studio 2026 Community (v18.0 or later)** on `LAPTOP-329J1C6D` with the **`.NET desktop development`** workload (required by Microsoft to natively target `.NET 10` / `net10.0-windows` and `.slnx` solutions).

---

## 3. One-Time Onboarding (Zero-USB)

1. **Client Side (already automated by Antigravity):**
   ```powershell
   powershell -File scripts/remote/init_client_remote.ps1 -HostIp 192.168.100.14 -HostUser DepEd -HostName LAPTOP-329J1C6D
   ```
   This generates `~/.ssh/vista_host_ed25519`, writes the gitignored `scripts/remote/host_profile.local.json`, configures `~/.ssh/config` (`vista-host`), adds the `host` Git remote (`vista-host:C:/dev/Agri_ERP_Accounting`), stops/disables local XAMPP on the client, and prints the **Step 0** snippet.

2. **Step 0 on `LAPTOP-329J1C6D` (one-time paste):**
   Paste the ~12-line Step 0 PowerShell snippet into an **elevated PowerShell (Run as Administrator)** on `LAPTOP-329J1C6D`.

3. **Step 1 Remote Host Bootstrap (run by Antigravity from client over SSH):**
   Antigravity copies `scripts/remote/bootstrap_host.ps1` to `LAPTOP-329J1C6D` via `scp` and executes it over `ssh` (passing the public key and generated `vista_qa_admin` password), then syncs the Git repo, provisions `vista_test`, and verifies `Invoke-VistaHost.ps1 -HealthCheck`.

---

## 4. Daily Development & Troubleshooting Commands

- **Health & Pre-Defense Readiness (Host):**
  ```powershell
  powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHost.ps1 -HealthCheck
  powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHost.ps1 -DefenseReady
  ```
- **Sync Code + Host F5 Configs + Optional Host Build / `vista-uia-cli`:**
  ```powershell
  powershell -File scripts/remote/Sync-VistaHost.ps1 -SyncHostAppSettings
  powershell -File scripts/remote/Sync-VistaHost.ps1 -SyncHostAppSettings -BuildHost -DeployUiaCli
  ```
- **Provision / Seed / Query MariaDB on Host (`vista_test` is freely disposable; `vista_central` requires `-ConfirmCentralMutation`):**
  ```powershell
  powershell -File scripts/remote/Invoke-VistaHostDb.ps1 -Action Provision -Database vista_test -Recreate
  powershell -File scripts/remote/Invoke-VistaHostDb.ps1 -Action SeedDefense -Database vista_central -ConfirmCentralMutation
  ```
- **Run Live CUJ Suite or Stage QA from Client against Host `vista_test`:**
  ```powershell
  powershell -File scripts/remote/Test-VistaRemoteCuj.ps1 -Mode Cuj -Sync
  powershell -File scripts/remote/Test-VistaRemoteCuj.ps1 -Mode StageQa -Fixture pos_ready_vat -SkipPasswordRotation
  ```
- **Switch Client `appsettings.json` Target IP (e.g., Home Wi-Fi <-> Mobile Hotspot):**
  ```powershell
  powershell -File scripts/remote/Switch-VistaClientTarget.ps1 -HostIp 192.168.137.1
  ```
- **Interactive Host GUI Bridge (`LAPTOP-329J1C6D` desktop must be unlocked):**
  ```powershell
  powershell -File scripts/remote/Invoke-VistaHostGui.ps1 -LaunchApp VISTA.Accounting
  powershell -File scripts/remote/Invoke-VistaHostGui.ps1 -UiaArgs @('windows','--process','VISTA.Accounting')
  ```

---

## 5. Standalone School Defense F5 Checklist (`LAPTOP-329J1C6D` Only)

1. Run `powershell -File scripts/remote/Sync-VistaHost.ps1 -SyncHostAppSettings -BuildHost` before leaving home.
2. Optionally run `powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHostDb.ps1 -Action SeedDefense -Database vista_central -SkipPasswordRotation -ConfirmCentralMutation`.
3. Verify `powershell -ExecutionPolicy Bypass -File scripts/remote/Invoke-VistaHost.ps1 -DefenseReady` passes (`fail=0`).
4. At school on `LAPTOP-329J1C6D`, verify XAMPP `mysql` is Running, open any `.slnx` under `C:\dev\Agri_ERP_Accounting\src\` in **Visual Studio 2026 Community**, and press **F5** (all 4 `appsettings.json` files on the host stay pinned to `127.0.0.1`). See [`defense_demo_playbook.md`](defense_demo_playbook.md) for the timed 20-minute 3-evaluator script.

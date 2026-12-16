---
name: vista-remote-host
description: Operate, sync, diagnose, and run database/GUI workflows against the remote MariaDB & defense host (LAPTOP-329J1C6D) from this client laptop over OpenSSH. Use when checking host health, syncing code/F5 configs, provisioning or querying vista_test/vista_central, running remote CUJ/QA suites, switching host IP profiles, or driving the host interactive GUI bridge.
---

# VISTA Remote Host Operations (`LAPTOP-329J1C6D`)

This skill governs Antigravity's remote-control workflow between the **client dev laptop** (this workspace) and the **host laptop** (`LAPTOP-329J1C6D`, sole live MariaDB server + standalone defense F5 node).

See [`docs/plans/remote_host_workflow.md`](../../../docs/plans/remote_host_workflow.md) for the full topology, prerequisites, and onboarding runbook.

---

## 1. Non-Negotiable Guardrails

1. **Host Filesystem Scope:** Operate only inside `C:\dev\Agri_ERP_Accounting`, `C:\VISTA_Host\`, `C:\xampp\mysql\`, `VISTA*`/`OpenSSH*` firewall rules, and `VISTA_*` Scheduled Tasks on the host.
2. **`vista_central` Protection:** `vista_test` is freely disposable. Never run destructive `Provision`, `SeedDefense`, or mutating `Query` commands against `vista_central` without explicit user confirmation (`-ConfirmCentralMutation`).
3. **Zero Committed Secrets:** Never stage or commit [`scripts/remote/host_profile.local.json`](../../../scripts/remote/), `**/appsettings.json`, SSH private keys, or `artifacts/remote-captures/`.
4. **MariaDB `vista_qa_admin` Naming Invariant:** Remote CUJ/QA admin access uses `'vista_qa_admin'@'%'` (scoped to `vista_test.*`, `vista_restore_test.*`, and `SELECT ON mysql.user`). Never rename it to `vista_test_*`, because `AccountingDbContractTests` asserts exactly `4` `vista_test_%` rows in `mysql.user`.
5. **Local XAMPP Disabled on Client:** Keep local `127.0.0.1:3306` stopped/disabled on this client laptop so live DB tests and client apps always hit `LAPTOP-329J1C6D` over the network.

---

## 2. Script Reference (`scripts/remote/`)

| Script | Purpose |
| :--- | :--- |
| [`RemoteHostCommon.ps1`](../../../scripts/remote/RemoteHostCommon.ps1) | Shared profile loader, Base64 `-EncodedCommand` SSH runner, SCP helpers, `~/.ssh/config` manager. |
| [`init_client_remote.ps1`](../../../scripts/remote/init_client_remote.ps1) | Generates `~/.ssh/vista_host_ed25519`, creates `host_profile.local.json`, configures `vista-host` SSH alias & `host` Git remote, stops local XAMPP, prints Step 0 snippet. |
| [`bootstrap_host.ps1`](../../../scripts/remote/bootstrap_host.ps1) | Elevated one-time host bootstrap: OpenSSH Server, `Git.Git`, `Microsoft.DotNet.SDK.10`, XAMPP `my.ini` hardening, firewall, `vista_qa_admin`, AC power, `C:\dev\Agri_ERP_Accounting` Git target, `VISTA_GuiBridge` task. |
| [`Invoke-VistaHost.ps1`](../../../scripts/remote/Invoke-VistaHost.ps1) | Runs `-HealthCheck`, `-DefenseReady` (pre-flight check on `vista_central`/`vista_test`), `-Command`, or `-ScriptFile` on the host over SSH. |
| [`Sync-VistaHost.ps1`](../../../scripts/remote/Sync-VistaHost.ps1) | Pushes current Git branch to `host`, optionally syncs `127.0.0.1` F5 `appsettings.json` (`-SyncHostAppSettings`), builds on host (`-BuildHost`), or deploys `vista-uia-cli` (`-DeployUiaCli`). |
| [`Invoke-VistaHostDb.ps1`](../../../scripts/remote/Invoke-VistaHostDb.ps1) | Runs `provision_db.ps1`, `seed_defense_demo.ps1`, `SyncQaAdmin`, or ad-hoc SQL locally on the host as `root@127.0.0.1`. |
| [`Invoke-VistaHostGui.ps1`](../../../scripts/remote/Invoke-VistaHostGui.ps1) | Triggers `VISTA_GuiBridge` (Session 1 interactive desktop) to launch VISTA apps or run `vista-uia-cli` and pull screenshots to `artifacts/remote-captures/`. |
| [`Switch-VistaClientTarget.ps1`](../../../scripts/remote/Switch-VistaClientTarget.ps1) | Updates client `appsettings.json` (and `host_profile.local.json` + `~/.ssh/config` if `-HostIp` changes) and probes TCP 3306. |
| [`Test-VistaRemoteCuj.ps1`](../../../scripts/remote/Test-VistaRemoteCuj.ps1) | Provisions `vista_test` via SSH and runs [`scripts/test_all.ps1`](../../../scripts/test_all.ps1) `-IncludeCuj -SkipProvision` or [`scripts/qa/stage_qa.ps1`](../../../scripts/qa/stage_qa.ps1) `-SkipProvision` from the client against `LAPTOP-329J1C6D`. |

---

## 3. Troubleshooting Playbooks

- **SSH Timeout / DHCP IP Changed:** Ask the user for the current IPv4 shown on `LAPTOP-329J1C6D` (or check `ipconfig` on hotspot), then run `Switch-VistaClientTarget.ps1 -HostIp <new-ip>` to update `host_profile.local.json`, `~/.ssh/config`, and all 4 client `appsettings.json` files atomically.
- **MariaDB Connection Refused / Timeout:** Run `Invoke-VistaHost.ps1 -HealthCheck` to inspect `mysql` service status, `innodb_lock_wait_timeout`, `sql_mode`, `VISTA MariaDB 3306` firewall rule, and `mysql_error.log`.
- **Interactive GUI Bridge Says No Active Session:** `LAPTOP-329J1C6D` is at the lock screen or logged out. Ask the user to unlock `DepEd` on the host; CLI, DB, Git sync, and builds still work while locked.
- **Git Push Rejected (`updateInstead` dirty tree on host):** Inspect `Invoke-VistaHost.ps1 -Command "git -C C:\dev\Agri_ERP_Accounting status --short"`. Never discard unreviewed work silently; if only build artifacts or known temp edits exist, clean them before re-running `Sync-VistaHost.ps1`.

# Two-Laptop Defense Demo Deployment (2026-12-15)

Status: **active** for the professor's system check on 2026-12-15. Archive to `docs/archive/plans/2026-12-15_two_laptop_demo/` after the defense.

---

## 1. Topology

| Machine | Role | Executables |
| :--- | :--- | :--- |
| Extra laptop (owned) | DB host + 3 apps | MariaDB `vista_central`, `VISTA.Accounting`, `VISTA.Procurement`, `VISTA.PointOfSale` |
| Inventory group's laptop | Thin client | `VISTA.Inventory` |
| Room laptop | Tonight's test client only | Throwaway `VISTA.Inventory` copy; stays home |

Network: the host laptop runs a Windows Mobile Hotspot (host becomes `192.168.137.1`); the client joins it. Phone hotspot is the fallback if the Wi-Fi adapter cannot host. School Wi-Fi is not used because campus access points usually isolate clients.

The host must be the laptop the developer controls: if the group's laptop hosts, its sleep, disconnect, or shutdown kills all four apps.

## 2. Why no ZCode Remote devices

ZCode Remote devices manages servers, WSL distributions, and Docker containers. It does not install XAMPP or the .NET runtime, cannot click through installers, and would need setup on the Inventory group's laptop. The kit below replaces manual configuration with two scripts and a checklist.

## 3. Kit contents (`D:\VISTA_Demo_Kit`)

| Item | Purpose |
| :--- | :--- |
| `VISTA.Procurement\`, `VISTA.Inventory\`, `VISTA.PointOfSale\`, `VISTA.Accounting\` | Self-contained `win-x64` publishes; no .NET runtime install on target laptops |
| `db\vista_central.sql` | Seeded `mysqldump` snapshot (tables, views, triggers, routines) |
| `db\provision_grants.sql` | Combined grants from `db/05_grants.sql`, `db/06_gl_and_shifts.sql`, and `db/07_activity_logs.sql` with the four `vista_*` users and the exact passwords from each app's `appsettings.json` |
| `setup_host.ps1` | Verifies MariaDB, checks `my.ini` bind settings, opens inbound TCP 3306 (Private+Public), disables AC sleep, imports the dump and grants, verifies `Host='%'`, prints IPv4 addresses |
| `setup_client.ps1` | Rewrites only the `Server=` token in the app's `appsettings.json`, probes TCP 3306, optionally launches the exe |
| `CHECKLIST.md` | One-page runbook for the Inventory group's laptop |

Build the kit on the room laptop with `scripts/demo/prepare_demo_kit.ps1` (defaults: stage `C:\VISTA_Demo_Kit_Stage`, output `D:\VISTA_Demo_Kit`). The script publishes all four solutions, dumps the database, and copies to the external drive without deleting anything already on it.

## 4. Deployment notes

- `appsettings.json` is read from `AppContext.BaseDirectory` at startup (`src/VISTA.Inventory/VISTA.Inventory/Program.vb:156`); changing the server IP needs no rebuild.
- `db/05_grants.sql` already creates all four users at `Host='%'`, so no grant changes are needed for remote access.
- XAMPP's `my.ini` normally leaves `bind-address` commented, so MariaDB listens on all interfaces. `setup_host.ps1` warns if a localhost-only bind or `skip-networking` is active.
- Windows Firewall blocks inbound 3306 by default; the hotspot network is often classified Public, so the rule covers Private and Public.
- Copy the contents of the kit folder into a local folder on each target laptop (for example `C:\VISTA_Demo`) so that `C:\VISTA_Demo\setup_host.ps1` exists — do not nest the kit folder inside it. Run the scripts from that local copy. Do not run from the external drive; unplugging it mid-demo would kill the app.

## 5. Tonight (home)

1. On the room laptop: `powershell -File scripts/demo/prepare_demo_kit.ps1`.
2. Copy the kit contents into `C:\VISTA_Demo` on the extra laptop; copy the same contents into `C:\VISTA_Demo` on the room laptop as the test client.
3. On the extra laptop: start XAMPP MySQL, run `setup_host.ps1` as Administrator, confirm the PASS lines and `Host='%'`.
4. On the extra laptop: start the Mobile Hotspot; confirm `ipconfig` shows `192.168.137.1`; launch Accounting, Procurement, POS and log in.
5. On the room laptop: join the hotspot, run `setup_client.ps1 -Server 192.168.137.1 -App VISTA.Inventory -Launch`, log in.
6. Cross-machine smoke test: POS sale on the extra laptop -> stock movement visible in Inventory on the room laptop; then an Inventory adjustment -> visible in POS stock.
7. Re-run `setup_host.ps1 -SkipFirewall -SkipPower` to restore the clean seeded snapshot.

## 6. At school (arrive 30 minutes early)

1. Extra laptop: plug in, start MySQL, start the hotspot, confirm the IP.
2. Inventory laptop: join the hotspot, copy the kit contents into `C:\VISTA_Demo`, run `setup_client.ps1 -Server <host-ip> -App VISTA.Inventory -Launch` from that copy, log in.
3. Extra laptop: launch Accounting, Procurement, POS; log in.
4. Run one throwaway cross-machine transaction; reset the dump if it changes demo numbers.
5. Keep all four apps on the extra laptop as the fallback if the client laptop fails.

## 7. Demo order

Accounting (open) -> Procurement (PO) -> Inventory (receipt on the client laptop) -> POS (sale on the host) -> Accounting (GL/AR/AP update). The Inventory-on-the-other-laptop step is the point of the two-machine topology.

## 8. Contingency ladder

| Failure | Action |
| :--- | :--- |
| Hotspot unsupported | Phone hotspot; both laptops join it; use the host's DHCP address from `ipconfig` |
| TCP 3306 unreachable | Rerun `setup_host.ps1` as Administrator; check the firewall rule and network profile |
| Login denied | `SELECT User, Host FROM mysql.user WHERE User LIKE 'vista_%'`; any `localhost`-only row is the bug |
| MySQL stopped | XAMPP Control Panel -> Start MySQL; read `mysql_error.log` |
| Client laptop fails | Run `VISTA.Inventory` on the host; demo remains complete |
| Host laptop fails | Install XAMPP on the client from the installer kept on the drive, restore `db\vista_central.sql`, run `db\provision_grants.sql` |

## 9. Post-defense cleanup

- Delete `D:\VISTA_Demo_Kit` and `C:\VISTA_Demo_Kit_Stage`; the kit contains plaintext database passwords.
- Archive this plan per `GEMINI.md` plan-archival rules.

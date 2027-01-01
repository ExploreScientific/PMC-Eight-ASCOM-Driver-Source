# Testing the meridian sync fix

> Written while the fix was developed in Wes McDonald's working repository, where it was commit `d0ef2b3` on top of `wifi-fix` (identical to this repo's `main` at 6.0.0.3). Here the fix is the change to `Driver.vb` in the same pull request as this file. The flip-test bench (Cider sky simulator, `alpaca_flip_test.py`) is Wes's and is not part of this repository.

How to test the fix for the meridian sync flip: after a sync near the meridian, the next GoTo swung the mount upside down.

- **The fix:** the change to `Driver.vb` that comes with this file (change log entry 01-JAN-2027; commit `d0ef2b3` in Wes's working repository).
- **What it changes:** `SyncToTarget` in `Driver.vb`. A sync now keeps the pier the tube is physically on, read from the DEC motor count, and folds RA for that same pier. A sync that would move RA more than 1 hour or DEC more than 10° is refused, logged, and nothing is written. Slews are unchanged.
- **How the same fix was proven before:** on 2026-12-07 the ESP32 firmware (ES3.59.2, ES5.0.63) and Nigel Dunmore's v3.2.1 passed the Cider flip test in section 3, north and south, with 0 swings. This driver gets the same test.

The tests go in this order: the offline check, then ConformU, then the Cider flip test on the mount. Stop at the first failure.

## 1. Offline check (no mount, no install)

`tools/SyncFoldCheck` copies the driver's own conversion functions out of `Driver.vb` word for word, then runs them against a stub mount. It covers both hemispheres and both piers, with targets a few minutes either side of the meridian.

1. Check out the branch with the fix.
2. Run `python tools/SyncFoldCheck/run.py` from the repo root. It needs the .NET SDK (`dotnet` on PATH).
3. **Pass:** every check passes (124 when the fix was written) and the exit code is 0.

It checks three things:

- The sync keeps the sign of the current DEC count, so the pier is kept.
- The written counts read back through `MotorCounts_to_RA` and `MotorCounts_to_DEC` to the synced coordinates.
- A sync beyond the 1 h / 10° limits is refused.

## 2. Build, install and ConformU

1. Build `PMC8_DRV1.sln` in Visual Studio (Release) from the branch with the fix.
2. Register or install the driver as you normally do for a test build.
3. Run ConformU's Telescope test against the mount.
4. **Pass:** no new failures compared with a ConformU run of the current driver (6.0.0.3 without the fix). Keep both reports.

ConformU syncs only close to the current position, so it should never trip the backstop. If it logs "SyncToTarget refused", report it: that would mean the backstop is too tight.

## 3. The Cider flip test on the mount

This is the test that proved the firmware fix. An ASIAIR-style script runs the whole sequence with no human steps:

1. GoTo a target east of the meridian.
2. Track, then stop just before the meridian.
3. Wait until just after the meridian, then GoTo the target again. That GoTo is the flip.
4. Expose, solve, sync and re-centre, up to two rounds.

Cider draws the sky where the tube really points, and astrometry.net solves Cider's frames. Cider's cone error of −1800″ puts the post-flip solve about 2.5 minutes across the meridian from the tube. On the old driver, that wrong-side sync writes counts for the other pier, and the re-centre GoTo swings the mount over.

**It moves the mount.** Be at the mount, with the tube clear of the tripod legs and cables, and ready to stop it.

### What you need

- **The flip script:** `alpaca_flip_test.py`, from Wes's test bench (not in this repository; ask Wes). It runs in Windows Python with astropy and numpy.
- **The solver:** astrometry.net `solve-field` in WSL Ubuntu, as on 2026-12-07.
- **Cider:** built from `main` (Detect sync is merged there), on port 11112. Leave **Detect sync** on. This driver writes a sync into the P1's counts, and Detect sync keeps Cider's sky physical across that. Build and test need the .NET 8 runtime; with only a newer SDK installed, set `DOTNET_ROLL_FORWARD=Major`. If port 11112 answers 503, Windows has a URL reservation for it: start Cider with `--bind 0.0.0.0`.
- **An Alpaca front for the driver:** the script is an Alpaca client and this driver is a 32-bit COM driver. Either:
  - `tools/alpaca-bridge.ps1` in this repo (used on 2027-01-01). It serves the driver as Alpaca telescope 0 on `127.0.0.1:11111` and logs every PUT to `bridge.log` beside it. Run it in **32-bit** PowerShell: `C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -ExecutionPolicy Bypass -File tools\alpaca-bridge.ps1`. Stop it with Ctrl+C when done, which releases the driver and the COM port.
  - or ASCOM Remote Server, **32-bit** (`C:\Program Files\ASCOM\RemoteServer\32bit\RemoteServer.exe`), with `ASCOM.ES_PMC8.Telescope` as telescope device 0 on port 11111.

### Set up

1. **Driver settings:**
   - Connection: serial (COM port, 115200) was used on 2027-01-01. Wi-Fi TCP also works: the mount's IP, port **85** (the native ESP32 firmware answers ES on 85; 54372 is for esp-at only).
   - Site: match the script's `--lat` / `--lon`, and the ESP32's site (see below).
   - Trace: turn trace logging on if you want the `SyncToTarget` lines in section 4.
2. **Start the Alpaca front** (above). The driver's URL is then `http://127.0.0.1:11111/api/v1/telescope/0`.
3. **Cider:** Mount report host `127.0.0.1`, port `11111` (its default), so Cider follows the driver under test, as a camera app does in the field. Its site must match the driver's. The script sets the cone and polar errors itself (`--cone`, `--pa`).
4. **One client only.** Close everything else that talks to the mount: Envision, SkySafari, other drivers. **Envision in particular:** when it opens it pushes its own site and time to the ESP32. On 2027-01-01 that turned the ESP32's southern readout into a northern one partway through a run and spoiled the referee. The script reads the mount's own Alpaca at `http://<mount-ip>:11111` as the physical-pier referee, read only, so the ESP32's site must match the driver's for the whole run.

### Run

Dry run first (no motion). It solves one Cider frame and stops at the first GoTo:

```
python alpaca_flip_test.py --driver http://127.0.0.1:11111/api/v1/telescope/0 --alpaca http://<mount-ip>:11111 --cider http://127.0.0.1:11112 --lat <lat> --lon <lon>
```

Then the full run, north:

```
python alpaca_flip_test.py --driver http://127.0.0.1:11111/api/v1/telescope/0 --alpaca http://<mount-ip>:11111 --cider http://127.0.0.1:11112 --lat <lat> --lon <lon> --go --pa 0.5,0.5 --cone -1800 --lead 3 --stop-before 1 --after 1 --tries 2 --retry-sync 6 --retry-every 60
```

It takes about 6 minutes. Run it on the build with the fix; it is expected to **pass**.

A baseline run of the old driver (6.0.0.3 without the fix) is not needed: the bug in it is known and reproduced (INDI 2026-12-06, the same fold rule). Run one only if you want to see the test catch it on this driver; it is expected to swing.

### Pass when

The run ends with a SYNC SUMMARY and a swing count. Each sync logs a SYNC SIDE line (WRONG-SIDE or same side) and whether the driver handled it.

- At least one sync is marked **WRONG-SIDE**, and the driver kept the pier.
- The swing count is **0**: no re-centre GoTo changed the pier.
- The final solve is within 1′ of the target (the default `--tolerance`).

If no WRONG-SIDE sync came up, the run proves nothing. Check the cone sign: −1800″ sets the trap in the north, +1800″ in the south.

A re-centre that does not swing is a few seconds long (2–5 s on 2027-01-01). A swing is a slew as long as the flip itself (about 80–100 s).

### Southern hemisphere

1. **P1 to Southern.** `ESH!` is a **toggle**, not "set Southern", so read first:
   - Send `ESGi!`. The 14th character of the reply (index 13, counting the `E` as 0) is **1** for Northern, **0** for Southern.
   - If it is 1, send `ESH!` once. The reply is `ESH0!` followed by the word `Southern`.
   - Send `ESB!` to restart the P1 so the setting takes full effect. No power cycle is needed. The ESP32 restarts with it, so set its clock again (the script's start or any client that sets `UTCDate`).
   - Send `ESGi!` again and check the 14th character is now 0.
2. **Site, southern, in all four places:** the driver profile (`Site Latitude`), the ESP32 (`PUT sitelatitude`), Cider (its alignment panel, or `POST /panel/alignment` with `Latitude=`), and the script's `--lat`. Clear Cider's sync offsets after the switch (the script does this at its start).
3. **Run** with `--cone +1800` and a negative `--lat`. Keep Envision closed.
4. **Afterwards:** send `ESH!` once more (reply `ESH1!` `Northern`) and `ESB!`, and set the four sites back to the north.

**Pier names in the south.** The driver and the ESP32 report opposite `SideOfPier` values in the south (they agree in the north), so on a southern run the script prints "MIS-HANDLED" for a wrong-side sync even when nothing moved. Judge a southern run by the swing count and the re-centre times, and if in doubt read the raw DEC count (`ESGp1!`): its sign is the physical pier and must not change across a sync.

## 4. Read the logs

- **Run folder:** `C:\flip-runs\<time>-alpaca\` holds every step, the driver's report, the mount's own Alpaca report and Cider's sync offsets. A wrong-pier sync shows exactly where it happened.
- **Driver trace log:** every sync writes one `SyncToTarget` line with:
  - the target and the local sidereal time
  - the current and new motor counts, and the difference between them
  - which pier was kept, for example `DEC count >= 0 (ASCOM pierWest), pier kept`

  A refused sync adds a `REFUSED, nothing written` line with the reason.
- **Cider's sync count:** ignore the 0.3′ "sync" Cider logs at the end of a GoTo. It is the driver's own correction GoTo, not a client sync.

## Results

Record one row per run, newest first.

| Date | Tester | Build (commit) | Offline | ConformU | Flip test, north | Flip test, south | Run folder | Notes |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 2027-01-01 | Claude, bench board | `d0ef2b3` (fix) | 124/124 pass | North: sync tests pass, run stopped early (host memory). South: not needed | **Pass**: 2 wrong-side, 0 swings, 0.03′ | **Pass**: 2 wrong-side, 0 swings, 0.03′ | `20270101-105429-alpaca` (north), `20270101-112611-alpaca` (south) | Serial COM7, `tools/alpaca-bridge.ps1`, Cider `main` 02ec081, no motors fitted. Logs and details in `SYNC-PIER-FIX-TESTING.md` section 3 and `flip-runs/` |

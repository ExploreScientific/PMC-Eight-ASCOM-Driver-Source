# Meridian sync-flip fix: test report

> Written while the fix was developed in Wes McDonald's working repository, where it was commit `d0ef2b3` on top of `wifi-fix` (identical to this repo's `main` at 6.0.0.3). Here the fix is the change to `Driver.vb` in the same pull request as this file. The flip-test bench (Cider sky simulator, `alpaca_flip_test.py`) is Wes's and is not part of this repository.

As of 2027-01-01

This report records the testing of the meridian sync pier fix in `Driver.vb` (see the 01-JAN-2027 entry in its change log). How to repeat the tests is in `TESTING-MERIDIAN-SYNC.md` next to this file.

## Status

| Check | Result |
| --- | --- |
| Fold logic explained before the change | Done |
| Offline: near HA = 0, both piers, both hemispheres | **Pass** |
| Offline: sync more than 1 h / 10° away refused | **Pass** |
| Build (VS 2022 Build Tools, Release) | **Pass**, clean |
| ConformU Telescope on the mount | **Sync tests pass.** The run stopped at 10:43, before the end (see below) |
| Mount: Cider flip test, north (cone −1800″) | **Pass**: 2 wrong-side syncs, 0 swings, final 0.03′ (section 3) |
| Mount: Cider flip test, south (cone +1800″) | **Pass**: 2 wrong-side syncs, 0 swings, final 0.03′ (section 3) |
| Mount: mirror case (wrong side before the flip as well as after) | **Pass**: came up on its own in both runs |
| Mount: normal sync far from the meridian | ConformU's sync tests cover this, and they pass |
| Mount: backstop (sync more than 1 h / 10° away) | Not triggered on the bench; offline only |
| Mount: near the pole (DEC within 1°) | Not run on the bench; offline only |
| ConformU, southern site | Not needed (owner's decision, 2027-01-01): the flip tests in section 3 cover the south |

## 1. Offline check

Run with `python tools/SyncFoldCheck/run.py`. The script copies the driver's own conversion functions from `Driver.vb` word for word, compiles them against a stub mount and runs the scenarios. There is no COM server, serial port or install involved.

Setup: G-11 counts (4,608,000), LST 10 h, latitude +40 and −35, and ScottyMount at both latitudes.

Scenarios:

| Case | What it shows |
| --- | --- |
| Tracked past the meridian, solve just west (HA +0.017 h) | pier kept |
| Just after a flip, solve just east (HA −0.05 h) | pier kept |
| Mirror cases, both piers | pier kept |
| Normal sync at HA ±3 h | identical counts to the old code |
| RA wrap at HA ±12 h | delta taken the short way round |
| Near the pole (DEC ±89.5°), solve across the meridian | pier kept |
| 1.5 h of RA, or 12° of DEC, away | refused |
| 59 min of RA and 9.9° of DEC away | accepted |
| ScottyMount | unchanged from the old code; 2 h sync refused |

For each accepted sync, the check confirms three things:
- the DEC count keeps its sign, so the pier is unchanged;
- RA and DEC round-trip through `MotorCounts_to_RA` and `MotorCounts_to_DEC` to the target, within 0.05 s of RA and 1″ of DEC;
- the delta is within the backstop.

For each near-meridian case, it also confirms that the **old** sync would have flipped the pier.

Result: **124 passed, 0 failed.** The first draft of the fix failed every southern case, with RA off by about 12 h: the DEC-sign-to-RA-fold pairing is reversed in the south. The check caught it, and it was fixed before the fix was published.

## 2. ConformU on the mount

**Setup**

| Item | Value |
| --- | --- |
| Mount | iEXOS-200 on serial COM7, 115200 baud |
| Driver profile | Explore Scientific iEXOS-200, 5,760,000 counts per axis, WiFi off |
| Site | Profile default (lat 33.94°, north) |
| Driver | ES_PMC8 6.0.0.3 with the fix (`d0ef2b3`), installed in `Common Files\ASCOM\Telescope` |
| ConformU | 4.5.0, 32-bit (the driver is registered as 32-bit COM only) |
| ConformU settings | The user's settings with the device switched to COM `ASCOM.ES_PMC8.Telescope`; all Telescope tests on |
| Started | 10:03 local |

The ConformU log and results file (`ES_PMC8-sync-fix-2027-01-01.log`, `.results.json`) are kept by Wes and are available on request.

**Sync results**

| Test | Result |
| --- | --- |
| Slew to the start position (RA 13:59:44, DEC +16:58) | OK |
| `SyncToCoordinates` to −4 min RA, −1° DEC | OK. Position reads back within ±10.5″, and the target properties match |
| Slew back, then sync to the reversed offset (+4 min, +1°) | OK |
| Bad coordinates (RA −1 h / 25 h, DEC ±100°) | Correctly rejected |
| `SyncToTarget`: the same pair of syncs, then bad targets | OK |
| `SyncToAltAz`: sync, then bad coordinates | OK |

The backstop did not get in the way of ConformU's syncs. That was expected: the same limits pass ConformU on the ESP32 Alpaca driver.

**Other issues**

| Test | Result | Related to the fix? |
| --- | --- | --- |
| `AxisRate:Primary` and `AxisRate:Secondary` | ISSUE: overlapping axis rates | No |

**Run stopped early.** The host PC ran low on memory at 10:43, and Claude Code stopped the background ConformU process. This had nothing to do with the driver. By then ConformU had finished:
- every sync test (all OK);
- the `SideOfPier` write test, including a commanded pier flip (OK).

It was partway through the `SideOfPier` read slews. Park and the later tests never ran. There were 2 issues, both the AxisRate overlap above, and no errors. To rerun the whole suite, free up memory first, or start ConformU from its own window.

## 3. Cider flip test on the mount (2027-01-01)

This is the test that proves the fix: ConformU never syncs near the meridian. It is the same test that proved the ESP32 Alpaca fix on 2026-12-07 (`alpaca_flip_test.py` on Wes's bench; procedure in `TESTING-MERIDIAN-SYNC.md`). Cider's cone error puts a solve a few minutes back across the meridian from the tube, the script syncs to it, then re-centres with a GoTo. With the bug, that GoTo swings the mount to the other pier.

**Setup**

| Item | Value |
| --- | --- |
| Mount | Bench board on serial COM7, P1 firmware 20A02.2.0.1.bt, **no motors fitted** (counts move, nothing turns) |
| Driver | ES_PMC8 with the fix (`d0ef2b3`), profile as in section 2 |
| Alpaca front for the driver | `tools/alpaca-bridge.ps1`, 32-bit PowerShell, 127.0.0.1:11111. It stands in for ASCOM Remote Server |
| Physical-pier referee | The ESP32's own Alpaca (ES3.61.3, 192.168.68.50), read only |
| Cider | `main` at 02ec081 (detect sync merged), Windows build, port 11112, Detect sync on, polar error 0.5° / 0.5° |
| Solver | astrometry.net `solve-field` in WSL |
| Script options | `--go --pa 0.5,0.5 --lead 3 --stop-before 1 --after 1 --tries 2 --retry-sync 6 --retry-every 60`, cone as below |
| Driver trace | Off (profile `Trace Level False`), so there are no `SyncToTarget` trace lines. The evidence is the driver's reported pier, the swing check and the raw counts |

**Results**

| Run | Site | Cone | Wrong-side syncs | Driver pier across each sync | Re-centre GoTos | Swings | Final | Log |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 10:54 | North | −1800″ | 2 (east side, then after the flip) | W → W, E → E | 4.5 s, 5.0 s, 2.4 s | **0** | 0.03′ | `flip-runs/20270101-105429-alpaca-north.log` |
| 11:26 | South | +1800″ | 2 (east side, then after the flip) | unchanged both times | 4.6 s, 4.5 s, 2.4 s | **0** | 0.03′ | `flip-runs/20270101-112611-alpaca-south.log` |
| 11:09 | South | +1800″ | 1 | unchanged | 4.9 s, 2.4 s | 0 | 0.02′ | `flip-runs/20270101-110907-alpaca-south-disturbed.log`: **referee spoiled**, see below |

A swing would be a slew of about 100 s, like the flip GoTos (77–104 s). Every re-centre was under 5 s.

**Correction to the pass criteria written before the run.** The old section 3 expected the cone −1800″ wrong-side sync to be **refused**. That was wrong. Folded on the tube's pier, that sync is a correction of about 30′, well inside the 1 h / 10° backstop, so it is **taken**, and it should be. The backstop is for syncs that are far off, and it was not triggered on the bench.

**Southern setup.** P1 switched with `ESH!` (a toggle; read `ESGi!` first, the 14th character is 1 for north and 0 for south), then restarted with `ESB!`, so no power cycle is needed. The ESP32, the driver profile and Cider were all set to the southern latitude. The P1 restart also restarts the ESP32, so its clock needs setting again afterwards.

**Notes from the southern runs**
- **The first southern run's referee was spoiled.** At 11:11 Envision opened and pushed its own (northern) site to the ESP32. From then on the ESP32 computed northern coordinates from southern counts: DEC read −30 instead of +30, and its RA drifted from the driver's. The driver was unaffected. The raw counts after the run (DEC +1,920,000 = +120° from the pole, the same pier as before the sync) and the short re-centres still show the sync was right. The rerun at 11:26, with Envision closed, was clean: the ESP32 and the driver agreed on RA and DEC throughout. This is not an ES3 firmware bug.
- **The driver and the ESP32 name the pier oppositely in the south.** They agree in the north. In the south the driver says W where the ESP32 says E, and the other way round, for the whole run, and neither changes at a sync. That is why the script prints "MIS-HANDLED" on the southern wrong-side syncs even though nothing swung. The driver's southern `SideOfPier` is deliberate (change log 19-Feb-2026, "per ASCOM convention") and passed ConformU then. Which of the two matches ASCOM is left open; it does not affect the fix.

## Afterwards

The driver profile was changed for these runs (serial COM7, iEXOS-200), so put your own connection and mount type back afterwards. For the southern runs the profile's site latitude is also southern, and the P1 is set to Southern; both need setting back to the north.

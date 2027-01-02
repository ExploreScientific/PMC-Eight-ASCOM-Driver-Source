# Release Notes

## Unreleased

Setup dialog and About box dates, from Wes McDonald.

- **Fixed: the build date on the setup dialog and About box was stale.** It was hard-coded as `2026 02 15`. A new `GenerateBuildDate` MSBuild target writes the build date into `obj\<Config>\BuildDate.g.vb` before compiling, and both forms read it when they open. Every build, including the installer build, now shows the day it was built.
- **Copyright years brought up to date.** Setup dialog and About box: 2013-2026 → 2013-2027. `AssemblyCopyright`: 2016 → 2013-2027.
- **Unchanged:** `Driver.vb`, the version (`6.0.0.4`), and the `SkipAscomRegistration` packaging switch.

## 6.0.0.4

Meridian sync correction from Wes McDonald, merged in [pull request #4](https://github.com/ExploreScientific/PMC-Eight-ASCOM-Driver-Source/pull/4).

- **Fixed: a sync near the meridian could flip the mount.** `SyncToTarget` chose the pier from the plate solve's hour angle. When a solve landed a few minutes across the meridian from the tube, which is common just after a meridian flip, the sync wrote motor counts for the other pier, and the next GoTo swung the mount over. ASIAIR, NINA and SGP re-centring hit this.
- **Sync now keeps the pier the tube is on.** It reads it from the current DEC motor count, then folds RA and DEC for that pier. This is the same rule as the ESP32 Alpaca firmware and Nigel Dunmore's ES_PMC8_ALPACA v3.2.1.
- **New backstop.** A sync that would move RA more than 1 h or DEC more than 10° is refused, and nothing is written.
- **Unchanged:** slews, `SideOfPier` and `DestinationSideOfPier`.
- **Tests:** `tools/SyncFoldCheck` is an offline check (124/124). The results and the procedure are in `docs/meridian-sync-fix/`.

Installer asset:

```text
ExploreScientific-PMC-Eight-ASCOM-Driver-6.0.0.4-Setup.exe
```

The driver assembly and installer version are both `6.0.0.4`. The published executable promotes the exact staged installer from the successful [Windows build](https://github.com/ExploreScientific/PMC-Eight-ASCOM-Driver-Source/actions/runs/53172131784), renamed to the standard release filename without changing its bytes.

Verification: 124 offline checks passed; the Release driver build completed with zero warnings and zero errors; Inno Setup 6.2.2 compilation and extracted-payload checks passed. Installation and physical mount tests were not repeated in this release preparation. The author's recorded flip tests used a controller board with no motors fitted, and the complete ConformU run was not finished.

Installer SHA256: `0fb3ebb0ca834e81892d085b573e66052c66c502cd1223349448156857abc244`.

## 6.0.0.3

Syncs Wes McDonald's WiFi/TCP pacing fix from the public `wifi-fix` branch.

This release provides:

- Re-enabled a measured 25 ms post-reply delay in the WiFi command path to avoid dropped commands when polling over TCP.
- Driver assembly version bump from `6.0.0.2` to `6.0.0.3`.
- Installer metadata bump from `6.0.0.2` to `6.0.0.3`.

Installer asset:

```text
ExploreScientific-PMC-Eight-ASCOM-Driver-6.0.0.3-Setup.exe
```

Driver assembly version:

```text
6.0.0.3
```

## 6.0.0.2

Initial Explore Scientific public GitHub release packaging for the PMC-Eight ASCOM driver.

This release provides:

- Rebuilt `ASCOM.ES_PMC8.Telescope.dll` from the current source tree.
- A repeatable Inno Setup installer script using repo-local paths.
- The same PMC-Eight support utility payload carried by the current installer package.
- Updated the bundled UFCT payload to match the current public Explore Scientific UFCT ZIP package.
- Updated bundled PMC-Eight firmware binary from `20A01.4.4.binary` to `20A02.1.8.3.bt.binary`.
- Removed installer source-file payload; source is distributed through GitHub instead of being copied into customer installations.
- Clean release build path that does not require administrator rights during compilation.

Installer asset:

```text
ExploreScientific-PMC-Eight-ASCOM-Driver-6.0.0.2-Setup.exe
```

Driver assembly version:

```text
6.0.0.2
```

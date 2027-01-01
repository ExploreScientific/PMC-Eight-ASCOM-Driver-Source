"""Refresh the November 2026 Quickstart bundle with the approved ASCOM release."""
from pathlib import Path
import copy
import hashlib
import json
import sys
import zipfile

ROOT = Path(sys.argv[1] if len(sys.argv) > 1 else '.')
EXE = 'ExploreScientific-PMC-Eight-ASCOM-Driver-6.0.0.4-Setup.exe'
OLD_EXE = EXE.replace('6.0.0.4', '6.0.0.3')
EXE_SHA = '0fb3ebb0ca834e81892d085b573e66052c66c502cd1223349448156857abc244'
BASE_SHA = '318bf9b6d06954a6a587e4ee05e73d9ff34f12e6e3a6dba9e621ba91ebecd3b0'
REPORT_SHA = '32929f907ccd12ad77c72932d2fa084a558d35afabfc9b7e60e31c9c58463d35'
PREFIX = 'Windows/ASCOM-Driver/'
sha = lambda b: hashlib.sha256(b).hexdigest()
original = (ROOT / 'original.zip').read_bytes()
assert sha(original) == BASE_SHA, 'Unexpected starting Quickstart ZIP'
installer = (ROOT / EXE).read_bytes()
assert sha(installer) == EXE_SHA and len(installer) == 4589245
report = (ROOT / 'BUILD-REPORT-6.0.0.4.md').read_bytes()
assert sha(report) == REPORT_SHA
with zipfile.ZipFile(ROOT / 'original.zip') as z:
    assert z.testzip() is None
    assert len(z.namelist()) == len(set(z.namelist()))
    infos = {i.filename: i for i in z.infolist()}
    before = {n: z.read(n) for n in z.namelist() if not n.endswith('/')}
for line in before['CHECKSUMS-SHA256.txt'].decode().splitlines():
    digest, name = line.split('  ', 1)
    assert sha(before[name]) == digest, name
assert len(before['CHECKSUMS-SHA256.txt'].decode().splitlines()) == len(before) - 1
data = dict(before)
del data[PREFIX + OLD_EXE]
data[PREFIX + EXE] = installer
readme = data['README.md'].decode('utf-8-sig')
readme = readme.replace('Package date: 2026-11-20', 'Package date: 2027-01-01')
readme = readme.replace('ASCOM driver installer **6.0.0.3**', 'ASCOM driver installer **6.0.0.4**')
readme = readme.replace('This convenience bundle includes current public PMC-Eight drivers,', 'This convenience bundle includes the PMC-Eight ASCOM driver 6.0.0.4,')
readme = readme.replace('## Retained current packages', '''## ASCOM 6.0.0.4 update

Wes McDonald's meridian sync correction keeps the mount's current pier side during a plate-solve sync near the meridian, preventing the sync from selecting the other pier and causing an unwanted subsequent flip. Excessive sync corrections are rejected, and diagnostic logging is improved. The previous Wi-Fi/TCP pacing fix is retained.

Install the ASCOM Platform first, close connected astronomy applications, then run the installer in Windows/ASCOM-Driver/ with administrator rights. Review that folder's README.md, RELEASE_NOTES.md and BUILD-REPORT-6.0.0.4.md. No controller firmware update is required for this correction. This Windows ASCOM update does not change the bundled Alpaca or INDI drivers, including the INDI driver used by ASIAIR.

## Retained current packages''')
data['README.md'] = readme.encode()
data[PREFIX + 'README.md'] = f'''# PMC-Eight Windows ASCOM driver 6.0.0.4

Package refreshed January 1, 2027. Driver correction by Wes McDonald, merged in pull request #4.

## Install or upgrade

1. Install the required ASCOM Platform from https://ascom-standards.org/Downloads/Index.htm first.
2. Close astronomy applications and disconnect them from the mount. Record your existing driver connection and mount settings before an upgrade.
3. Verify the installer with the SHA256SUMS.txt in this folder. In PowerShell: `Get-FileHash ./{EXE} -Algorithm SHA256`.
4. Run {EXE} with administrator rights. The installer SHA-256 must be `{EXE_SHA}`.
5. Reopen your astronomy application, select the PMC-Eight ASCOM driver and confirm your mount model and connection settings before use.

The correction addresses sync handling in the Windows ASCOM driver. No controller firmware update is required. It does not update Alpaca, INDI or the INDI driver supplied with ASIAIR.

## Included documentation and support utilities

RELEASE_NOTES.md describes this correction and its limits. BUILD-REPORT-6.0.0.4.md records the original driver build and validation. The installer is byte-for-byte identical to the official 6.0.0.4 release asset; it was not rebuilt for this bundle.

The installer retains its bundled support utilities and support firmware. Its bundled UFCT is the older 1.3 version. The separately packaged Windows/UFCT/PMC-Eight-UFCT.exe in this Quickstart bundle remains version 2.1. Firmware and configuration utilities are optional support tools; installing the driver does not require flashing firmware. Historical notes under Windows/Support-Utilities/ describe their original versions.

Official release: https://github.com/ExploreScientific/PMC-Eight-ASCOM-Driver-Source/releases/tag/v6.0.0.4
Source and pull request: https://github.com/ExploreScientific/PMC-Eight-ASCOM-Driver-Source/pull/4
'''.encode()
data[PREFIX + 'RELEASE_NOTES.md'] = b'''# PMC-Eight ASCOM driver 6.0.0.4

Released January 1, 2027. Meridian sync correction by Wes McDonald (pull request #4).

- Keeps the mount's current pier side, derived from DEC motor counts, when applying a plate-solve sync near the meridian. This prevents a solve just across the meridian from selecting the opposite pier and causing an unwanted subsequent flip.
- Rejects a sync correction greater than 1 hour in RA or 10 degrees in DEC before writing any motor counts.
- Adds diagnostic logging for sync handling.
- Retains the Wi-Fi/TCP pacing fix from 6.0.0.3.
- Slew logic, SideOfPier and DestinationSideOfPier behavior are unchanged.

Scope: Windows ASCOM driver only. The Alpaca and INDI packages are unchanged. ASIAIR uses its own INDI path; this Windows installer does not update it. No controller firmware update is required for this correction.

Validation: the release passed 124 offline checks, a Release build with zero warnings/errors, Inno Setup compilation and extracted-payload verification. Installation and physical-mount tests were not repeated during this release preparation or Quickstart refresh. The author's recorded flip checks used a controller board with no motors fitted; the complete ConformU run was not finished. See BUILD-REPORT-6.0.0.4.md for build provenance.
'''
data[PREFIX + 'BUILD-REPORT-6.0.0.4.md'] = report
data[PREFIX + 'SHA256SUMS.txt'] = ''.join(f'{sha(data[n])}  {n[len(PREFIX):]}\n' for n in sorted(data) if n.startswith(PREFIX) and n != PREFIX + 'SHA256SUMS.txt').encode()
inventory = sorted(n for n in data if n not in {'MANIFEST.md', 'CHECKSUMS-SHA256.txt'})
data['MANIFEST.md'] = ('# PMC-Eight Quickstart manifest\n\nGenerated 2027-01-01. Payload inventory; checksums additionally cover this manifest.\n\n| Path | Bytes | SHA256 |\n|---|---:|---|\n' + ''.join(f'| {n} | {len(data[n])} | {sha(data[n])} |\n' for n in inventory)).encode()
data['CHECKSUMS-SHA256.txt'] = ''.join(f'{sha(data[n])}  {n}\n' for n in sorted(data) if n != 'CHECKSUMS-SHA256.txt').encode()
expected_changed = {'README.md','MANIFEST.md','CHECKSUMS-SHA256.txt',PREFIX + 'SHA256SUMS.txt'}
changed = {n for n in before.keys() & data.keys() if before[n] != data[n]}
assert changed == expected_changed, changed
assert before.keys() - data.keys() == {PREFIX + OLD_EXE}
assert data.keys() - before.keys() == {PREFIX + EXE,PREFIX+'README.md',PREFIX+'RELEASE_NOTES.md',PREFIX+'BUILD-REPORT-6.0.0.4.md'}
out = ROOT / 'out'
out.mkdir(exist_ok=True)
zip_path = out / 'PMC-Eight-Quickstart-Software-Package.zip'
with zipfile.ZipFile(zip_path, 'w', compression=zipfile.ZIP_STORED) as z:
    for n in sorted(data):
        info = copy.copy(infos[n]) if n in infos and before.get(n) == data[n] else zipfile.ZipInfo(n, (2027,1,1,0,0,0))
        info.compress_type = zipfile.ZIP_STORED
        z.writestr(info, data[n])
with zipfile.ZipFile(zip_path) as z:
    assert z.testzip() is None
    assert set(z.namelist()) == set(data)
    for n, b in data.items(): assert z.read(n) == b, n
    for line in z.read('CHECKSUMS-SHA256.txt').decode().splitlines():
        digest, n = line.split('  ', 1)
        assert sha(z.read(n)) == digest, n
    for line in z.read(PREFIX+'SHA256SUMS.txt').decode().splitlines():
        digest, n = line.split('  ', 1)
        assert sha(z.read(PREFIX+n)) == digest, n
zip_sha = sha(zip_path.read_bytes())
for date in ['20260814','20261019','20261022','20261120','20270101']:
    (out / f'SHA256SUMS-quickstart-{date}.txt').write_text(f'{zip_sha}  {zip_path.name}\n')
summary = {'package_date':'2027-01-01','original_zip_sha256':BASE_SHA,'zip_sha256':zip_sha,'zip_bytes':zip_path.stat().st_size,'installer_sha256':EXE_SHA,'files':len(data),'internal_checksums_verified':len(data)-1,'unchanged_files':len(before.keys() & data.keys())-len(changed),'changed_files':sorted(changed),'removed_files':sorted(before.keys()-data.keys()),'added_files':sorted(data.keys()-before.keys()),'physical_mount_tests':False}
(out / 'QUICKSTART-REFRESH-20270101.json').write_text(json.dumps(summary, indent=2)+'\n')
notes = f'''Refreshed January 1, 2027.

- Updated the Windows ASCOM driver installer from 6.0.0.3 to **6.0.0.4**, using the exact verified official release executable.
- Includes Wes McDonald's meridian sync correction: preserves the current pier during sync, rejects excessive corrections and adds diagnostic logging. Retains the previous Wi-Fi/TCP pacing fix.
- Updated the package README and manifest; added ASCOM installation guidance, release notes and the original build report.
- Regenerated all internal SHA-256 checksums, added SHA256SUMS-quickstart-20270101.txt and refreshed the older checksum filenames as compatibility aliases for the current ZIP.
- Dashboard 0.2.7, Envision 2.6.1.0 documentation, ESP32/ESP8266 tools, browser tools, firmware, UFCT 2.1, Alpaca and INDI payloads are unchanged from the November 20, 2026 bundle. Envision app binaries remain separate downloads.

Install the ASCOM Platform first. No controller firmware update is required for the ASCOM correction. This Windows driver update does not update Alpaca, INDI or ASIAIR.

The filename **PMC-Eight-Quickstart-Software-Package.zip** and its release/download URL are unchanged.

ZIP SHA-256: `{zip_sha}`

Validation: archive integrity passed; all {len(data)-1} internal file checksums passed; the installer matches the official 6.0.0.4 SHA-256; all {summary['unchanged_files']} retained files are byte-for-byte unchanged. This packaging refresh did not perform driver installation, firmware flashing or physical-mount testing. See the included ASCOM build report for the release's offline build checks and test limits.

Previous refresh: November 20, 2026.
'''
(out / 'release-notes.md').write_text(notes)
print(json.dumps(summary, indent=2))

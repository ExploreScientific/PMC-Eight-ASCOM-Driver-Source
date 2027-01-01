# PMC-Eight downloads and Quickstart refresh — January 1, 2027

## Published Quickstart package

The stable [Quickstart download](https://github.com/ExploreScientific/PMC-Eight-ASCOM-Driver-Source/releases/download/pmc-eight-quickstart/PMC-Eight-Quickstart-Software-Package.zip) now contains ASCOM driver 6.0.0.4 in place of 6.0.0.3. It uses the exact official installer; the installer was not rebuilt for this bundle.

- Added ASCOM installation guidance, release notes and the original build report under `Windows/ASCOM-Driver/`.
- Updated the package README and manifest and regenerated all 98 internal SHA-256 entries.
- Published the [January 1 checksum](https://github.com/ExploreScientific/PMC-Eight-ASCOM-Driver-Source/releases/download/pmc-eight-quickstart/SHA256SUMS-quickstart-20270101.txt) and updated all four older checksum aliases to match the current ZIP.
- All 91 retained files are byte-for-byte unchanged. Dashboard, Envision documentation, firmware, UFCT, ESP32/ESP8266 tools, Alpaca and INDI retain their prior versions.
- ZIP size: 94,628,954 bytes. SHA-256: `3778343ca852a3bcf70a5a83ecb52bf659027ca442ff5f7ec098241bfee4e618`.
- Installer SHA-256: `0fb3ebb0ca834e81892d085b573e66052c66c502cd1223349448156857abc244`.

The automated publication and validation succeeded in [Actions run 53178856348](https://github.com/ExploreScientific/PMC-Eight-ASCOM-Driver-Source/actions/runs/53178856348). The latest driver release remains v6.0.0.4. [Machine-readable validation](https://github.com/ExploreScientific/PMC-Eight-ASCOM-Driver-Source/releases/download/pmc-eight-quickstart/QUICKSTART-REFRESH-20270101.json).

## Website revision published

`pmc-eight-downloads-20270101.html` is the complete replacement Shopify page body for the existing [PMC-Eight downloads page](https://explorescientific.com/pages/software-and-downloads-for-pmc-eight-system). `downloads-page-changes.diff` shows the precise changes.

- Updates the page date and current ASCOM references to January 1, 2027 / 6.0.0.4.
- Explains the meridian sync correction, excessive-correction rejection, diagnostic logging, retained Wi-Fi/TCP pacing fix and firmware requirements.
- Points installer and checksum buttons directly to their named files and the release-notes button to the 6.0.0.4 release.
- Updates the Quickstart size, dated checksum link and embedded README to match the published package.
- Clarifies the Windows ASCOM scope and the difference between bundled UFCT 1.3 and standalone UFCT 2.1.
- Preserves page CSS, JavaScript and section IDs.

Published January 1, 2027 through the authorized Shopify account. The live downloads page was verified in the browser: the page date, ASCOM 6.0.0.4 description, direct installer/release-note/checksum links, Quickstart size and dated checksum, and expanded Quickstart README all show the updated content. The existing CSS, JavaScript and section IDs were preserved.

## Verification limits

Package integrity and checksums were verified. Driver installation, firmware flashing and physical-mount tests were not performed during this packaging refresh. The included ASCOM build report records the original release build and offline tests.

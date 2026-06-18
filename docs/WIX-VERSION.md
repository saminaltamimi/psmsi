# WiX Toolset Version Pin

PSMSI bundles the **WiX Toolset v3** binaries under [`Wix/bin`](../Wix/bin) and shells out to
`candle.exe` / `light.exe` / `dark.exe` / `insignia.exe` / `burn.exe` to produce MSIs and Burn
bundles.

## Pinned version

| Component | Version |
| --------- | ------- |
| WiX Toolset (candle, light, dark, insignia, burn) | **3.11.1.2318** |

The pin lives in code at [`Wix/WixToolset.cs`](../Wix/WixToolset.cs) as
`WixToolset.PinnedVersion`. `New-Installer` calls `WixToolset.VerifyPinnedVersion()` on every run
and emits a **warning** if the bundled `candle.exe` `FileVersion` no longer matches the pin, so
toolset drift is caught instead of silently changing output.

## Why pin

* **Reproducibility** — the same source produces byte-comparable authoring and the same ICE
  validation behaviour across machines and CI.
* **Supply chain** — the exact toolset version is recorded and reviewable. For STIG/ATO packages,
  reviewers need to know precisely which build tools produced the artifact.
* **Predictable behaviour** — v3.11.x is the final v3 line; behaviour will not move under us.

## Upgrade policy

1. Replace the binaries in `Wix/bin` (and `Wix/bin/x86/burn.exe`).
2. Update `WixToolset.PinnedVersion` to the new `FileVersion`.
3. Run the smoke tests (build an MSI and a bundle) and confirm no new ICE failures.
4. Note the change in the PR description.

Staying on **v3 vs. moving to v4/v5** is a larger decision documented separately in
[WIX-MIGRATION.md](WIX-MIGRATION.md). v3 is in extended/community maintenance; new feature work in
the WiX project happens on v4/v5.

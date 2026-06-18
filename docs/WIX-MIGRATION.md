# WiX v3 → v4/v5 Migration Plan

**Status:** _Not started. This document scopes the work and flags what remains._

PSMSI currently targets **WiX v3.11.1.2318** (see [WIX-VERSION.md](WIX-VERSION.md)). This is the
`candle.exe` + `light.exe` + `.wixobj` toolchain. WiX **v4/v5** is a different product: a single
`wix.exe` .NET tool, a new XML schema, and a NuGet-delivered extension model. A migration is a
breaking change to PSMSI's build pipeline and is intentionally **not** bundled with the issue #10
hardening work — that work pins and documents v3 and lays the Burn groundwork on top of it.

## What changes in v4/v5

| Area | WiX v3 (today) | WiX v4 / v5 |
| ---- | -------------- | ----------- |
| Tooling | `candle.exe` → `.wixobj`, then `light.exe` → `.msi`/`.exe` | Single `wix build` (the `wix` .NET global/local tool) |
| Distribution | ~80 binaries committed under `Wix/bin` | `dotnet tool install wix` + `wix extension add` (NuGet) |
| Root namespace | `http://schemas.microsoft.com/wix/2006/wi` | `http://wixtoolset.org/schemas/v4/wxs` |
| Authoring root | `<Product>` + nested `<Package>` | Single merged `<Package>` element |
| Extensions | `-ext WixUIExtension.dll` (DLL on disk) | `WixToolset.UI.wixext`, `WixToolset.Util.wixext`, `WixToolset.Bal.wixext` (NuGet) |
| Burn `bal` namespace | `http://schemas.microsoft.com/wix/BalExtension` | `http://wixtoolset.org/schemas/v4/wxs/bal` |
| Custom action `bin` | `WixCA` (mixed) | `Wix4UtilCA` etc. |

## Migration steps (estimated, when undertaken)

1. **Replace the toolchain wrappers.** `Wix/Candle.cs` + `Wix/light.cs` collapse into a single
   `WixBuild` wrapper that invokes `wix build <wxs> -o <out> -ext <pkg>`. `Wix/WixToolset.cs`
   resolves the `wix` tool (local tool manifest or `dotnet tool`) instead of `Wix/bin`.
2. **Rewrite the XML generators.** `Xml/WixXmlGenerator.cs` and `Xml/BundleXmlGenerator.cs` move to
   the v4 namespace and the merged `<Package>` model. Most element/attribute names carry over; the
   `Product`/`Package` split and the `Media`/`MediaTemplate` change are the notable edits.
3. **Switch extensions to NuGet.** Drop the committed `Wix/bin/*Extension.dll` files; add a
   `wix.exe extension add` bootstrap step (or a checked-in tool manifest).
4. **Re-validate.** v4 dropped the light ICE engine in favour of `wix msi validate`; the long
   `-sice:*` suppression list in `light.cs` is replaced by validation-on-by-default plus targeted
   suppressions.
5. **CI.** `.github/workflows/ci.yml` adds `dotnet tool restore` (or `dotnet tool install wix`).

## Risk / effort

* **High effort, breaking.** Every generator and both tool wrappers change; the committed `Wix/bin`
  tree is removed. This is a major-version bump for PSMSI.
* **Recommendation:** do it as a dedicated branch with the v3 path kept working until the v4 path
  passes the full example suite, then cut over.

## What remains (issue #10)

Done in this pass:

- [x] Pin and document the v3 toolset version, with runtime drift detection.
- [x] Burn bundle support for prerequisite chaining (built on the bundled v3 Burn engine) — see
      [BURN-BUNDLES.md](BURN-BUNDLES.md).

Deferred (tracked here):

- [ ] Full v3 → v4/v5 migration of the generators and tool wrappers (this document).
- [ ] Replace committed `Wix/bin` with NuGet/tool-manifest acquisition.
- [ ] Move ICE suppressions to `wix msi validate` configuration.

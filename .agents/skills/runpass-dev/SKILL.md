---
name: runpass-dev
description: >-
  Project-specific guide for developing, building, versioning, and maintaining the
  RunPass Oracle MICROS Simphony POS extension. Use this skill whenever modifying
  RunPass C# code, adding ExtensibilityMethod commands, updating MyConfig,
  changing AssemblyVersion/AssemblyFileVersion, or compiling/deploying RunPass.dll.
---

# RunPass Development Guide

RunPass (`EnhancedCourseManagement`) is a `.NET Framework 4.7.2` class library extension for **Oracle MICROS Simphony POS**, built with MEF (`OpsExtensibilityApplication`) and P/Invoke (`RunPassLogic.dll`).

## Architecture & Module Map

- **Entry & Simphony Events**: [RunPass.cs](../../RunPass.cs) (`Application`, `ApplicationFactory`, event handlers like `GestInitEvent`, `GestSignIn`, `GestNewItem`, `GestFinalTender`, and internal helpers like `EseguiSalvaCheck`).
- **POS Button Commands**: [RunPass_ExtMethod.cs](../../RunPass_ExtMethod.cs) (all `[ExtensibilityMethod]` public methods callable from Simphony EMC).
- **Configuration**: [Config/MyConfig.cs](../../Config/MyConfig.cs) (deserialized from Simphony DataStore JSON key `"Config"`).
- **Core**:
  - [Core/RunPassLogic.cs](../../Core/RunPassLogic.cs): `IDisposable` P/Invoke wrapper around `RunPassLogic.dll` (license check & course sequencing).
  - [Core/MyLog.cs](../../Core/MyLog.cs): thread-safe file logger (`C:\Micros\Simphony\WebServer\wwwroot\EGateway\Handlers\ExtensionsLog\RunPass\RunPassExt_yyyyMMdd.log`).
  - [Core/Ambiente.cs](../../Core/Ambiente.cs): runtime state flags (`Ee`, `Ce`, `Me`, `ActualRvc`).
- **Domain & Models**:
  - [Domain/GestioneCorse.cs](../../Domain/GestioneCorse.cs): course state machine persisted on check via `ExtensibilityDataInfo` (`"Titolo"`).
  - [Models/MenuModels.cs](../../Models/MenuModels.cs) & [Models/PrintModels.cs](../../Models/PrintModels.cs).
- **Printing (ESC/POS over TCP 9100)**:
  - [Printing/OrderDeviceCache.cs](../../Printing/OrderDeviceCache.cs): caches active workstation order devices and primary/backup printers.
  - [Printing/EscPos.cs](../../Printing/EscPos.cs): raw ESC/POS byte commands.
  - [Printing/ComandaFormatter.cs](../../Printing/ComandaFormatter.cs): `OD_100_00` / `MA_100_00` ticket builders and item grouping.
  - [Printing/TcpPrinterService.cs](../../Printing/TcpPrinterService.cs): TCP socket connection test, print send, and backup failover.

## Project Conventions

1. **Keep Simphony Public API Stable**:
   - Preserve `namespace RunPass`, `Application`, `ApplicationFactory`, and `[ExtensibilityMethod]` names/signatures.
   - Obfuscation ([obfuscar.xml](../../obfuscar.xml)) relies on `KeepPublicApi = true`.
   - New `[ExtensibilityMethod]` buttons in `RunPass_ExtMethod.cs` should only validate guards (`VerExtension()`, `VerCourseMng()`, etc.) and delegate business logic to `private` methods in `RunPass.cs` (e.g., `SalvaCheck()` / `SalvaCheckNoClose()` -> `EseguiSalvaCheck(long tenderMediaNumber)`).
2. **TenderMedia & FinalTender**:
   - `EseguiSalvaCheck(long tenderMediaNumber)` runs `AggiornaHold()` and `StampaComande()`, and only sends `OpsCommandType.TenderMedia` when `tenderMediaNumber != 0` (`GestFinalTender` passes `0` to avoid re-triggering tender during check close).
3. **Configuration Changes**:
   - Add new settings as properties on `MyConfig` in [Config/MyConfig.cs](../../Config/MyConfig.cs); they are automatically populated from the Simphony `"Config"` JSON.

## Versioning & Build

- **Automatic File Version**: Every MSBuild compilation runs [Scripts/IncrementFileVersion.ps1](../../Scripts/IncrementFileVersion.ps1) via the `IncrementFileVersion` target (`BeforeTargets="CoreCompile"` in [RunPass.csproj](../../RunPass.csproj)), incrementing the 4th segment of `AssemblyFileVersion` in [Properties/AssemblyInfo.cs](../../Properties/AssemblyInfo.cs).
- **Manual Assembly Version**: Only change `AssemblyVersion` (first 3 segments) and reset `AssemblyFileVersion` 4th segment to `0` when the user explicitly requests a release version bump.
- **Verify Build (without deploying to `C:\Micros\Simphony\...`)**:
  ```powershell
  & "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" RunPass.csproj /p:Configuration=Release /p:PreBuildEvent="" /p:PostBuildEvent="" /v:minimal
  ```
- **Check Output Version**:
  ```powershell
  (Get-Item obj\RunPass.dll).VersionInfo | Select-Object FileVersion, ProductVersion
  ```
- **Release Packaging Note**:
  When releasing (`rilascia versione`), do **not** copy all files from `obj\` (which includes 100+ Simphony/NuGet assemblies already present in Simphony's `EGateway\Handlers`). Copy **only** these 4 files to the destination folder:
  - `obj\RunPass.dll`
  - `obj\Newtonsoft.Json.dll`
  - `obj\config.json`
  - `C:\Micros\Simphony\WebServer\wwwroot\EGateway\Handlers\ExtensionApplications\RunPass\RunPassLogic.dll`

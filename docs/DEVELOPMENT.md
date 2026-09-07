# Offline development

## Requirements

- Windows x64
- Visual Studio 2022 with the .NET desktop workload, or a locally installed SDK capable of targeting .NET 8
- The .NET 8 reference and Windows Desktop targeting packs

The repository has no external package dependencies. `NuGet.Config` clears package sources so restore cannot contact a feed.

## Commands

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
dotnet build WotlkItemCacheEditor.sln
dotnet run --project tools/WdbInspector -- samples/itemcache.wdb
dotnet run --project tests/WotlkItemCacheEditor.SelfTests
```

The normal x64 build produces a framework-dependent executable and uses the locally installed .NET 8 Windows Desktop runtime. A self-contained single-file publish cannot currently be produced offline because the matching .NET 8 win-x64 runtime, Windows Desktop runtime, and ILLink publish packs are not installed. Do not remove `NuGet.Config` or download those packs as part of this offline project.

The private sample belongs at `samples/itemcache.wdb` and is ignored by git.

## Current fixture note

The currently supplied fixture contains DisplayID `35097`, not `60850`, for ItemID `48402`. The integration test accepts the documented original value or this already-edited value while always reporting the bytes actually present. It never substitutes an expected value.

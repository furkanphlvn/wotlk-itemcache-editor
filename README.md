# WotLK ItemCache Editor

An offline Windows utility for inspecting and, after validation, conservatively editing DisplayID fields in a local WoW 3.3.5a `itemcache.wdb`.

## Safety scope

The project edits local WDB files only. It contains no networking, telemetry, server editing, executable or DLL patching, process-memory access, injection, packet manipulation, game automation, or anti-cheat functionality.

## Development status

The parser, WPF table editor, local search, pending changes, backup/temp/validation writer, appearance picker, same-DisplayID search, restore workflow, and local preset display are implemented. See `docs/ROADMAP.md` and `docs/WDB_FORMAT.md`.

The current fixture already reports DisplayID `35097` for ItemID `48402`, while the requested acceptance value is `60850`. No code substitutes or guesses this value.

## Requirements

- Windows x64
- Locally installed .NET 8 runtime and targeting packs
- Visual Studio 2022 or a compatible locally installed .NET SDK

There are zero third-party package dependencies. Local `NuGet.Config` disables all package feeds.

## Local sample

Place the private file at:

```text
samples/itemcache.wdb
```

`samples/*.wdb` is ignored. Never commit or upload the cache.

## Build and inspect

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
dotnet build WotlkItemCacheEditor.sln
dotnet run --project tools/WdbInspector -- samples/itemcache.wdb
dotnet run --project tests/WotlkItemCacheEditor.SelfTests
dotnet run --project src/WotlkItemCacheEditor -- samples/itemcache.wdb
```

All commands use only installed framework components.

The runnable x64 executable is produced under `src/WotlkItemCacheEditor/bin/x64/Release/net8.0-windows/`. It requires the .NET 8 Windows Desktop runtime, which is installed on the current development machine. Self-contained publishing is currently blocked because its matching local publish packs are absent; nothing is downloaded automatically.

## Editing workflow

Open or drag a WDB into the window. Search by name, ItemID, or DisplayID; edit the selected row or the detail panel. ItemID must be non-zero and unique. DisplayID accepts any `uint32` value. A name may be changed only when its UTF-8 byte length remains exactly equal to the original, because resizing it would shift the rest of the variable-length record.

Pending changes stay in memory until Apply Changes is selected. Copy Appearance changes only the target DisplayID. Saving backs up the source, patches validated field ranges in `itemcache.tmp`, reparses and binary-diff validates it, and only then replaces the destination. Unknown record bytes remain untouched.

Backups are written beside the source under `Backups/itemcache_yyyy-MM-dd_HH-mm-ss.wdb`.

## Warning

Close the game before saving a cache. Keep backups. A WDB from an unsupported signature or build is rejected rather than interpreted using guessed offsets.

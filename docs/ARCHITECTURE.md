# Architecture

## Goals

WotLK ItemCache Editor is an offline-only desktop application. It edits only local `itemcache.wdb` files and contains no networking, telemetry, executable patching, process-memory access, injection, or server-side functionality.

## Project boundaries

- `WotlkItemCacheEditor.Core` contains models, parsing, writing, validation, backup, search, preset, and logging services. It has no WPF dependency.
- `WotlkItemCacheEditor` contains WPF views, view models, commands, and application composition.
- `WdbInspector` is a local console tool used to inspect the supplied binary fixture without modifying it.
- `WotlkItemCacheEditor.SelfTests` is a dependency-free console test runner. It uses synthetic fixtures for deterministic tests and the ignored real sample for integration checks.

All projects use only the installed .NET SDK and framework references. No project may contain a third-party `PackageReference`.

## Data flow

1. A view model asks `IWdbReader` to open a selected file.
2. The reader validates the header and every record boundary before exposing an immutable document and editable item models.
3. Search and filtering operate on the in-memory item collection through an `ICollectionView`; the binary is never searched by the UI.
4. ItemID, equal-byte-length name, and DisplayID edits remain pending in memory. Likely-but-not-fully-confirmed fields remain read-only.
5. `IWdbWriter` revalidates source identity and expected bytes, creates a backup, copies to a temporary file, and patches only explicitly edited field ranges.
6. The temporary file is reparsed and binary-diff validated before it replaces the requested destination.

## UI and MVVM

Views contain presentation-only XAML. View models expose state and `ICommand` instances. Small local implementations of `INotifyPropertyChanged` and `ICommand` avoid external MVVM packages. Application services are composed manually in `App.xaml.cs` because adding a dependency-injection package would violate the offline zero-dependency rule. Code-behind is limited to window behavior such as file dropping, closing confirmation, and modal completion.

## Parser

The parser is a forward-only, bounds-checked binary reader. Record metadata retains absolute offsets so writers never rediscover fields by text search. Unknown payload bytes are neither interpreted nor reconstructed.

Format claims and confidence levels are maintained in `WDB_FORMAT.md`. The local sample is the source of truth.

## Writer and validation

The writer never inserts, removes, or shifts bytes. It checks the source hash locally, source length, record identity, original field bytes, ItemID uniqueness, exact name byte length, and every patch range. Output validation checks file length, reparsed records, requested values, and ensures all differing byte positions belong to requested patches.

## Logging

`AppLogger` appends concise local events to `logs/editor.log`. Binary contents are never logged. Logging failures do not hide the primary application error.

# WotLK ItemCache Editor Roadmap

The checkboxes in this document reflect work verified in the local repository. A phase is not marked complete until its build and offline self-tests pass.

## Phase 1 - Reverse engineering

- [x] Inspect the local environment
- [x] Locate the sample WDB
- [x] Analyze the WDB header
- [x] Discover record boundaries
- [x] Identify ItemID
- [x] Identify item name
- [x] Identify DisplayID
- [x] Validate multiple unrelated records
- [x] Write `WDB_FORMAT.md`

## Phase 2 - Parser

- [x] Implement `WdbReader`
- [x] Add the offline self-test runner
- [x] Handle malformed and truncated files
- [x] Validate known local items (the supplied Sunderer is already edited to DisplayID 35097; both original and edited states are recognized by integration tests)

## Phase 3 - Read-only WPF browser

- [x] Create the WPF application shell
- [x] Add the virtualized item `DataGrid`
- [x] Add local search
- [x] Add view filtering

## Phase 4 - Safe editing

- [x] Track pending fixed-width and equal-byte-length edits in the core model
- [x] Patch only explicitly validated field ranges
- [x] Create automatic backups
- [x] Reparse and validate temporary output
- [x] Validate binary differences

## Phase 5 - Appearance workflows

- [x] Copy Appearance From Item
- [x] Find Items Using This DisplayID
- [x] Restore selected and all changes
- [x] Modified-only filter

## Phase 6 - Presets and polish

- [x] Load and display local JSON presets (automatic slot mapping remains disabled)
- [ ] Add controlled bulk tools
- [x] Apply the initial dark, system-font WPF styling
- [x] Produce and smoke-test a framework-dependent `win-x64` publish
- [ ] Complete keyboard/accessibility review on an interactive desktop
- [ ] Verify self-contained `win-x64` publishing (blocked offline: local .NET 8 win-x64 runtime, Windows Desktop runtime, and ILLink publish packs are not installed)

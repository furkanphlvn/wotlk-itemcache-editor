# WotLK `itemcache.wdb` Format

This document is derived exclusively from the local, ignored fixture at `samples/itemcache.wdb`. No external database or format definition is required by the parser. Claims are labelled **CONFIRMED**, **LIKELY**, or **UNKNOWN**.

## Validation fixture

| Property | Observed value |
| --- | ---: |
| File size | 8,822,946 bytes |
| Header size | 24 bytes |
| Parsed records | 18,931 |
| Smallest record payload | 421 bytes |
| Largest record payload | 695 bytes |
| Distinct payload lengths | 142 |
| Records starting at an unaligned offset | 14,146 |
| Bytes after the last record | 8 zero bytes |

The private fixture is excluded by `.gitignore` and must remain local.

## Known header

All integers are little-endian `uint32` values.

| File offset | Size | Fixture value | Status | Meaning |
| ---: | ---: | --- | --- | --- |
| `0x00` | 4 | ASCII `BDIW` | **CONFIRMED** | File signature accepted by this format profile. |
| `0x04` | 4 | `12340` | **LIKELY** | Client build/version. It agrees with the supplied file being a 3.3.5a cache, but the binary alone does not name the field. |
| `0x08` | 4 | ASCII `SUne` | **LIKELY** | Reversed locale text corresponding to the English names in this fixture. The parser preserves the raw four bytes. |
| `0x0C` | 4 | `516` | **UNKNOWN** | Header value 1. |
| `0x10` | 4 | `5` | **UNKNOWN** | Header value 2. |
| `0x14` | 4 | `200` | **UNKNOWN** | Header value 3. |

The 24-byte boundary is **CONFIRMED** for this fixture: beginning record traversal at `0x18`, then advancing by each declared record length, visits 18,931 structurally valid records and lands exactly on the eight-byte terminator.

## Record boundary logic

Each record has an eight-byte prefix followed by a variable-length payload.

| Offset from record start | Size | Status | Meaning |
| ---: | ---: | --- | --- |
| `+0x00` | 4 | **CONFIRMED** | ItemID (`uint32`). |
| `+0x04` | 4 | **CONFIRMED** | Payload byte length (`uint32`), excluding this eight-byte prefix. |
| `+0x08` | declared length | **CONFIRMED** | Record payload. |

The next record begins at:

```text
nextRecord = recordStart + 8 + payloadLength
```

There is no four-byte record alignment in the fixture. Record starts and fields may be unaligned. No padding may be inserted or removed.

The file ends with a prefix-shaped sentinel containing ItemID `0` and length `0`. In the fixture it occupies the final eight bytes.

## Known record structure

Offsets below are relative to the record start, not the payload start.

| Relative offset | Size | Status | Meaning |
| ---: | ---: | --- | --- |
| `+0x00` | 4 | **CONFIRMED** | ItemID. |
| `+0x04` | 4 | **CONFIRMED** | Payload length. |
| `+0x08` | 4 | **LIKELY** | Item class-like value. Values group weapons and armor consistently, but the field is not required for safe editing. |
| `+0x0C` | 4 | **LIKELY** | Item subclass-like value. |
| `+0x10` | 4 | **UNKNOWN** | Signed-looking value; frequently `0xFFFFFFFF`. It is preserved. |
| `+0x14` | variable | **CONFIRMED** | First null-terminated item-name byte string. |
| after name | 3 bytes in this fixture | **CONFIRMED** | Three additional empty null-terminated string slots. Every one of the 18,931 records has all three empty. Their semantic names remain unknown. |
| after fourth terminator | 4 | **CONFIRMED** | DisplayID (`uint32`). |
| following DisplayID | 4 | **LIKELY** | Quality-like value. |
| following fields | variable | **UNKNOWN** | Remaining cached item response. It is never reconstructed or modified. |

For this fixture, because the three additional string slots are empty:

```text
displayIdOffset = recordStart + 24 + itemNameByteLength
```

The implementation does not depend on that shortcut. It walks and bounds-checks all four null-terminated strings, then records the absolute offset immediately following the fourth terminator.

## String structure and encoding

- **CONFIRMED:** the first string is the displayed item name for all validation records.
- **CONFIRMED:** strings are terminated by a single zero byte, not length-prefixed.
- **CONFIRMED:** every item name in this English fixture contains only bytes below `0x80` and decodes successfully as strict UTF-8.
- **LIKELY:** localized caches use UTF-8 or another encoding compatible with ASCII for these bytes.
- **UNKNOWN:** behavior for non-ASCII names cannot be confirmed until a local non-English fixture is supplied. The parser uses strict UTF-8 and reports invalid text instead of silently replacing bytes.

## DisplayID validation evidence

The same structural calculation was applied to every record, not searched by name. Supplied local reference values then matched the calculated field:

| ItemID | Item name read from record | DisplayID read from calculated field | Record offset | DisplayID offset |
| ---: | --- | ---: | ---: | ---: |
| 22691 | Corrupted Ashbringer | 35097 | 1,059,679 | 1,059,723 |
| 47069 | Justicebringer | 60580 | 1,216,591 | 1,216,629 |
| 16952 | Judgement Belt | 33633 | 2,358,374 | 2,358,412 |
| 16951 | Judgement Bindings | 33634 | 2,359,320 | 2,359,362 |
| 16958 | Judgement Breastplate | 33635 | 849,561 | 849,606 |
| 16956 | Judgement Gauntlets | 33636 | 1,024,953 | 1,024,996 |
| 16954 | Judgement Legplates | 33637 | 1,024,004 | 1,024,047 |
| 16957 | Judgement Sabatons | 33639 | 2,358,845 | 2,358,887 |
| 16953 | Judgement Spaulders | 34258 | 1,023,528 | 1,023,571 |
| 16955 | Judgement Crown | 45888 | 96,802 | 96,841 |

The observed little-endian bytes for DisplayID `35097` are `19 89 00 00`. The observed bytes for `60580` are `A4 EC 00 00`.

### Fixture discrepancy

The supplied fixture currently contains ItemID `48402`, name `Relentless Gladiator's Sunderer`, with DisplayID **35097** at offset 3,827,752. It does not contain the stated original value `60850` for that item. This strongly suggests the local fixture is already appearance-modified. The parser reports the bytes that actually exist and does not substitute the expected value.

## Broader structural validation

The same record and string traversal succeeds for all 18,931 records. Samples include weapons, armor, bags, rings, trinkets, relic-like items, currency-like items, and names from 4 through 50 bytes. Candidate inventory-like values also consistently group visibly ring-like (`11`), trinket-like (`12`), and relic-like (`28`) names; this field remains **LIKELY** and is not needed for DisplayID editing.

No duplicate ItemIDs occur in the fixture. All calculated DisplayID offsets lie fully inside their declared record payloads.

## Safe editing strategy

1. Parse the complete file and retain the record start, declared payload length, ItemID, name byte range, original DisplayID, and absolute field offsets.
2. Before saving, reopen the unchanged source and verify its size and structure.
3. For every edit, verify the original ItemID, original name bytes, and original little-endian DisplayID at their retained offsets.
4. Copy the source to a temporary file.
5. Permit only fixed-size changes: ItemID and DisplayID are four-byte little-endian values; a name replacement must have exactly the original UTF-8 byte length. ItemIDs must remain non-zero and unique.
6. Reparse the temporary file and verify item count, requested ItemIDs, names, DisplayIDs, and unchanged file size.
7. Compare source and output byte-for-byte; every changed byte position must fall within an explicitly edited ItemID, name, or DisplayID range.
8. Replace the destination only after a backup and all validation succeed.

Names shorter or longer than their original encoded byte length are deliberately rejected. The editor never adjusts record lengths, moves the following DisplayID, or shifts later records.

## Remaining unknowns

- Exact semantic names for the three header values at `0x0C`, `0x10`, and `0x14`.
- Definitive encoding rules for non-English caches.
- Definitive meanings for payload fields other than ItemID, name, and DisplayID.
- Compatibility of this layout with builds other than the supplied build value `12340`.
- Whether valid caches can contain non-empty second through fourth string slots.

The parser preserves these bytes and refuses unsupported signatures/build profiles rather than guessing.

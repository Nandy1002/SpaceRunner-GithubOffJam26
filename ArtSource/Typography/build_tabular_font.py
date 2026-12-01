"""Reproducible, standard-library-only Barlow tabular variant for legacy Unity Text.

Uses Barlow's own GSUB 'tnum' glyphs, remaps Unicode digits to those glyphs,
and renames the derivative. Outlines, hinting and copyright/license records
are preserved. Original OFL font remains alongside the derivative.
Run from the Unity project root: python ArtSource/Typography/build_tabular_font.py
"""
from pathlib import Path
import hashlib
import json
import struct

SOURCE = Path("Assets/Graphics/Fonts/Barlow-Medium.ttf")
OUTPUT = Path("Assets/Graphics/Fonts/StationBarlow-Tabular.ttf")
DATA = SOURCE.read_bytes()
u16 = lambda data, offset: struct.unpack_from(">H", data, offset)[0]
u32 = lambda data, offset: struct.unpack_from(">I", data, offset)[0]
tables = {}
for i in range(u16(DATA, 4)):
    offset = 12 + i * 16
    tag = DATA[offset:offset + 4]
    start, length = u32(DATA, offset + 8), u32(DATA, offset + 12)
    tables[tag] = DATA[start:start + length]


def read_cmap4(data, offset):
    assert u16(data, offset) == 4
    count = u16(data, offset + 6) // 2
    end = offset + 14
    start = end + 2 * count + 2
    delta = start + 2 * count
    ranges = delta + 2 * count
    result = {}
    for i in range(count):
        for code in range(u16(data, start + 2 * i), u16(data, end + 2 * i) + 1):
            if code == 0xFFFF:
                continue
            range_offset = u16(data, ranges + 2 * i)
            if range_offset:
                glyph = u16(data, ranges + 2 * i + range_offset + 2 * (code - u16(data, start + 2 * i)))
                if glyph:
                    glyph = (glyph + u16(data, delta + 2 * i)) & 0xFFFF
            else:
                glyph = (code + u16(data, delta + 2 * i)) & 0xFFFF
            if glyph:
                result[code] = glyph
    return result


def coverage(data, offset):
    form, count = u16(data, offset), u16(data, offset + 2)
    if form == 1:
        return [u16(data, offset + 4 + i * 2) for i in range(count)]
    assert form == 2
    output = []
    for i in range(count):
        at = offset + 4 + i * 6
        output.extend(range(u16(data, at), u16(data, at + 2) + 1))
    return output


gsub = tables[b"GSUB"]
features, lookups = u16(gsub, 6), u16(gsub, 8)
lookup_ids = set()
for i in range(u16(gsub, features)):
    at = features + 2 + i * 6
    if gsub[at:at + 4] == b"tnum":
        feature = features + u16(gsub, at + 4)
        lookup_ids.update(u16(gsub, feature + 4 + j * 2) for j in range(u16(gsub, feature + 2)))
assert lookup_ids, "Official source has no tabular numeral feature"
substitutes = {}
for index in sorted(lookup_ids):
    lookup = lookups + u16(gsub, lookups + 2 + index * 2)
    assert u16(gsub, lookup) == 1, "Expected single glyph substitution"
    for j in range(u16(gsub, lookup + 4)):
        sub = lookup + u16(gsub, lookup + 6 + j * 2)
        glyphs = coverage(gsub, sub + u16(gsub, sub + 2))
        if u16(gsub, sub) == 1:
            substitutes.update((glyph, (glyph + u16(gsub, sub + 4)) & 0xFFFF) for glyph in glyphs)
        else:
            assert u16(gsub, sub) == 2
            substitutes.update((glyph, u16(gsub, sub + 6 + i * 2)) for i, glyph in enumerate(glyphs))

cmap = tables[b"cmap"]
records = []
changed_tables = []
numeral_glyphs = []
for i in range(u16(cmap, 2)):
    platform, encoding = u16(cmap, 4 + 8 * i), u16(cmap, 6 + 8 * i)
    mapping = read_cmap4(cmap, u32(cmap, 8 + 8 * i))
    original_mapping = dict(mapping)
    for code in range(ord("0"), ord("9") + 1):
        assert mapping[code] in substitutes
        mapping[code] = substitutes[mapping[code]]
    assert all(mapping[code] == glyph for code, glyph in original_mapping.items() if not 48 <= code <= 57)
    numeral_glyphs = [mapping[code] for code in range(48, 58)]
    segments = []
    for code, glyph in sorted(mapping.items()):
        delta = (glyph - code) & 0xFFFF
        if segments and code == segments[-1][1] + 1 and delta == segments[-1][2]:
            segments[-1] = (segments[-1][0], code, delta)
        else:
            segments.append((code, code, delta))
    segments.append((0xFFFF, 0xFFFF, 1))
    count = len(segments)
    selector = count.bit_length() - 1
    search = 2 * (1 << selector)
    rebuilt = struct.pack(">7H", 4, 16 + count * 8, 0, count * 2, search, selector, count * 2 - search)
    rebuilt += b"".join(struct.pack(">H", segment[1]) for segment in segments) + b"\0\0"
    rebuilt += b"".join(struct.pack(">H", segment[0]) for segment in segments)
    rebuilt += b"".join(struct.pack(">H", segment[2]) for segment in segments) + bytes(count * 2)
    records.append((platform, encoding))
    changed_tables.append(rebuilt)
header_size = 4 + len(records) * 8
rebuilt = struct.pack(">HH", 0, len(records))
offset = header_size
for record, table in zip(records, changed_tables):
    rebuilt += struct.pack(">HHI", *record, offset)
    offset += len(table)
tables[b"cmap"] = rebuilt + b"".join(changed_tables)

# Rename all identifying records; preserve author, copyright and OFL records.
names = tables[b"name"]
assert u16(names, 0) == 0
count, storage = u16(names, 2), u16(names, 4)
replacements = {
    1: "Station Barlow Tabular",
    2: "Medium",
    3: "SpaceRunner:Station Barlow Tabular Medium:1.0",
    4: "Station Barlow Tabular Medium",
    5: "Version 1.0; SpaceRunner tabular cmap derivative of Barlow Medium",
    6: "StationBarlowTabular-Medium",
    16: "Station Barlow Tabular",
    17: "Medium",
}
new_records, new_strings = bytearray(), bytearray()
for i in range(count):
    platform, encoding, language, name_id, length, offset = struct.unpack_from(">6H", names, 6 + i * 12)
    value = names[storage + offset:storage + offset + length]
    if name_id in replacements:
        value = replacements[name_id].encode("utf-16-be" if platform in (0, 3) else "ascii")
    new_records.extend(struct.pack(">6H", platform, encoding, language, name_id, len(value), len(new_strings)))
    new_strings.extend(value)
tables[b"name"] = struct.pack(">3H", 0, count, 6 + count * 12) + new_records + new_strings
tables.pop(b"DSIG", None)
head = bytearray(tables[b"head"])
head[8:12] = bytes(4)
tables[b"head"] = bytes(head)


def checksum(data):
    padded = data + bytes((-len(data)) % 4)
    return sum(struct.unpack(">" + "I" * (len(padded) // 4), padded)) & 0xFFFFFFFF


tags = sorted(tables)
selector = len(tags).bit_length() - 1
search = 16 * (1 << selector)
result = bytearray(struct.pack(">I4H", 0x00010000, len(tags), search, selector, len(tags) * 16 - search))
payload, table_offsets = bytearray(), {}
offset = 12 + 16 * len(tags)
for tag in tags:
    table = bytes(tables[tag])
    table_offsets[tag] = offset
    result.extend(struct.pack(">4sIII", tag, checksum(table), offset, len(table)))
    payload.extend(table)
    padding = (-len(table)) % 4
    payload.extend(bytes(padding))
    offset += len(table) + padding
result.extend(payload)
struct.pack_into(">I", result, table_offsets[b"head"] + 8, (0xB1B0AFBA - checksum(result)) & 0xFFFFFFFF)
assert checksum(result) == 0xB1B0AFBA
widths = [u16(tables[b"hmtx"], glyph * 4) for glyph in numeral_glyphs]
assert len(set(widths)) == 1, widths
OUTPUT.write_bytes(result)
report = {
    "source": str(SOURCE), "source_sha256": hashlib.sha256(DATA).hexdigest(),
    "official_source": "https://raw.githubusercontent.com/google/fonts/main/ofl/barlow/Barlow-Medium.ttf",
    "output": str(OUTPUT), "output_sha256": hashlib.sha256(result).hexdigest(),
    "modification": "Unicode 0-9 mapped to original Barlow GSUB tnum glyphs; derivative names and checksums updated. Outlines unchanged.",
    "digit_advances": dict(zip("0123456789", widths)),
    "license": "SIL OFL 1.1; Assets/StreamingAssets/ThirdPartyNotices/Fonts/Barlow-OFL.txt",
}
Path("Logs/VisualIdentity/tabular-font-build.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
print(json.dumps(report, indent=2))

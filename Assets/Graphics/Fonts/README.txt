SPACE RUNNER / STATION TYPOGRAPHY

Rajdhani Bold: major headings and sector titles.
Rajdhani SemiBold: short actions and instrumentation labels.
Barlow Medium: descriptions, controls and smaller supporting text.
Station Barlow Tabular: run timers; a renamed local Barlow variant using
Barlow's existing tabular numeral glyphs to keep changing timers steady.

Official static TTF sources (downloaded 2026-11-28):
https://raw.githubusercontent.com/google/fonts/main/ofl/rajdhani/Rajdhani-Bold.ttf
https://raw.githubusercontent.com/google/fonts/main/ofl/rajdhani/Rajdhani-SemiBold.ttf
https://raw.githubusercontent.com/google/fonts/main/ofl/barlow/Barlow-Medium.ttf

Both families use SIL Open Font License 1.1. Copyright and full licenses are
distributed with the game in StreamingAssets/ThirdPartyNotices/Fonts.
Rajdhani: Copyright (c) 2014, Indian Type Foundry.
Barlow: Copyright 2017 The Barlow Project Authors.

The three downloaded font binaries remain unmodified. Their default numeral
advances are proportional; legacy Unity Text does not select OpenType tabular
figures. StationBarlow-Tabular.ttf is a renamed derivative of Barlow Medium:
Unicode digits map to Barlow's existing 'tnum' glyphs (all 533 font units).
Font outlines, hinting, copyright and license records are unchanged.
The reproducible standard-library build script and hash/metric report are in
ArtSource/Typography/build_tabular_font.py and tabular-font-build.json.
Editor validation requires 00/11/88 timer samples to have equal widths and
also checks that a three-digit-minute timer fits the existing UI containers.

Authoring: Space Runner > Art > Apply Station Typography.
Apply after other UI authoring passes. Validate Station Typography checks
saved font coverage, world-label materials and timer widths. No runtime
UI construction or new gameplay component is added.

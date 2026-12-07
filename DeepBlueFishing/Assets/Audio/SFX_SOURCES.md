# Deep Blue SFX Sources

Only sound effects are included. No background music or ambient loop has been added.

## OpenGameArt: 40 CC0 Water / Splash / Slime SFX

- Source: https://opengameart.org/content/40-cc0-water-splash-slime-sfx
- Creator: rubberduck
- License: CC0
- Files used: `splash_01.ogg` for cast landing and `splash_07.ogg` for catch result. Renamed to `WaterSplash_01.ogg` and `WaterSplash_02.ogg`.

## Kenney: Interface Sounds

- Source: https://kenney.nl/assets/interface-sounds
- License: Creative Commons Zero (CC0). See `KENNEY_INTERFACE_SOUNDS_LICENSE.txt` beside this file.
- Files used: `bong_001.ogg` for the bite alert, `tick_001.ogg` for correct combo inputs, `confirmation_002.ogg` for a catch, and `error_001.ogg` for a wrong combo input or a non-line-snap failure. Renamed under `Resources/DeepBlueAudio/SFX/UI/`.

## SFXMint: Fishing Reel sounds

- Source and license: https://sfxmint.com/sounds/fishing-reel
- License: CC0 1.0; the page states these sounds are AI-generated and may be used in games without attribution.
- Files used: Rod Cast 01 (`fishing-reel-01.mp3`), Winding 02 (`fishing-reel-02.mp3`), Line Snap 03 (`fishing-reel-03.mp3`), Squealing Line 04 (`fishing-reel-04.mp3`), and Bail Closure 05 (`fishing-reel-05.mp3`). Renamed under `Resources/DeepBlueAudio/SFX/Fishing/`.

## In-game event mapping

- Cast begins: rod cast and line zip.
- Bobber lands: water splash.
- Bite begins: short alert.
- Correct arrow: quiet tick; completed reel combo: winding sound.
- Hook succeeds: bail click.
- High line tension: one squealing-line warning per fight.
- Catch: confirmation and a lighter splash.
- Wrong combo or missed bite: error; a snapped line uses the line-snap sound.

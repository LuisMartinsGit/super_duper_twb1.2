# UI/Common

Helpers every part of the interface uses: the scale of the match interface
(`HudCanvas`), resource pictures inside a text (`ResourceIcons`), the words of
costs and refusals (`UIHelpers`), the clicks (`UiClickSounds`), the colours of
what floats over the world (`WorldOverlayPalette`) and what the simulation tells
the interface (`SimSignalPump`).

How the interface LOOKS is `UI/Skin/`: one look for Age 0 and one per culture,
drawn in `tools/ui_skins/`. The rules are in `docs/Design/UI_Skins.md`. A panel is
built from `Kit` and never names a colour of its own.

The IMGUI theme that used to live here (`Styles.cs`, 2026-04 to 2026-12) is gone.
IMGUI is left only where the interface may not be up: the log overlay, the
multiplayer fallback notice, and tools of single scenarios.

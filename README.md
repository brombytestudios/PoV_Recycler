![PoV Recycler](https://cdn.hexium.gg/upload/3512/images/f674d3df0c94f52cc2876969.png)

# PoV Recycler

> **Unofficial sub mod** by Valheim_Senfdeckel. It is not part of Path of Valheiman and is not made, supported or endorsed by treextr or by the authors of the other mods it works with.

Unofficial add-on for **Path of Valheiman 7** (in use with **7.5.1**): a buildable Recycler station. Put items in, pick a mode, and it salvages or disenchants them one by one with PoV's own salvage and disenchant rules.

## Features

- A station with 48 slots (8 × 6).
- Two modes:
  - **Salvage**: PoV's salvage (part of the recipe materials, upgrades, profession bonuses).
  - **Disenchant**: PoV's disenchant for magic and better items (Azurite Dust by affix tier; unique and legendary items also give Divine Azurite Dust).
- Press Recycle and it works through the contents with a progress bar (0.5 s per item by default). Stop at any time.
- Results go back into the recycler. If it is full they go into your inventory, otherwise onto the ground in front of it.
- Asks before it recycles unique, legendary, divine-enchanted or mirrored items and items with sigils in their sockets.
- Works without PoV's usual station requirement. Ward access works like a chest.
- Own model; its gears turn while it works, visible to everyone. With SeneaL UI the control bar uses SeneaL's look.
- Build with the Hammer (Crafting): 10 Iron and 10 Fine Wood, near a Forge.

## Installation

Install with a mod manager (for example Gale), or put the DLL into `BepInEx/plugins/Valheim_Senfdeckel-PoV_Recycler/`.

**Install on the server and on every player, same version.** Jötunn checks this when you connect.

## Configuration

`BepInEx/config/senfdeckel.povrecycler.cfg` (the descriptions in the file are in German for now):

| Section | Setting | Default | Meaning |
|---|---|---|---|
| Model | Style | Custom | `Custom` = own model, `Chest` = simple chest look |
| Model | Normal maps | true | Detail normal maps on the model |
| Recycler | Seconds per item | 0.5 | Time per item (0.1 to 5) |

## Compatibility

- Requires Path of Valheiman 7 and Jötunn. PoV 7 is not on Hexium yet, so this package lists only Jötunn: install PoV 7 yourself. PoV 6 is no longer supported; older versions listed PoV 6.0.16 as a dependency.
- **Path of Valheiman 7:** tested in game with 7.0.2, in use on our server with 7.2.1 and 7.3.0 (from 2026-12-07) and, since 2026-12-09 (our Version 3.0.0), with **7.5.1**. Before that, a free test under 7.5.1 with one player (about 17 minutes) loaded 77 plugins on the server and 101 on the client, none failed, and the logs had no error lines from this mod. Read from the IL, every PoV place the Recycler uses is still there in 7.5.0 and 7.5.1.
- 1.2.1 is the same code as 1.2.0; only the version number changed (compared in the IL). Everything above was run with 1.2.0.
- Optional: SeneaL UI (look of the control bar). With MultiUserChest installed, the recycler stays a single-user container: one player at a time.
- **Do not remove the mod while recyclers are built.** They become invisible together with their contents.

## Credits

- [Path of Valheiman](https://valheim.hexium.gg/mods/treextr/PathOfValheiman) by treextr. This is an **unofficial add-on**, not affiliated with or endorsed by treextr. It ships no Path of Valheiman code or graphics and hooks into PoV at runtime.
- Icons and models are original work, rendered with the author's own tools.

## Download

Releases are on Hexium: https://valheim.hexium.gg/mods/Valheim_Senfdeckel/PoV_Recycler

## Building

C# 5, compiled with `csc` from .NET Framework 4 by the `Build-*.ps1` script in this repository. The script expects a
local Valheim dedicated server with BepInEx (and Path of Valheiman where needed) in a `server` folder next to the
`Tools` folder this project came from; adjust the paths to build elsewhere. Offline tests, where present, are in `test/`.

## License

All rights reserved. The source is published for reading and reference; no permission is granted to copy, modify or
redistribute it. See `LICENSE`.

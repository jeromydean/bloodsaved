BloodSaved (Bloodstained Save Editor) — a save game editor for [Bloodstained: Ritual of the Night](https://store.steampowered.com/app/692850/Bloodstained_Ritual_of_the_Night/).

> Unofficial fan-made tool. Not affiliated with or endorsed by the makers of Bloodstained. Bloodstained: Ritual of the Night and related trademarks belong to their respective owners.

## 📖 About

BloodSaved edits story-save data for Bloodstained: Ritual of the Night. Story saves played as **Miriam** and **Bloodless** are supported. Saves played as Zangetsu or Aurora have not been tested.

Supported pages:

- 📊 **Stats** — coins, experience, difficulty (Normal / Hard / Nightmare), max HP / MP / bullet bonuses, familiar experience, and archive counters from the in-game **Game Record** and **PC Record** (kills, room entries, quests, alchemy crafts, items disassembled, hairstyle changes, fairy songs, treasure boxes, unique familiars summoned, and more)
- 🎒 **Inventory** — set quantities for items across all categories (weapons, gear, food, materials, books, keys, etc.)
- 💎 **Shards** — set shard grade and rank, including skill shards
- 🩸 **Abilities** — for saves played as Bloodless: unlock or remove individual abilities and stat upgrades, or unlock all the ones shown. This page replaces **Inventory** and **Shards** for those saves
- ⚔️ **Techniques** — mark individual techniques, or all the ones shown, as mastered; the editor applies the native in-game use counts, experience values, and codex entries needed for Archives listing and mastery
- 📜 **Quests** — mark individual quests, or all the ones shown, as completed, including the related quest, grave, event-listener, and scenario-flag data needed for quest names and Archives completion
- 😈 **Demons** — mark individual demon archive entries, or all the ones shown, as discovered, including known internal alias keys and shard-name archive entries
- 🗺️ **Map** — view map progression (discovered vs. missing rooms), set the map to 100% discovered, selectively undiscover rooms, zoom and pan, and export the map as an SVG file

You can inject Aurora's familiars and shards into Miriam's save if you want to experiment. Shard grade and rank can be pushed up to 9999, though that tends to make combat trivial.

The UI is built with [Avalonia](https://avaloniaui.net/) 12. Save parsing lives in a separate `BloodSaved.Parsing` library, with round-trip and regression tests in `BloodSaved.Parsing.Tests`.

Saves from the PC (Steam / GOG) and PS4 versions have been tested. PS4 saves were exported with Apollo or Save Wizard before editing.

Bloodless saves have an **Abilities** page instead of **Inventory** and **Shards**, because the game stores Bloodless's abilities and stat upgrades as materials in the inventory. Pages that don't apply to Bloodless (**Techniques**, **Quests** and **Demons**) are hidden, and so are the bullet bonus, Game Record and familiar experience on the **Stats** page.

## ⬇️ Download

Pre-built releases are published on GitHub:

https://github.com/jeromydean/bloodsaved/releases

## 🎮 Usage

1. Open a **story** save file (`Story_Slot*.sav`). System saves and classic-mode variants are not supported. If a save won't load, use **Copy details** to copy the full error for a bug report.
2. Edit values on the **Stats**, **Inventory** and **Shards** (or **Abilities** for Bloodless), **Techniques**, **Quests**, **Demons**, or **Map** pages, listed in the sidebar. The sidebar also counts your unsaved changes.
3. Use **Save** in the sidebar to write changes back to the same file, or **Save as** to choose a new file name and save an encrypted or decrypted copy. **Revert** undoes everything since the last save. A notification confirms each save, and an error stays on screen until you dismiss it.

### 💾 Save file locations (PC)

| Platform | Path |
| --- | --- |
| Steam / GOG | `%LOCALAPPDATA%\BloodstainedRotN\Saved\SaveGames\` |
| Xbox Game Pass | `%LOCALAPPDATA%\Packages\505GAMESS.P.A.BloodstainedRitualoftheNightPCGP_tefn33qh9azfc\LocalCache\Local\BloodstainedRotN\Saved\SaveGames\` |

Back up your save before editing.

### 💡 Tips

- Every list has a search box and filters for what you have and what is missing. **Inventory** and **Shards** can also be narrowed by category.
- On the **Inventory** and **Shards** pages, use **Select all** or Ctrl+A to select every row shown, or Shift+click for multi-select. Then use the buttons below the list, or right-click, to set quantity, grade, or rank on the selection.
- On the **Techniques** page, check a technique to master it, or use **Master all shown** to master everything in the current list. The editor writes the correct progress data so techniques appear in Archives and register as mastered in-game.
- On the **Quests** page, check a quest to complete it, or use **Complete all shown** to complete everything in the current list. This also updates the supporting save sections that control quest visibility and completion state.
- On the **Demons** page, check a demon to discover it, or use **Discover all shown** to discover everything in the current list. Discovering demons also unlocks associated shard names in Archives when the shard mapping is known.
- On the **Stats** page, **Max HP bonus**, **Max MP bonus** and **Max bullet bonus** are added to the character's base values. Each in-game upgrade adds 20 HP, 10 MP or 5 bullets, or 15 HP or 3 MP for Bloodless. The game caps total max HP and max MP at 9999 and bullet capacity at 999, so the bullet bonus stops at 970.
- On the **Stats** page, **Unique familiars** is capped at 11 (the number of familiar shard types in the game).
- On the **Stats** page, **Hairstyle Changes** and **Fairy Songs** can be set up to 999.
- On the **Map** page, use **Discover whole map** to mark every room as visited, then save. Ctrl+mouse wheel zooms and click-and-drag pans.
- To hide individual rooms again, right-click a room on the map and choose **Undiscover Room Here**. **Undo room change** reverts room changes one at a time, newest first. Use **Save** as usual to keep the changes. Undiscovering clears the room from the map only; the room-visit counters in **Game record** are left as they are.
- Use **Export**, or right-click the map and choose **Save As**, to export it as an SVG file.
- Food first-time consumption bonuses are preserved when you edit other values and save.

## 🛠️ Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/jeromydean/bloodsaved.git
cd bloodsaved/src
dotnet build BloodSaved.sln
dotnet run --project BloodSaved/BloodSaved.csproj
```

To run the parsing tests:

```bash
dotnet test BloodSaved.Parsing.Tests/BloodSaved.Parsing.Tests.csproj
```

## 📸 Screenshots

![Opening screen](./images/screen5.png)
![Stats screen](./images/screen1.png)
![Inventory screen](./images/screen2.png)
![Shards screen](./images/screen3.png)
![Map screen](./images/screen4.png)

## 📜 License

BloodSaved is licensed under the [MIT License](license.md).

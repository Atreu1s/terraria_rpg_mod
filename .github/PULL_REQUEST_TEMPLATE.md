<!--
Thanks for contributing to the Terraria RPG Mod.
Fill in every section. Sections that do not apply can be marked with "Not applicable".
CI never launches Terraria: everything that needs the game has to be listed under
"Manual testing in game".
-->

## Summary

<!-- What does this pull request change, in one or two sentences? -->

Closes #<!-- issue number, e.g. 42 -->

## What changed

<!-- List the touched areas, for example:
- Common/Data/SkillTree.cs: new node `ambush` for the Rogue class
- Common/Players/Nodes/RogueNodePlayer.cs: implementation of the node effect
- Localization/*.hjson: EN and RU strings for the new node -->

## Gameplay and balance impact

- [ ] **No gameplay or balance change.** The change only affects code structure, documentation, tooling or assets.
- [ ] **Gameplay or balance changed** — the change has to be discussed with the repository owner before it is merged. Describe it here and link the issue where it was agreed.

<!-- If the second box is checked, state the exact numbers and where they live.
Balance values belong in RPGConfig (ConfigScope.ServerSide), never hardcoded in gameplay code. -->

## Save format

- [ ] **No change.** Existing characters load unchanged.
- [ ] **Changed.** Describe the new `TagCompound` layout and the migration path for characters saved with the previous version. The loader must stay tolerant of unknown or removed IDs.

<!-- Version 1 characters have to keep loading into version 2. -->

## Localization

- [ ] Every new player-facing string was added to **both** `Localization/en-US_Mods.RPGMod.hjson` and `Localization/ru-RU_Mods.RPGMod.hjson`.
- [ ] The EN and RU key sets are identical (`node tools/ci/check-localization.js` passes).
- [ ] Not applicable — no new player-facing text.

## Icons

- [ ] Every new node, stat or awakening has an icon in `Assets/SkillIcons/` or `Assets/StatIcons/`.
- [ ] The new icon is listed in `docs/icons.json`.
- [ ] `node tools/icons/check.js` passes (32x32 RGBA, transparent corners, binary alpha, at most 16 opaque colors).
- [ ] Not applicable — no new icons.

## Checklist

- [ ] The mod builds: `dotnet build RPGMod.csproj -c Release` or Workshop → Develop Mods → Build + Reload.
- [ ] `README.md` and the illustrations in `docs/readme/` are regenerated if they are affected (`node docs/readme/build.js`).
- [ ] User-visible changes are documented (changelog entry or the "What's new" section of `README.md`).
- [ ] The commit messages follow Conventional Commits and are written in English.

## Manual testing in game

<!-- CI cannot start Terraria. Describe what a reviewer has to test manually and
what the expected result is. Examples:
- /rpg level 25 + /rpg downed wof opens tier I
- a fresh character levels up and keeps the level after a restart
- the new node applies its effect in multiplayer on both sides -->

- [ ] Not applicable — nothing needs the running game.

<!--
- [ ] <what to test> — <expected result>
-->

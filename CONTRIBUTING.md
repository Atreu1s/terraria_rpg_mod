# Contributing to the Terraria RPG Mod

Thanks for your interest in the mod. This is a **single-author project** — every contribution, from a typo fix to a new skill node, is welcome. The easiest and most reliable way to contribute is to open an issue first (bug reports and feature requests have their own forms), describe what you want to change, and wait for a reply before writing code.

Issues are the primary channel because the mod's design is documented in [`docs/DESIGN.md`](docs/DESIGN.md). If the code and the document disagree, the document wins — so gameplay changes always start with a discussion.

---

## Reporting bugs

Open a bug report using the [bug report form](.github/ISSUE_TEMPLATE/bug_report.yml). Include:

| Field | Why it is needed |
| --- | --- |
| Mod version | The version in `build.txt` (currently `2.0`). |
| tModLoader version | The mod targets tModLoader 1.4.4 (.NET 8); older or newer builds may behave differently. |
| Calamity version | Only needed if you play with Calamity Mod. The Rogue class, the Cunning stat and the class awakenings are Calamity-only. |
| Other mods list | Other mods can change damage, defense or boss behavior, which changes observed XP and stats. |
| Singleplayer or multiplayer | XP is granted by the server, so multiplayer bugs are a different code path. |
| Platform | Windows, Linux or macOS. |
| Steps to reproduce | Numbered, minimal steps from a fresh character. |
| Expected vs. actual behavior | What you expected and what happened instead. |
| Log file | tModLoader writes logs to the `Logs` folder of the tModLoader installation (`client.log`, `server.log`). Attach the relevant part; errors from this mod are prefixed with `RPGMod`. |

Reproductions on a fresh character are the most useful: saved characters carry level, class and node state that changes the behavior of every mechanic.

## Reporting security issues

Do not open a public issue for a vulnerability. Use GitHub's private
vulnerability reporting from the **Security** tab of the repository, or write
to `atreu1s@mail.ru` with the subject line "Security report". The policy
with the supported versions and the response process is in
[SECURITY.md](.github/SECURITY.md).

Everyone taking part in the project is expected to follow the
[Code of Conduct](CODE_OF_CONDUCT.md).

## Suggesting features

Use the [feature request form](.github/ISSUE_TEMPLATE/feature_request.yml). Explain the problem first, then the idea, then how you expect it to behave. Mention whether it affects version 2.x behavior or is meant for 3.0, and list alternatives you have considered.

---

## Development setup

Requirements: tModLoader 1.4.4 (stable), the .NET 8 SDK, and Node.js 18+ for the documentation and icon tooling.

1. Clone this repository into the tModLoader `ModSources` folder:

   ```text
   <tModLoader>/ModSources/RPGMod/
   ```

   `RPGMod.csproj` imports `..\tModLoader.targets`, which tModLoader generates in the `ModSources` folder, so the mod folder has to be a direct child of it.

2. Open tModLoader and use **Workshop → Develop Mods → Build + Reload** to compile and load the mod. This is the supported workflow and it also validates the mod against the installed tModLoader version.

3. Alternatively, build from the command line with the .NET 8 SDK:

   ```powershell
   dotnet build RPGMod.csproj -c Release
   ```

   This requires `tModLoader.targets` to be present next to the mod folder (the `ModSources` layout above).

4. Enable **Debug commands** in the mod config to use the `/rpg` command (`level`, `xp`, `points`, `downed` boss flags, `reset`). Without it, tiers 2–3 and the awakenings cannot be tested.

Useful commands:

| Command | Purpose |
| --- | --- |
| `node tools/icons/check.js` | Validates every icon listed in `docs/icons.json`. |
| `node tools/icons/check-v2.js` | Validates the v2 (Calamity) icon set and the unchanged v1 baseline. Needs the raw sources in `tools/icons/_raw/`. |
| `node tools/ci/check-localization.js` | Checks that the EN and RU localizations have identical key sets. |
| `node docs/readme/build.js` | Regenerates `README.md` and the illustrations in `docs/readme/`. |

---

## Code style and architecture rules

These rules come from the project design and are not optional:

| Rule | Detail |
| --- | --- |
| Balance numbers live in the config | All tuning values are fields of `RPGConfig` (`ConfigScope.ServerSide`). Gameplay code only references the config; never hardcode a multiplier in a hook. |
| Skill nodes are data | Node definitions live in the registries under `Common/Data/` (skill tree, boss levels, class growth) as data, not as one class per node. Node IDs are fixed by `docs/DESIGN.md`; saves, icon file names and localization keys depend on them. |
| Saves are tolerant | Progress is stored in a `TagCompound`. Loading must skip unknown or removed IDs instead of throwing. |
| Multiplayer from the start | The server grants XP, state travels through `ModPacket` with enum message types, and `SyncPlayer` / `CopyClientState` / `SendClientChanges` keep the clients in sync. Always check `Main.netMode` before touching shared state. |
| All player-facing text is localized | Every string shown to the player comes from `Localization/en-US_Mods.RPGMod.hjson` and `Localization/ru-RU_Mods.RPGMod.hjson`. |
| Missing textures must not crash | Check `ModContent.HasAsset` and fall back to a placeholder instead of throwing on a missing asset. |
| The debug command is gated | `/rpg` only works when **Debug commands** is enabled in the mod config. |

Use the current tModLoader API. Verify new API usage against ExampleMod for tModLoader 1.4.4; deprecated calls (for example `ModifyWeaponDamage`, replaced by `Player.GetDamage(DamageClass)` in `PostUpdateEquips`) must not be reintroduced.

### Localization rules

* Add every new string to **both** `Localization/en-US_Mods.RPGMod.hjson` and `Localization/ru-RU_Mods.RPGMod.hjson`.
* The two files must have the **same key set**. The CI job `localization` fails when a key exists in only one of them.
* HJSON syntax: unquoted keys, tab indentation, quoted strings only when the value contains `:` or starts with a special character.
* Node, stat and awakening keys must match the IDs used in `Common/Data/SkillTree.cs`.

### Icons

New nodes need an icon in `Assets/SkillIcons/` (or `Assets/StatIcons/`), an entry in `docs/icons.json`, and a matching localization entry. Icons are 32x32 RGBA PNGs with transparent corners, binary alpha and at most 16 opaque colors; `node tools/icons/check.js` enforces that.

### Save format changes

Changing the saved data is a compatibility question, not only a code question: version 1 characters must still load into version 2. If your change alters the `TagCompound` layout, describe the migration in the pull request and keep the loader tolerant of the old layout.

---

## Commit and pull request conventions

Commits follow [Conventional Commits](https://www.conventionalcommits.org/) and the message is written in English:

```text
docs: add architecture overview
feat(ui): show reset price before confirmation
fix(save): skip removed node ids when loading
```

The repository owner reviews and merges pull requests. **Large refactors of gameplay mechanics need to be discussed before they are written** — open an issue first.

### Pull request checklist

- [ ] The mod builds (`dotnet build RPGMod.csproj -c Release`, or Workshop → Develop Mods → Build + Reload).
- [ ] EN and RU localizations have identical key sets; new strings are translated.
- [ ] New nodes, stats or awakenings have icons that pass `node tools/icons/check.js`.
- [ ] User-visible changes are documented: a `CHANGELOG.md` entry when that file exists, otherwise the "What's new" section of `README.md`.
- [ ] No gameplay or balance change slipped in unnoticed — balance changes belong in `RPGConfig` and need an explicit discussion.
- [ ] Save-format changes are described, including the migration path for existing characters.
- [ ] The pull request body explains what a reviewer should test manually in game (CI cannot launch Terraria).

### What CI can and cannot verify

The GitHub Actions workflow in [`.github/workflows/ci.yml`](.github/workflows/ci.yml) checks the localization key parity, the icon set, and that `README.md` and its illustrations are in sync with the generator. It never launches the game: the C# build job only runs on a self-hosted runner that has tModLoader installed. Everything that needs a running Terraria — XP curves, skill node behavior, UI layout, multiplayer synchronization — has to be tested manually and reported in the pull request.

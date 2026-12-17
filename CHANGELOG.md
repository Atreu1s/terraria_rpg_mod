# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Version numbering follows the in-game mod version from `build.txt`. The repository
history is short, so versions below are reconstructed from `git log` and the
design documents; see [docs/dev-notes/](docs/dev-notes/) for the original reports.

## [Unreleased]

### Added
- Repository documentation set: `docs/ARCHITECTURE.md`, `docs/BALANCE.md`,
  `docs/SAVE_FORMAT.md`, `docs/TESTING.md`, `docs/DEVELOPMENT.md`,
  `docs/LOCALIZATION.md`, `docs/RELEASE.md`.
- `CONTRIBUTING.md`, `.editorconfig`, GitHub issue forms, pull request template
  and a CI workflow that runs without launching the game.
- Russian README (`README.ru.md`), generated from `docs/readme/README.template.ru.md`
  alongside the English one.
- Paid reset service with a price shown before confirmation: a full reset, a
  reset of tiers II and III, a reset of tier III only, and a stat point reset.
  The price is `30 × level^2.5` copper, scaled by a server multiplier, and the
  first reset after unlocking a new skill tree tier is free.
- Server-side price authority and idempotent reset requests: a repeated request
  with the same nonce is rejected, so a single reset cannot be paid for twice.

### Changed
- `PROMPT_CLAUDE_CODE.md`, `PROMPT_CODEX.md` and `CODEX_REPORT.md` moved to
  `docs/dev-notes/` to keep the repository root focused on the mod.
- The tree reset and stat reset items no longer have crafting recipes. They
  remain in the game for existing characters and open the same paid service.
- `RPGPlayer` stores the free-reset allowance in the save data under
  `freeResetTier`; the field is also appended to the end of the network sync
  block.

### Added
- MIT license, with a note in `NOTICE.md` that the mod is unofficial and is not
  affiliated with Re-Logic or the developers of Calamity Mod.

## [2.0.0] - 2026-11-21

### Added
- **Rogue** class with 15 passive skill nodes, available with Calamity Mod
  enabled. The class specializes as an **Assassin** or a **Trickster**.
- **Cunning** stat for Rogue weapons, including its own icon and growth per level.
- **In the Shadows**: a Rogue skill state unlocked by the Shadow node. It becomes
  ready after two seconds without attacking and the next eligible Rogue hit
  spends the effect.
- **Lord of Shadows** awakening: a fan of homing daggers with different bonuses
  for Assassin and Trickster.
- Class awakenings for all five classes, unlocked through the Awakening Stone.
- 17 new pixel-art icons covering Rogue's 15 nodes, Cunning and Lord of Shadows.
- `/rpg mode` debug command reporting whether Calamity is loaded and whether the
  Rogue damage class was found.

### Changed
- Character panel now shows the class row, the free stat point counter and the
  stat breakdown (class growth versus invested points).
- `TreeResetItem` now returns the Awakening Stone immediately when Calamity is
  loaded, instead of only on the next entry with Calamity.
- Localization switched to HJSON normalization accepted by tModLoader.

### Fixed
- Unknown or removed skill node IDs in old saves are skipped instead of
  throwing, and a character without Calamity keeps its saved Rogue branch.
- Points spent on Cunning return to the unspent pool when the character is
  loaded without Calamity.

## [1.0.1] - 2026-11-18

### Changed
- Leveling slowed down five times: the XP curve base moved from 60 to 300
  (`300 × level^2.5`). A test run reached level 9 in about three minutes on the
  previous curve.

## [1.0.0] - 2026-11-18

### Added
- Levels and experience based on enemy power, with level-difference and event
  multipliers.
- Six stats with diminishing returns, a stat panel and a stat reset item.
- Four classes, a skill tree of 15 passive nodes per class, and class
  awakenings.
- Skill tree UI, HUD with the XP bar, and the `/rpg` debug command.

[Unreleased]: https://github.com/Atreu1s/terraria_rpg_mod/compare/v2.0.0...HEAD
[2.0.0]: https://github.com/Atreu1s/terraria_rpg_mod/releases/tag/v2.0.0
[1.0.1]: https://github.com/Atreu1s/terraria_rpg_mod/releases/tag/v1.0.1
[1.0.0]: https://github.com/Atreu1s/terraria_rpg_mod/releases/tag/v1.0.0

# Security Policy

## Supported versions

Security fixes land in the next release. Only the current release on the
Steam Workshop is supported.

| Version | Supported |
| --- | --- |
| 2.0.x | Yes |
| < 2.0 | No |

## Reporting a vulnerability

Please **do not open a public issue** for a security problem. A public
issue makes the problem visible to everyone before a fix exists.

Use GitHub's private vulnerability reporting instead:

1. Open the repository's **Security** tab on GitHub.
2. Click **Report a vulnerability**.
3. Describe what you found, how to reproduce it, and which mod and tModLoader
   versions you used.

If private reporting is unavailable for you, write to the maintainer at
`atreu1s@mail.ru` with the subject line "Security report" and describe the
issue. You will get an acknowledgement within a week.

Please include:

- the mod version from `build.txt` (`version = 2.0`),
- the tModLoader version and the Terraria version,
- whether Calamity Mod was enabled and which version,
- the steps to reproduce,
- the client log file if the problem shows up there.

## What counts as a security problem

This mod is a single-player progression overhaul for Terraria. It runs
inside the game process, has no network service of its own, and no telemetry
or external requests. It talks to other players through the normal Terraria
multiplayer channel and reads the configuration file of the server.

Report these:

- a crash or corruption of a save file caused by the mod,
- a way to make the server accept state it should reject, for example
  gaining levels or skill nodes without spending the configured cost,
- a way to make the mod write or read files outside its own directory,
- anything that leaks information about a player to another player.

Do not report these:

- balance questions or requests for cheaper resets,
- crashes that also happen in vanilla Terraria or in another mod,
- issues that only appear when a third-party mod is installed,
- anything that needs an already-compromised game client to exploit.

## Gameplay integrity

The server decides the price of a paid reset and rejects a repeated request,
so one reset cannot be charged twice. The player's own client performs the
purchase, because Terraria gives the client authority over its inventory.
That means the mod offers the same level of trust as the rest of the
Terraria multiplayer model: a modified client can always cheat for itself.

Treat gameplay cheating as a gameplay issue rather than a security
vulnerability unless you can show that it affects other players.

## Response

The maintainer triages every report and will tell you whether it is
accepted, needs more information, or is out of scope. Accepted problems are
fixed and released; the reporter is credited in the changelog unless they
prefer otherwise.

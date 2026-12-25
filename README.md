# OverweightSkill

Overweight is a skill in Valheim's Skills menu. Walk on land with more weight than your current carrying limit to train it. Each level adds 2 to carrying capacity, up to 200 at level 100. The bonus stacks with belts and other native carry weight modifiers.

XP is proportional to the horizontal distance you actually walk while overencumbered, starting with your first step. Short trips, turns and walking back and forth all earn XP. Standing still or walking against a wall without moving earns no XP. Your skill level and XP are saved with your character and follow Valheim's skill gain and death settings.

## Screenshots

**Overencumbered inventory.** The character carries 353 weight with a limit of 318.

![Valheim inventory showing 353 carried weight against a limit of 318](https://raw.githubusercontent.com/romaindurand/OverweightSkill/main/docs/screenshots/overencumbered-inventory.png)

**Skills menu.** Overweight appears alongside the other Valheim skills.

![Overweight at level 9 in the Skills menu, with its description visible](https://raw.githubusercontent.com/romaindurand/OverweightSkill/main/docs/screenshots/overweight-skill.png)

**Level-up notification.** The game displays the new Overweight level and the encumbrance icon.

![In-game notification that Overweight reached level 9](https://raw.githubusercontent.com/romaindurand/OverweightSkill/main/docs/screenshots/overweight-level-up.png)

## Installation

Install OverweightSkill and BepInExPack Valheim in your mod manager. For a local ZIP, use **Settings → Import local mod** after installing BepInExPack. For manual installation, put `OverweightSkill.dll` in your profile's `BepInEx/plugins` folder.

## Multiplayer

Install OverweightSkill on each player's game client that should gain the skill. The same setup applies to hosted co-op and a vanilla dedicated server. Players can join the same world with or without the mod. On a hosted co-op game, the host installs it only if they want the skill on their own character. A dedicated server requires no mod installation.

The skill level and XP follow your character across worlds and survive saving in vanilla once the character has been saved with OverweightSkill 1.0.4 or newer. Save the character at least once with the updated mod enabled before switching to vanilla to preserve existing progress.

## Changelog

### 1.0.6 (2026-12-25)

- Gain Overweight XP from your first step, including short trips, turns and walking back and forth.
- Very slow movement also earns XP, as long as you actually move while overencumbered.

### 1.0.4 (2026-12-06)

- Overweight level and XP now survive saves made in vanilla Valheim. Save your character once with the updated mod enabled before switching to vanilla.

### 1.0.3 (2026-12-05)

- Overweight XP can start after 0.75 metres on a fresh route. The skill now checks how straight you walked over the last 20 metres.

### 1.0.1 (2026-11-29)

- Replaced the custom skill icon with Valheim's encumbrance icon in the Skills menu and level-up notifications.

### 1.0.0 (2026-11-29)

- Added the Overweight skill. Walking while overencumbered earns XP, and each level adds 2 to carrying capacity.

## Build

Set `VALHEIM_DIR` to the Valheim install directory and `BEPINEX_DIR` to your profile's BepInEx directory. With the .NET 10 SDK and Python 3 installed, run `make package` to build, run the movement and capacity tests, and generate the ZIP in `dist/`. Run `make` to build and copy the DLL to your profile.

Run `make publish` with `tcli` installed and your Thunderstore service account token set as `TCLI_AUTH_TOKEN`. The command builds, verifies, and uploads the ZIP using the destinations in `thunderstore.toml`. [Thunderstore CLI authentication](https://github.com/thunderstore-io/thunderstore-cli/wiki#authentication)

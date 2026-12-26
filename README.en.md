# GoghPetChat

> See what everyone is working on, right from gogh's desktop companion.
> Missions above every head — click your own to edit it.

[![Latest Release](https://img.shields.io/github/v/release/TheFool77777/GoghPetChat?display_name=tag&style=flat-square)](https://github.com/TheFool77777/GoghPetChat/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/TheFool77777/GoghPetChat/total?style=flat-square)](https://github.com/TheFool77777/GoghPetChat/releases)
[![License](https://img.shields.io/badge/license-MIT-6f42c1?style=flat-square)](LICENSE)

**[Download ZIP](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.zip)　·　[All releases](https://github.com/TheFool77777/GoghPetChat/releases/latest)**

![GoghPetChat in action](docs/cover.png)

This is what the mod does: in desktop companion mode, your mission and your roommates' missions appear above each avatar's head.

[繁體中文](README.md) · [简体中文](README.zh-CN.md) · [English](README.en.md) · [日本語](README.ja.md)

## What is this?

GoghPetChat is a small mod for gogh's **desktop companion mode**. Missions (MyMission) used to be visible only inside the room; now you can see and edit them from the desktop companion too.

Installing is easy: install MelonLoader, drop `GoghPetChat.dll` into `Mods`, and start the game.

## Features

### Mission bubbles above heads

- Your current mission is shown above your own head.
- Roommates show their mission and nickname; anyone in focus mode gets a flame icon.
- With many roommates, bubbles are arranged in rows so they never overlap; a roommate you drag out gets their own bubble.
- Hover a roommate and their bubble gets a gold outline, so you can tell who is who.

![Roommate mission bubbles](docs/roommates.png)

### Edit your mission in place

- Hover your own bubble (it gets a gold outline) and **click** it — it turns into a text box right where it is.
- Or use the new **cloud button** at the right end of the toolbar.
- Press Enter, click the checkmark, or click anywhere else to save; press Esc to cancel.
- The new mission syncs to the room, so your roommates see it too.

![Click your bubble to edit](docs/edit.png)

### Fix: toolbar hidden when the companion is at the bottom of the screen

In the original game, when the companion stands at the very bottom of the screen (or on the taskbar), the toolbar below it goes off-screen or behind the taskbar. Now, when there is no room below, the toolbar moves above the head.

![Toolbar moved above the head](docs/toolbar-flip.png)

### Fix: roommates sinking below the screen

In the original game, switching to desktop companion mode could drop the row of roommates below the screen, six-dot handle included, with no way to pull them back up. Now they stand above the taskbar, and the handle always stays where you can reach it.

### Doesn't get in the way

- The six-dot drag handle of the roommate row and the ✕ hide button stay on top and are never covered by bubbles (see the roommate screenshot above).
- Bubbles have lower click priority than the game itself: wherever the game has something (avatar, toolbar, buttons), the game handles the click first, so dragging your avatar works as before.

## Installation

### Step 1: Install MelonLoader

1. Open the [official MelonLoader Installer releases page](https://github.com/LavaGang/MelonLoader.Installer/releases).
2. Download the installer and run it.
3. Select gogh's `gogh.exe` in the installer.
4. Choose **MelonLoader 0.7.3** and click **Install**.

### Step 2: Start the game once

Launch gogh from Steam, wait for the main screen, then close the game.

This creates the `Mods` folder.

### Step 3: Add the DLL

1. Download `GoghPetChat.zip` from [GoghPetChat Releases](https://github.com/TheFool77777/GoghPetChat/releases/latest).
2. Extract the ZIP.
3. Put `GoghPetChat.dll` into the `Mods` folder inside the gogh folder.
4. Start the game again. Done.

You can usually find the game folder from Steam:

**Library → right-click gogh → Manage → Browse local files**

The file should end up here:

```text
gogh folder\Mods\GoghPetChat.dll
```

## How to use

1. Switch to desktop companion mode from the room.
2. If you have a mission set, a bubble appears above your head.
3. Click the bubble, or hover the companion and press the toolbar's cloud button, to edit your mission.

## Downloads

- [Latest ZIP](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.zip)
- [DLL only](https://github.com/TheFool77777/GoghPetChat/releases/latest/download/GoghPetChat.dll)
- [Official MelonLoader Installer](https://github.com/LavaGang/MelonLoader.Installer/releases)

## Check that it works

In desktop companion mode, a cloud button appears at the right end of the toolbar.

You can also search `MelonLoader\Logs` for:

```text
GoghPetChat v1.0.1 by yakou loaded
```

## FAQ

### I can't find the Mods folder

Start the game once with MelonLoader, wait for the main screen, then close it. `Mods` will be created.

### There is no bubble above my head

Your own bubble only appears when you have a mission. Enter one with the toolbar's cloud button and the bubble will appear.

### Clicking my bubble does nothing

Bubbles have lower click priority than the game. If that spot overlaps your avatar or a game button, the game handles the click. Use the toolbar's cloud button instead.

### There is no toolbar when the companion is at the left/right edge

That is the game's original behavior; this mod doesn't change it.

### Does it work with other mods?

Yes, it has been tested together with GoghUnlimitedText and others.

## Uninstall

Close the game and delete this file:

```text
Mods\GoghPetChat.dll
```

## More mods

Other gogh mods. They all install the same way — drop the DLLs into the same `Mods` folder and use them together:

| Mod | What it does | Download |
|---|---|---|
| [GoghShaders](https://github.com/TheFool77777/GoghShaders) | A prettier sky, sea and lighting, plus two new weathers: snow and fireworks | [ZIP](https://github.com/TheFool77777/GoghShaders/releases/latest/download/GoghShaders.zip) |
| [GoghOptimizer](https://github.com/TheFool77777/GoghOptimizer) | Makes the game smoother and lighter: higher FPS, faster room loading, and a few official bugs fixed | [ZIP](https://github.com/TheFool77777/GoghOptimizer/releases/latest/download/GoghOptimizer.zip) |
| [GoghUnlimitedText](https://github.com/TheFool77777/GoghUnlimitedText) | Removes the length limit on chat, profile and mission text | [ZIP](https://github.com/TheFool77777/GoghUnlimitedText/releases/latest/download/GoghUnlimitedText.zip) |
| [freecam](https://github.com/TheFool77777/freecam) | Lifts the room camera bounds so you can zoom out and move freely, in solo and multiplayer rooms | [ZIP](https://github.com/TheFool77777/freecam/releases/latest/download/freecam.zip) |

## Author

**yakou**

## License

[MIT License](LICENSE)

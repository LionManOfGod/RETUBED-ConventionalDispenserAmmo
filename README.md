# Conventional Dispenser Ammo

A mod for the PC VR version of [RETUBED](https://github.com/TimBuckrue/RETUBED).
Ammo terminals give you standard rounds instead of frangible ones, and they do it faster.

[Support LionManOfGod on Ko-fi](https://ko-fi.com/lionmanofgod) · [Download](https://github.com/LionManOfGod/RETUBED-ConventionalDispenserAmmo/releases/latest) · [More of my RETUBED mods](https://github.com/LionManOfGod?tab=repositories&q=RETUBED)

**Unofficial mod.** It does not include the game or its assets, and it does not use the internet.

## What it changes

- **Standard ammo** — Each caliber dispenses a normal FMJ round. Calibers without an FMJ round use a basic lead or soft-point round. Shotguns use basic buckshot for their shell length.
- **No random swaps** — The ammo-changing weather effect no longer replaces the round you picked at a terminal.
- **Three times faster** — Loose rounds come out faster, and magazines, clips and speedloaders fill faster at the terminal. Loading by hand is unchanged.

Costs, capacity and compatibility stay the same. Calibers added by other mods keep the game's own choice.

## Settings

Open the game's options and go to **Dispenser ammo**. Press the button to change it. It works right away.

- **Off** — The game's own frangible rounds and speed.
- **Standard** — Conventional .22 Short, .22 LR and .22 WMR. Everything larger stays frangible.
- **Everything** — The plainest conventional round of every caliber. This is the default.

Standard and everything both fill three times faster.

## Install

1. In the RETUBED launcher, make sure BepInEx mods are turned on.
2. Download the zip from [Releases](https://github.com/LionManOfGod/RETUBED-ConventionalDispenserAmmo/releases/latest). Do not extract it.
3. Close the game, add the zip through the launcher's mod list and press **Play**.

To remove the mod, turn it off or delete it in the mod list.

Turn on **Check for updates automatically** in the launcher to get new versions there. They come from this GitHub page.

## Good to know

- Made for game build v200599 and tested with RETUBED 0.2.21.
- The faster timing has not been measured in VR.

## Build from source

Place this folder at `ModDev/DispenserAmmo` inside a RETUBED installation with
BepInEx enabled, then run `./Build.ps1` in PowerShell 7. `Verify.py` checks the ammo choices against your installed game and needs the UnityPy package.

## License

The code is available under the [MIT License](LICENSE).

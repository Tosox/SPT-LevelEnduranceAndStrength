# Level Endurance and Strength

[![Total Downloads](https://img.shields.io/github/downloads/Tosox/SPT-LevelEnduranceAndStrength/total.svg?label=Downloads%20(All%20Time))](https://github.com/Tosox/SPT-LevelEnduranceAndStrength/releases)
[![Latest Release Downloads](https://img.shields.io/github/downloads/Tosox/SPT-LevelEnduranceAndStrength/latest/total.svg?label=Downloads%20(Latest%20Release))](https://github.com/Tosox/SPT-LevelEnduranceAndStrength/releases/latest)

> [!NOTE]
> This is a continuation of [Level Endurance and Strength](https://github.com/kittycat2002/LevelEnduranceAndStrength) by [**Orion**](https://github.com/kittycat2002), maintained with their permission.

## 📜 Description

**Level Endurance and Strength** is a mod for *Single Player Tarkov* that lets you level Endurance while you are slightly overweight, at a slower, configurable rate.
If you're running Player Encumbrance Bar, this corresponds to the yellow section.

## ✨ Features

* Endurance levels while slightly overweight (yellow)
* Strength leveling in yellow is halved by default to balance it out
* Both rates are configurable from the start to the end of yellow
* Compatible with Skills Extended

## ⚙️ Configuration

| Setting | Default | Description |
|---|---|---|
| Endurance → Start | `0.5` | Endurance gain rate at start of yellow |
| Endurance → End | `0.5` | Endurance gain rate at end of yellow |
| Strength → Start | `0.5` | Strength gain rate at start of yellow |
| Strength → End | `0.5` | Strength gain rate at end of yellow |

## 📁 Installation

* Download the latest release
* Copy the `BepInEx` folder into your SPT folder
* Start the game

This version needs SPT 5.0. The game runs on IL2CPP there, so it does not load on SPT 4.x. 2.0.0 is the last version for SPT 4.1.

## 🔨 Building

Needs the .NET 10 SDK and an SPT 5.0 install that has been started once, so that BepInEx has generated `BepInEx\interop`.

```
dotnet build -c Release -p:TarkovDir="<SPT folder with EscapeFromTarkov.exe>"
```

Every build packs `LevelEnduranceAndStrength.zip` in the repository folder. Add `-p:DeployToGame=true` to also copy the mod into the SPT folder. Without `TarkovDir`, an `SPT 5` folder two levels above the repository is used.

## 📝 Changelog

You can check out the latest changes in [`CHANGELOG.md`](CHANGELOG.md).

## 🙏 Credits

* Thanks to [**Orion**](https://github.com/kittycat2002) for the original [Level Endurance and Strength](https://github.com/kittycat2002/LevelEnduranceAndStrength)

## 📄 License

Distributed under the MIT License. See `LICENSE` for more information.

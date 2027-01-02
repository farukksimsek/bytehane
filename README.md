<h1 align="center">RIG & REPAIR</h1>

<p align="center">
  A cozy 3D PC store and repair shop simulator.<br>
  Repair computers, build PCs from scratch, design gaming setups and grow a small shop into the biggest tech store in town.
</p>

<p align="center"><b>English</b> · <a href="README.tr.md">Türkçe</a> · <a href="README.es.md">Español</a></p>

<p align="center">
  <a href="https://github.com/farukksimsek/rig-and-repair/releases/latest/download/RigAndRepair-Windows.zip"><img src="docs/download.svg" alt="Download for Windows" width="300" align="middle"></a>&nbsp;
  <a href="https://github.com/farukksimsek/rig-and-repair/releases"><img src="https://img.shields.io/github/downloads/farukksimsek/rig-and-repair/total?style=for-the-badge&label=downloads&color=0f8a8a" alt="Total downloads" align="middle"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/platform-Windows-0078D6" alt="Platform: Windows">
  <img src="https://img.shields.io/badge/made%20with-Unity%206-222222?logo=unity" alt="Made with Unity 6">
  <img src="https://img.shields.io/badge/languages-EN%20%C2%B7%20TR%20%C2%B7%20ES-0f8a8a" alt="Languages: English, Turkish, Spanish">
</p>

<p align="center">
  <img src="docs/magaza.jpg" alt="The shop" width="820">
</p>

| | |
|---|---|
| ![Computer repair](docs/tamir.jpg) | ![PC building](docs/montaj.jpg) |
| ![Benchmark](docs/benchmark.jpg) | ![Gaming setup](docs/setup.jpg) |
| ![Product catalog](docs/katalog.jpg) | ![Expanded shop](docs/buyuk.jpg) |

## Play

1. Download [the zip](https://github.com/farukksimsek/rig-and-repair/releases/latest/download/RigAndRepair-Windows.zip) and extract **all of it** into a folder.
2. Open `RigRepair.exe` inside the `RigAndRepair` folder.

Requires 64-bit Windows 10 or 11. No internet connection is needed, and your saves stay on your own computer.

**Seeing a Windows warning?** The game isn't code-signed, so Windows may show an "unknown publisher" warning.

**Languages:** English, Turkish, Spanish. Switch any time on the main menu or in **Settings > Language**.

## What's in the game

- **Shop:** 156 products, shelves and stock, your own prices, suppliers, a till and six customer types.
- **Computer repair:** 12 different faults. Undo the screws, clean the dust, replace parts, apply thermal paste and run the final test.
- **PC building:** socket, RAM, case and power compatibility; fit the parts by hand, connect the cables and run a benchmark.
- **Gaming setups:** design a desk that suits the customer's budget and taste.
- **Progress:** 9 shop expansions, equipment, skills, staff, events and decoration.

All brands and game titles in the game are fictional.

---

# For developers

Unity **6000.7.1f1 LTS** (x64), URP, Input System, UI Toolkit. No paid plugins. Code comments, editor menus and test output are in Turkish.

## Setup

1. Sign in to Unity Hub and activate a free **Personal** license.
2. In the Hub, choose *Add project from disk*, pick this folder and open it with **6000.7.1f1**.
3. Data, prefabs, icons and all five scenes are included. If you change the catalog code, regenerate them from the **RigRepair** menu.
4. Open `Assets/Scenes/MainMenu/MainMenu.unity` and press Play.
5. For a Windows build, use **RigRepair > 3. Windows Build Al**. Output: `Build/RigRepair/RigRepair.exe`.

## Controls

| Key | Action |
|---|---|
| WASD / arrow keys | Walk |
| Left mouse button | Select, interact, drag parts |
| Right mouse button | Turn the camera at a workbench |
| Mouse wheel | Smooth zoom |
| E | Interact with the nearest object |
| TAB / J | Management / jobs |
| R / X | Rotate / remove (decoration and setups) |
| ESC | Back, pause |

## Folders

- `Assets/Scripts`: game code, one folder per system (Core, Store, Customers, Repairs, PCBuilding, SetupDesign, Progression, Employees, UI, Save ...)
- `Assets/Resources/Lang`: translations. The Turkish text in the code is the key; `en.json` and `es.json` hold the translations.
- `Assets/ScriptableObjects`: products, PC parts, customers, faults, expansions and events, editable in the Inspector.
- `Assets/Prefabs`, `Assets/Art`: models. To replace a product's model, assign your own prefab to its `prefab` field.
- `Assets/Editor`: content and scene generators, build tool. **Warning:** regenerating content rewrites the data files from `Catalog.cs` (GameConfig is kept).
- `Assets/Tests`: rule tests (Window > General > Test Runner).
- `Tools`: Python scripts that generate covers, textures and sounds.

## Adding a language

Add the language to `Codes` and `LangNames` in `Assets/Scripts/Core/Loc.cs`, copy `en.json` under the new code, translate the `v` values, add the printed words to `Tools/make_prints.py` and regenerate the content. Write `{0:|day|days}` where the wording depends on the number.

## Saves

`%USERPROFILE%\AppData\LocalLow\farukksimsek\Rig & Repair\saves`. There are three slots; each save has a backup that is used if the file is damaged. Open the folder from the game with **Settings > Saves > Open folder**. Saves from the first version, released as "Bytehane", are copied over on first launch.

## Copying the game to another computer

Copy the whole `Build/RigRepair` folder; `RigRepair.exe` alone is not enough. The `..._DontShipItWithYourGame` folders are not needed.

The font (Inter, SIL Open Font License) is embedded in the game.

## Automated play test

After building, this command plays the game from start to finish with a virtual mouse and keyboard. Results and screenshots are written to the given folder, and your own saves are not touched.

```powershell
.\Build\RigRepair\RigRepair.exe -rigrepair-test .\TestSonucu -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
```

Add `-rigrepair-part` to run some parts only: `gez, satis, tamir1, tamir2, tamir3, topla, setup, dekor, personel, yazi, kayit` (comma-separated), and `-rigrepair-lang en|tr|es` to choose the language.

## License

All rights reserved. You are free to download and play the game, share videos of it and read the code, but not to copy, modify or republish it. Details: [LICENSE](LICENSE)

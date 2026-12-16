# ThermalFlaskMod

A mod for The Long Dark. Adds two separate sliders that control how fast
the Insulated Thermos cools down — indoors and outdoors.

Range: 0.10x – 5.00x, where 1.00x is vanilla behavior.
Below 1.0x means the thermos cools down slower and stays warm longer.

The thermos can also be repaired from its inspect screen with scrap metal and
simple or quality tools. By default, 1 scrap metal restores 25% condition, with
a base time of 60 minutes that the game may shorten. The settings let you turn
repair off and change its cost, condition restored and time, as well as how
fast the thermos wears out over time (0x – 5x, fall damage is not affected).

The thermos capacity can be raised from the vanilla 0.8 L up to 3 L, and it can
also store stews and home-made soup, one kind of dish per thermos. If you remove the mod, anything the
vanilla thermos would not accept (stews, contents above 0.8 L) is lost when the
save loads, so empty your thermoses first.

Supported languages: all 19 languages of the game — English, German, Russian,
French, Japanese, Korean, Chinese (Simplified/Traditional), Swedish, Turkish,
Norwegian, Spanish, Portuguese (Portugal/Brazil), Dutch, Finnish, Italian,
Polish and Ukrainian. Setting names and descriptions switch automatically with
the game's language.

## Requirements

- [MelonLoader](https://melonwiki.xyz/)
- [ModSettings](https://github.com/DigitalzombieTLD/ModSettings) **v2.2.6 or
  newer**, by Digitalzombie and zeobviouslyfakeacc. It adds the in-game
  settings menu and is already included in `ThermalFlaskMod.zip`. Version 2.2.5
  throws an error on game 2.61, so replace it if you have it.

## Installation

1. Install [MelonLoader](https://melonwiki.xyz/) on the game.
2. Download `ThermalFlaskMod.zip` from [Releases](../../releases) and
   extract both files into the game's `Mods` folder:
   - `ThermalFlaskMod.dll`
   - `ModSettings.dll` (v2.2.6; skip it if you already have a newer version)
3. Launch the game. The settings are located at:
   `Settings -> Mod Settings -> Thermal Flask`

## Building from source

Requires the .NET 6 SDK and the game installed with MelonLoader (the
generated Il2Cpp assemblies must exist under
`MelonLoader/Il2CppAssemblies`), with `ModSettings.dll` in the `Mods` folder.

1. Open `ThermalFlaskMod.csproj` and set your game path in
   `<TheLongDarkPath>`.
2. `dotnet build -c Release`

The built `ThermalFlaskMod.dll` is copied into `Mods` automatically if
that folder exists at the configured path.

## Known MelonLoader issue

If the MelonLoader console doesn't show up on launch and mods don't load,
this is a known issue caused by a change in Windows' DLL search order.
Renaming `version.dll` to `winhttp.dll` in the game folder fixes it.

## License

MIT — see [LICENSE](LICENSE).

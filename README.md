# ThermalFlaskMod

A mod for The Long Dark that gives the Insulated Thermos more to do. Every
feature has its own settings, so you can turn off what you don't want.

### Cooling

Two separate sliders control how fast the thermos cools down, indoors and
outdoors. Range: 0.10x – 5.00x, where 1.00x is vanilla behavior. Below 1.0x
means the thermos cools down slower and stays warm longer.

### Heating by a fire

Put the thermos down next to a burning fire and it warms up together with its
contents. By default a cold thermos is fully hot after 60 in-game minutes
(10 – 180 in the settings). It doesn't heat up while it's in your backpack. The
thermos also shows how hot it is, in percent.

### Drinking from the radial menu

Thermoses with something inside appear among the drinks in the radial menu. If
you stop halfway, the rest goes back into the thermos. When it holds several
drinks, you can choose whether the one with the most or the fewest calories
goes first.

### Water

You can pour drinking water into the thermos. It goes in cold, heats up by a
fire, and warms you when you drink it hot: a liter of fully hot water gives the
same bonus as a cup of hot tea, and less or cooler water gives less. Water
doesn't mix with other drinks. Taking it out returns it to your water supply.

### Capacity and stews

The capacity can be raised from the vanilla 0.8 L up to 3 L. The thermos can
also store stews and home-made soup, one kind of dish per thermos. Tea, coffee
and opened tomato soup go in as usual. Solid food and canned drinks don't.

### Repair and wear

The thermos can be repaired from its inspect screen with scrap metal and simple
or quality tools. By default, 1 scrap metal restores 25% condition, with a base
time of 60 minutes that the game may shorten. The settings let you turn repair
off and change its cost, condition restored and time, as well as how fast the
thermos wears out over time (0x – 5x, fall damage is not affected).

A repair can fail, like other repairs in the game: the scrap metal is used up
and the condition stays the same. The game shows the chance before you start. A
thermos worn out to 0% can't be repaired, so don't wait that long.

### Before you remove the mod

Empty your thermoses first. Anything the vanilla thermos would not accept
(water, stews, contents above 0.8 L) is lost when the save loads without the
mod.

### Languages

Supported languages: all 19 languages of the game — English, German, Russian,
French, Japanese, Korean, Chinese (Simplified/Traditional), Swedish, Turkish,
Norwegian, Spanish, Portuguese (Portugal/Brazil), Dutch, Finnish, Italian,
Polish and Ukrainian. Setting names and descriptions switch automatically with
the game's language.

## Requirements

- [MelonLoader](https://melonwiki.xyz/)
- [ModSettings](https://github.com/DigitalzombieTLD/ModSettings) **v2.2.6 or
  newer**, by Digitalzombie and zeobviouslyfakeacc. It adds the in-game
  settings menu. Get it from its own page: it is not included in this mod's
  download. Version 2.2.5 throws an error on game 2.61, so replace it if you
  have it.

## Installation

1. Install [MelonLoader](https://melonwiki.xyz/) on the game.
2. Install [ModSettings](https://github.com/DigitalzombieTLD/ModSettings)
   v2.2.6 or newer.
3. Download `ThermalFlaskMod.zip` from [Releases](../../releases) and
   extract `ThermalFlaskMod.dll` into the game's `Mods` folder.
4. Launch the game. The settings are located at:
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

# Junkyard Classics

Two old workhorses for **Nuclear Option**, pulled from the scrapyard and given new paint: the **Mi-24** gunship and the **Mi-8MT** transport. Worn, loud, and both rank 1.

![Junkyard Classics](media/hero.jpg)

**Pre-release.** Made for game version 0.35. Multiplayer is **experimental**; expect that everyone on the server needs the mod.

**[Download the newest version](https://github.com/HoneyCEP/junkyard-classics/releases)**: open the release and take `Junkyard_Classics.zip` under "Assets".

## Mi-24 Hind

- Rank 1, price 28M, crew of two in separate round canopies
- **Two noses to choose from**: a ball turret with a four-barrel 12.7 mm Yak-B (1470 rounds), or a fixed twin 30 mm cannon (250 rounds)
- Six pylons for the game's own rockets, bombs, heat seekers and anti-tank missiles
- The cabin takes a squad of 8, door guns with gunners, or a field rearm kit
- Own flight model (experimental): fast in a straight line, heavy in turns, and lazy in a hover with full weapons, because the wings block part of the rotor's air

![Mi-24 noses](media/noses.jpg)

## Mi-8MT Hip

- Rank 1, price 18M
- The cabin takes 16 soldiers, vehicles and supplies through Manage Cargo, or a field rearm kit
- Rear doors that open, or stay at home to save weight
- **Door guns**: a 12.7 mm NSV heavy machine gun with its gunner in the left door, and another one at the right front window. Pick one, both or none (600 rounds each)
- Six pylons for rockets, bombs and simple missiles. A side without weapons flies without its rack
- **Jammer kit**: two large panels on the sides and an operator's room in the cabin, with a bigger battery. It jams radars to the left and right, up to 25 km away, and takes the place of all weapons and cargo

![Mi-8MT](media/mi8.jpg)

![Mi-8MT door guns](media/mi8_guns.jpg)

![Jammer kit and operator's room](media/jammer.jpg)

## Both

- Detailed cockpits with working dials, moving stick, lever and pedals
- **Field rearm kit**: land anywhere, stand still for 60 seconds, and the crew refills your weapons
- They break into pieces in a crash, with ribs and machinery behind the skin
- Four paints each: two for Boscali, two for Primeva
- They start from helipads and hangars that take the game's larger helicopters

![Skins](media/skins.jpg)

![Mi-24](media/mi24.jpg)

![Cockpits](media/cockpits.jpg)

![Cabins](media/cabins.jpg)

The pictures were taken in the editor, not in the game.

**Goes with:** [SAH-8 Tur: Hip Replacement](https://github.com/HoneyCEP/sah8-tur), the rebuilt one. Both can be installed together.

**More weapons:** with [Kuznia Arsenal](https://github.com/HoneyCEP/kuznia-arsenal) 0.4.3 installed, a bay with boxes of walking mines appears for the Mi-8MT's cabin. It is optional.

## Install

**You need:** Nuclear Option 0.35, BepInEx 5 and [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) 2.2.2 or newer.

1. Close the game.
2. Download `Junkyard_Classics.zip` from Releases.
3. Unpack it into `BepInEx/plugins/Junkyard_Classics/`. Keep the `.nobp` and the `.dll` together.
4. Updating? Delete the old `.nobp` first, so only one version is there.

## Known limits

- Multiplayer is experimental.
- This is an early version. Flight model, armour, price and weapons may still change.
- Mi-24: braking hard with the throttle closed can bring the overspeed warning.
- Mi-24: after an explosion very close by, a blade can touch her own exhaust.
- In the game's log the helper is called "Hip and Hind Rules". With both mods installed the log says one copy was skipped. That is normal.

Found a problem? Open an issue and add your `BepInEx/LogOutput.log`.

## How it was made

- **AI-assisted.** The models, textures, code and builds were made with substantial help from an AI agent (Claude), directed and flight-tested by HoneySelect.
- The airframes, rotors, cockpits, own weapons and all textures in the mod were made for it. Photos, manuals and drawings of real helicopters were used for looking and measuring only and are not included.
- Crew, soldiers, most weapons, sounds, effects and other stock parts are the game's own. They are linked through Blueprinter and are not included as files. Some settings and prefabs are edited copies of the game's, made with Blueprinter.
- `HipRules.dll` is a helper: dials, controls, landing gear, cabin, rearm kit, jammer, crash pieces. Its full source is in [`src`](src).

## Credits

- HoneySelect: idea, design direction, testing
- nikkorap: [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases)
- Shockfront Studios: Nuclear Option

A fan project, not affiliated with Shockfront Studios. Terms of use: [LICENSE.md](LICENSE.md).

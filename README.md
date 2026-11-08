# PipTip

Source: https://github.com/jamesplotts/piptip
Download: https://www.nexusmods.com/railroader/mods/2046 (or the GitHub releases)

A Railroader mod for the 0.6 "Maintenance of Way" built-in mod loader. It works on the row of car pips below the selected engine's name, in the controls panel at the bottom of the screen.

- **Hover a pip** to see that car in a callout styled like the Tab tags, colored by the car's destination. The callout shows:
  - the car's destination or train;
  - its freight (or Empty), or its passengers;
  - its condition and wheel oil, in amber under 70% and red under 40%;
  - its handbrake, hotbox and derailed warnings.

  Hovering an engine or its tender shows the pair together: the engine's info, the coal and water (or fuel), and the condition and oil of both cars. It also sums up the whole train: cars, tons and length, loaded and empty cars, where the cars are going, and the steepest grade the train's engines can pull it up at 10 mph. That grade uses the same rating as the game's own tonnage chart (3 lb/ton rolling resistance, 20 lb/ton per 1% of grade, and a 15° curve).
- **Hover an engine in the Engine Roster** to see its whole train as a row of car icons, styled like Map Enhancer's map: the game's locomotive icon for engines, and an outlined box for each car, colored by where it's going. A train of more than 24 cars is drawn instead as rows of small pips, the game's own tiles from the train display under an engine's name, still colored by destination. The engine's fuel and water (from its tender for a steam engine) are listed first, then the same train summary. The roster's own small tooltips on that row are turned off so the two don't stack.
- **Right-click a pip** to open the game's own car menu: Inspect, Select/Deselect, Bleed, and Apply/Release Handbrake. The menu adds one more item, **Disconnect from Train**, which uncouples the car from its neighbor on the engine side and sets the car's handbrake. It closes both angle cocks first, the same as holding the game's smart-air modifier while you click a coupler, so the train doesn't go into emergency. An engine, or a steam engine's own tender, gets **Disconnect Cars from Engine** in its place. It uncouples the cars from the engine and tender the same way, and sets the handbrake on the first car. It leaves other engines coupled so an MU lash-up stays together. If the engine has cars on both sides, the item isn't shown.

- **Press Tab** for the game's floating car tags, now with more on them. Under the destination or train line, each tag shows:
  - the car's speed, condition, and wheel oil (amber under 70%, red under 40%);
  - freight cars: what's loaded, or Empty;
  - passenger cars: how many are aboard and the next checked stop (the nearest one it hasn't just called at);
  - engines: AE mode (Road, Yard, Waypoint) or Manual and the crew, the fuel and water aboard (the tender's too), and fuel economy: mpg for a diesel, and coal and water per mile for steam. Economy is counted over the miles since the last fill-up, and appears once the engine has run a mile;
  - any trouble, in red: Derailed, Hotbox, Needs oil, Handbrake, and Worn (condition under 40%).

  "Needs oil" shows once wheel oil drops under 15%. Change that, or turn any of these lines off, in `PipTip.json` in the mod's folder (written the first time the game loads the mod), then restart the game. `"richTags": false` leaves the tags as the game draws them.

## Install

1. In Railroader, turn on **Preferences > Features > Experimental > Allow Unsafe DLL Mods**, then restart the game.
2. Unzip `PipTip_<version>.zip` into `Documents\Railroader\Mods\`. You should end up with `Mods\PipTip\` holding `Info.json`, `PipTip.dll` and `0Harmony.dll`.
   - On Linux with Proton, that's the same folder inside the game's prefix: `steamapps/compatdata/1683150/pfx/drive_c/users/steamuser/Documents/Railroader/Mods/`.
3. On the main menu, open **Mods** and enable PipTip.

## Build

You need the .NET SDK (6 or later) and the game installed. The project compiles against the game's own DLLs, and none of them are committed.

```sh
cp Paths.user.example Paths.user   # then set GameDir (and ModDevDir) for your machine
dotnet build PipTip/PipTip.csproj              # Debug: copies the mod to ModDevDir
dotnet build PipTip/PipTip.csproj -c Release   # writes bin/PipTip_<version>.zip
```

Debug builds go to `Documents\Railroader\ModDev\PipTip`, which the game loads as a development pack. The game only loads a rebuilt DLL after a restart. The version number is set in `Directory.Build.props`.

## How it works

- The engine roster rows are `UI.EngineRoster.EngineRosterRow`. A postfix on `Refresh` adds a `RosterHover` component to each one.
- The strip is drawn by `UI.TrainBrakeDisplay`. A Harmony postfix on its `GetCarImage` adds a `PipHover` component to each pip, which handles the pointer events. The air-joint markers overlap the pips, so they're made click-through.
- The Tab tags are drawn by `UI.Tags.TagController`. A postfix on its `UpdateTag`, which runs about once a second for each tag, adds PipTip's lines under the game's own.
- The callout is a copy of the Tab tag's callout prefab, drawn on the game's tooltip canvas. If that prefab ever goes missing, the mod falls back to the game's plain tooltip callout.
- Everything else uses the game's own calls: `CarInspector.Show`, `SetBleed`, `SetHandbrake`, and the coupler's cut lever and angle cocks. That keeps it working in multiplayer the same way the game's own buttons do.
- The patched methods aren't part of the supported modding API. If a game update changes them, PipTip logs `patching failed, mod inactive` in Player.log and leaves the game alone.

## License

MIT. Harmony (`0Harmony.dll`) is MIT-licensed, by Andreas Pardeike; its license is in `LICENSE-Harmony.txt`.

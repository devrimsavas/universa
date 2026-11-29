# Universa

![Tests](https://github.com/devrimsavas/universa/actions/workflows/tests.yml/badge.svg)

A small civilization game on the planet Torentia. You lead one of five countries.
People are born, marry, have children and die; every child inherits eye color
genes from its parents, and every family can be traced back through the
generations. Farms must feed everyone, industry builds houses and pays for new
land, science unlocks technologies, and the neighbours are hungry for land too.

![Universa](docs/screenshot-1.png)

**New to the game?** Read the illustrated guide: [How to Play (PDF)](docs/Universa_How_to_Play.pdf).

## From console to desktop

Universa started as a C# console program built with Spectre.Console: a menu of
letters, tables printed year by year, and the simulation logic mixed with the
code that drew the screen.

This version separates the two:

1. **The rules moved into `Universa.Core`**, a class library that only changes
   the game state. It never prints anything, so it can be tested on its own.
2. **The screen became an Avalonia 12 app** on top of that core: a map drawn tile
   by tile, live panels, charts and a family tree browser, with MVVM bindings
   instead of `Console.WriteLine`.
3. **Both layers are tested**: xUnit for the simulation, and headless Avalonia
   tests that open the window and drive it like a player, without a screen.

The result runs on Windows, Linux and macOS from the same code. The same core
could just as well drive a console or web version again.
screenshots 

![Game Screen](docs/screenshot-2.png)

![World Population](docs/screenshot-3.png)

## Run

Requires the .NET 10 SDK.

```
dotnet run --project src/Universa.App
dotnet test
```

## Projects

| Project                    | What it is                                                     |
| -------------------------- | -------------------------------------------------------------- |
| `src/Universa.Core`        | Game state and rules. No UI code, never writes to the console. |
| `src/Universa.App`         | Avalonia 12 desktop app (MVVM with CommunityToolkit.Mvvm)      |
| `tests/Universa.Tests`     | xUnit tests for the simulation                                 |
| `tests/Universa.App.Tests` | Headless Avalonia tests for the window and view model          |

### Core

| File              | Contents                                                                        |
| ----------------- | ------------------------------------------------------------------------------- |
| `Models/`         | `Person`, `Country`, `Tile`, technologies, records for logs, events and reports |
| `Rules.cs`        | Every balance number in one place                                               |
| `World.cs`        | The game state, map and family tree queries, settle/attack/research actions     |
| `WorldFactory.cs` | Terrain generation, start territories, the first 200 people                     |
| `Simulation.cs`   | One year: events, jobs, food, housing, research, deaths, marriages, births      |
| `Ai.cs`           | How the other four countries decide                                             |
| `Reports.cs`      | Year-end report and advisor tips                                                |

## How to play

The clock runs by itself (Slow / Normal / Fast / Turbo, `Space` pauses).

- **Labor:** three sliders split your workforce (ages 16-64) into farmers,
  workers and scientists. The hint under the sliders tells you how much food
  your farmers will grow compared with what your people eat.
- **Food:** a farmer grows 2.2 food a year, an adult eats 1. Each tile has farm
  slots (plains 6, hills 3, forest 2); farmers beyond the slots produce only 25%.
  Food left over spoils by 25% a year. A shortage means famine: children and the
  elderly die first and few babies are born.
- **Industry** builds houses automatically (up to half the stock each year) and
  pays for new land. Without free houses few children are born.
- **Science** researches the technology you choose in the Country tab.
- **Land:** click a wild tile next to your border and press _Settle_. The cost
  grows with the size of your country.
- **War:** click a neighbour's border tile and press _Attack_. The chance depends
  on the size of both workforces; soldiers die on both sides.
- **Reports:** every year, every 10 years or never, with advisor tips.

## What was fixed from the old version

- Person ids came from each country's highest id, so two countries could create
  the same id and family trees pointed at the wrong person. Ids are now global
  and never reused; the dead stay in the family tree.
- Nobody over 70 ever died. Mortality now rises with age at every age.
- The "born" counter was always 0 (it counted before the births happened).
- Widows and widowers stayed married to the dead and could never marry again.
- Siblings and cousins could marry. Marriages now check two generations back.
- A new planet kept the old family tree.
- Gender counts were only updated when one menu item was used.
- Setting a tile owner before the map was shown silently did nothing.
- Resources never changed and jobs had no effect. Now everything is produced and used up.
- Simulation code printed to the console; now the core only changes state and
  the app decides how to show it.

## Balance

With the AI playing every country for 100 years, countries grow from 40 to
about 1,000 people, learn all 8 technologies and expand from 22 to 30-40 tiles
before land runs out. A player who never touches the controls stays around 400
with recurring famines. The test `Sensible_play_beats_doing_nothing` checks this.

# Expansion Store

Adds the Expansion Hub to SPT 4.1. Spend TarCoins on clothing, stash upgrades, hideout styles, skip tokens and offers from other mods.

## Table of Contents

- [Features](#features)
- [Installation](#installation)
  - [Recommended mods](#recommended-mods)
- [The store](#the-store)
  - [Tabs](#tabs)
  - [TarCoins](#tarcoins)
  - [Tokens](#tokens)
- [Settings](#settings)
  - [In the game](#in-the-game)
  - [Server](#server)
- [Add-ons and mods](#add-ons-and-mods)
  - [Install an add-on](#install-an-add-on)
  - [Make your own](#make-your-own)
- [Fika](#fika)
- [Reporting a problem](#reporting-a-problem)
- [Uninstall](#uninstall)
- [Build this repository](#build-this-repository)
- [Credits and licence](#credits-and-licence)

## Features

- The Expansion Hub page inside the game, opened with the **EXPANSIONS** button in the main menu
- Clothing, full outfits, voices, stash lines, hideout styles and gift packs
- Tokens that finish a task, a hideout upgrade or a craft
- An exchange from TarCoins to roubles, dollars, euros and GP coins
- Daily Deals: random cards on sale, new ones every day
- Other mods and add-ons can add their own tabs and cards

## Installation

1. Close the game and the server.
2. Install [Duckium](https://github.com/hjal-dev/Duckium) first.
3. Unzip `ExpansionStore-<version>.zip` into your SPT folder.
4. Start the server, then the game. Press **EXPANSIONS** in the main menu.

You should now have:

- `BepInEx/plugins/ExpansionStore`
- `BepInEx/plugins/Duckium`
- `SPT_Runtime/user/mods/ExpansionStore`
- `SPT_Runtime/user/mods/ExpansionStoreCompatibility`, which lets older add-on mods find the store

### Recommended mods

- [TarCoin Rewards](https://github.com/hjal-dev/TarCoin-Rewards): earn TarCoins from achievements, tasks, raids, bosses and safes.
- [WTT Content Backport](https://sp-mod.com/mod/2512/wtt-content-backport) adds newer Tarkov items.
- [Skipper](https://github.com/acidphantasm/SPT-Skipper) is needed to use Task Skip tokens.

## The store

### Tabs

| Tab | What's in it |
|---|---|
| Hot | A selection from the other tabs |
| Daily Deals | Random cards for 15 to 35% less. New ones every day at midnight, the same for everyone on the server |
| Battle Pass | Season cards |
| Apparel | Themed bundles, full outfits, uppers and lowers |
| Stash | Extra stash lines |
| Hideout | Hideout styles |
| Voice | Voices |
| Special Offers | Other offers |
| Gift Codes | SPT's gift packs, each once. You can buy them again after a prestige |
| Kits | Empty until an add-on puts cards in it, and hidden until then |
| Tokens | Skip tokens |

Items arrive by mail. Clothing, voices and hideout styles unlock permanently.

Tokens and the exchange never go on sale. Cards from add-ons only do if their creator allows it.

### TarCoins

Click your balance in the store to open the Exchange.

| You pay | You get |
|---|---|
| 1 TarCoin | 1 000 roubles |
| 1 TarCoin | 8 dollars |
| 1 TarCoin | 7 euros |
| 15 TarCoins | 2 GP coins |

You can exchange up to 1 000 TarCoins every 12 hours. Both numbers are in the [server settings](#server).

### Tokens

| Token | What it does | 1 | 3 | 5 |
|---|---|---|---|---|
| Task Skip | Finishes one task. Not for daily and weekly tasks. Needs the Skipper mod | 500 | 1 350 | 2 000 |
| Upgrade Skip | Finishes a hideout upgrade, 1 token per 6 hours left | 100 | 270 | 400 |
| Craft Skip | Finishes a craft, 1 token per 6 hours left. Not for the Bitcoin farm, Water collector, Scav case or Cultist circle | 50 | 135 | 200 |

**Where to use them**

- **Task Skip:** open an active task at the trader and press **SKIP** next to **COMPLETE**.
- **Upgrade Skip and Craft Skip:** press the skip icon on the upgrade or craft in the hideout.

A task finished with a token pays its normal rewards, but no TarCoins. That includes TarCoin items that another mod puts in a task's rewards.

With Skipper installed, the store hides Skipper's own buttons, so skipping a task costs a token. To skip tasks with Skipper itself, turn off F12 > Expansion Store > **Task Skip tokens**.

## Settings

### In the game

F12 > Expansion Store:

| Setting | Default | What it does |
|---|---|---|
| Enable Expansion Store | On | Adds the EXPANSIONS button. Needs a game restart |
| Store music | Off | Plays the store's music instead of the menu music. Uses the game's Music volume |
| Task Skip tokens | On | Only matters with Skipper. Off: Skipper works like normal, and you can't buy or use Task Skip tokens |
| Smooth scrolling | On | Scrolling glides a little instead of jumping |
| Corner button X and Y offset | 0 | Moves the EXPANSIONS button |
| Reset TarCoins | | Sets your TarCoins to 0 for a fresh start. You keep everything you bought and your tokens. It asks first, and it can't be undone |

You keep your TarCoins after a prestige.

### Server

`SPT_Runtime/user/mods/ExpansionStore/config.json`, read when the server starts:

| Setting | Default | What it does |
|---|---|---|
| `stashRowsCap` | 80 | The most stash lines one profile can buy |
| `exchangeLimitTarCoins` | 1000 | The most TarCoins a user can exchange in one period |
| `exchangeWindowHours` | 12 | How long that period is, in hours |
| `randomSales` | `true` | `false`: no Daily Deals |
| `randomSaleCards` | 8 | How many cards are on sale each day |
| `randomSaleMinPercent`, `randomSaleMaxPercent` | 15, 35 | The smallest and biggest sale, in steps of 5% |
| `writeApiSnapshot` | `true` | Writes the item and store data that Expansion Store Studio reads |
| `debugGrantEnabled` | `false` | Adds a button in F12 that gives you TarCoins for testing |
| `loadExampleExtension` | `false` | Loads local extensions whose folder names start with `_` |

## Add-ons and mods

### Install an add-on

Unzip it into your SPT folder and restart the server. Add-ons are in `SPT_Runtime/user/mods/ExpansionStore/addons`. If a card gives an item from another mod, you need that mod too.

### Make your own

- **Without code:** use Studio from [Expansion Store API & Studio](https://github.com/hjal-dev/ExpansionStore-API) to make tabs and cards.
- **From your own mod:** the `ExpansionStore.Api` NuGet package. The full guide, templates and examples are in the **ExpansionStore-API** repository.

## Fika

The store needs no extra files for Fika.

- **Server:** the `user/mods/ExpansionStore` folder. It keeps everyone's TarCoins.
- **Everyone who plays:** the `ExpansionStore` and `Duckium` plugins.
- **Headless client:** nothing. If the plugin is there, it switches itself off.

## Reporting a problem

Include steps to reproduce the issue and both logs:

- `BepInEx/LogOutput.log`, from the game
- the newest file in `SPT_Runtime/user/logs/spt`, from the server

Grab the logs before restarting the game.

## Uninstall

Delete the two `ExpansionStore` folders. Delete `Duckium` too if no other mod uses it. Mods that need the store, like TarCoin Rewards, have to go as well.

Your purchases stay in your profile. Your TarCoin history is in `SPT_Runtime/user/mods/ExpansionStore/data`, so keep that folder if you plan to come back.

## Build this repository

| Folder | What's in it |
|---|---|
| `Server/ExpansionStore` | The server mod and the store page |
| `Client/ExpansionStore` | The client plugin |
| `Client/ExpansionStore.Browser` | Shows the page in game through Duckium |
| `Tools` | Scripts and small tools used to make the store |

Put the [ExpansionStore-API](https://github.com/hjal-dev/ExpansionStore-API) and [Duckium](https://github.com/hjal-dev/Duckium) repositories next to this one. The game and SPT DLLs aren't included: copy them from your own SPT 4.1 install into `References` (server DLLs go in `References/Server`).

Build Duckium's Unity plugin first. Then build the Store client, browser bridge and server. Use the same configuration for all four builds. The browser bridge reads Duckium's DLL from `Duckium/Unity/bin/<configuration>/`.

From the ExpansionStore repo, for a Release build:

```powershell
dotnet build ../Duckium/Unity -c Release
dotnet build Client/ExpansionStore -c Release
dotnet build Client/ExpansionStore.Browser -c Release
dotnet build Server/ExpansionStore -c Release
dotnet build Server/ExpansionStoreCompatibility -c Release
```

The store pictures and sounds are in the release ZIP. Keep your local copies in the source folders before running `Tools/Build-Release.ps1`. That script packages the Store and uses the Duckium Unity build you made above.

## Credits and licence

- Store page and catalog adapted from [Single Player Tushonka](https://github.com/SP-Tushonka/server-csharp) by Archangel, based on [SPT](https://github.com/sp-tarkov/server-csharp).
- Store artwork and videos are from Escape from Tarkov by Battlestate Games. The clock and trophy token icons are by Sage.
- TarCoin model and item settings are from WTT Content Backport by Welcome To Thursday, used with permission.
- [Duckium](https://github.com/hjal-dev/Duckium) uses [Servo](https://github.com/servo/servo). Both use MPL 2.0.

CC BY-NC-SA 4.0, see [LICENSE.md](LICENSE.md).

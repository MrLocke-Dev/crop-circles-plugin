# Crop Circles plugin: setup and testing

The plugin covers:

- **Welcome panel:** Home, Shop, Rules, Grow Guide, Wipe Info and Commands tabs.
- **Clones:** six strains, sold as packs on Silk Road at a dealer PC (there's no Shop tab in the welcome panel any more; `/shop` just says where to go).
- **Coloured buds:** strain plants show berry buds in their colour when ripe.
- **Admin test bench:** `/cctest`.

Works on **Oxide/uMod** and **Carbon**.

> **Status: written but not yet run on a server.** I couldn't compile it against Rust's own files, so expect to fix a small error or two the first time it loads. The most likely spots are listed under *If it doesn't load* below.

---


## Design and plugin stay in sync

The welcome panel design canvas and this plugin must always match. Every change to one is made
to the other at the same time: layout, text, colours and pictures. See `CLAUDE.md` for the full rule.

## 1. Install

1. Images: nothing to do. The plugin loads them from this repo's `images/` folder by default (`https://raw.githubusercontent.com/MrLocke-Dev/crop-circles-plugin/main/images/`). If you host them elsewhere, keep the file names and change `Image base URL`.
2. Copy `CropCircles.cs` into `oxide/plugins/` (Oxide) or `carbon/plugins/` (Carbon).
3. The plugin creates its config file on first load. Open it in `oxide/config/CropCircles.json` (or `carbon/configs/`) and set:
   - `Discord invite`, `Store URL`, `Next wipe (UTC, ISO 8601)`, `Map label`, `Crop yield label`.
   - `Shop currency`: `Scrap`, `Economics` or `ServerRewards`. The last two need that plugin installed.
   - Each strain's `Price`.
4. Reload: `oxide.reload CropCircles` (or `c.reload CropCircles`).
5. Optional: install **ImageLibrary**. Images then load once and are cached; without it, each player's game downloads the images straight from your link.

Give yourself test access: `oxide.grant user <yourname> cropcircles.admin`. Admins (`ownerid`) have it automatically.

## 2. Check the console on load

On load, the plugin prints the prefabs it found:

```
Hemp prefab: assets/prefabs/plants/hemp/...
Bud prefab (red): assets/prefabs/plants/berry/...
...
```

The plugin asks the Hemp Clone and berry clone items which plant they grow into, so the paths should always be found. If any line says **NONE** or **not found**, run `cropcircles.prefabs hemp` or `cropcircles.prefabs berry` in the server console. It lists every matching prefab path; put the right one under `Hemp plant prefab override` or `Berry bush prefab overrides` in the config.

## 3. Test bench: `/cctest`

The bench sits on the right half of the screen so the plant under your crosshair stays visible.

| Control | What it does |
|---|---|
| **GIVE 5** | Puts a pack of 5 clones of that strain in your inventory, free. Use this to test real planting in a planter. |
| **SEEDLING … DYING** (per strain) | Spawns a plant of that strain where you're looking, at that stage. Buds appear when it's at a bud stage. |
| **Plant you're looking at · set stage** | Changes the plant under your crosshair to that stage. |
| **WHAT IS THIS?** | Says what your crosshair is on. If it says **BUD bush**, the aim test failed at that angle. |
| **BUDS OFF / ON** | Removes or brings back every bud bush instantly. |
| **FLIP BUDS** | Turns the bud bush upside down so its berries hang down into the hemp from above. Moves it near the top of the plant to start. |
| **UP / DOWN 5cm, UP / DOWN 25cm** | Moves the buds up or down inside the plant, live. Saved to the config. |
| **TOP BUD row** | A second, smaller berry bush near the top of the plant. Rust can't shrink objects, so "smaller" means a younger growth stage: **SIZE: NEXT STAGE** cycles Sapling → Mature → Fruiting → Ripe. Also has its own height buttons, flip and on/off. It follows the main bud's sideways position and turn (**FOLLOW MAIN**), and its own **LEFT / RIGHT / FORWARD / BACK / TURN** buttons add a fine-tune on top; **RESET** clears that fine-tune. |
| **LEFT / RIGHT / FORWARD / BACK 5cm, TURN 45°** | Nudges the buds sideways or turns them, relative to the plant, to centre them. **RESET SIDEWAYS** puts them back in the middle. |
| **RESPAWN** | Rebuilds all buds, e.g. after changing a colour in the config. |
| **BUDS FROM FRUITING** | Switches between buds at Ripe only, and at Fruiting + Ripe. |
| **FREEZE / UNFREEZE TESTS** | Frozen test plants stay at the stage you picked; unfrozen ones grow normally. |
| **REMOVE ALL TEST PLANTS** | Clears every plant spawned from the bench. |

The **BUD PREFAB** column shows `ok` or `MISSING` for each strain's colour.

### Suggested test run (matches the Strain visuals board)

1. Spawn each strain at **RIPE**. Check the colours, and use **BUDS UP / DOWN** until the berries sit in the colas.
2. Walk around each plant using **WHAT IS THIS?**. The crosshair should land on the hemp, not the bush.
3. Try to pick, take a cutting from and hit a bud bush. All three should do nothing.
4. **GIVE 5**, plant them in a large planter, and use the stage buttons on the plants you're looking at. Harvest one and check the bush disappears.
5. Restart the server. Buds should come back on the right plants.
6. Spawn about 200 plants and watch server FPS. Lower `Maximum bud bushes on the server` if needed.

## Bud defaults

Out of the box the main buds are flipped upside down at 0.85 m (0.05 m to the side, turned 90°), and the smaller top bud is a flipped Sapling-stage bush at 1.1 m (fine-tuned +0.05 / −0.05 m and +45°). Buds show at Fruiting and Ripe, and at Mature the plant shows just the smaller top bud (**MATURE: TOP BUD** on the test bench). The top bud at **Mature** and at **Fruiting** each have their own position, turn, size and flip in the **TOP BUD AT …** section (pick **MATURE** or **FRUITING**), because the plant is a different height at each stage. Fruiting always shows its top bud; **COPY FROM TOP** starts it from the normal top bud settings.

Each strain can have a **dry-looking plant** (`Dry-looking plant` per strain, or the **FRESH / DRY PLANT** button on the test bench). Rust can't recolour the real plant, so the plugin tucks a decorative hemp frozen at the Dying stage inside it; the real plant keeps growing and harvesting normally, with dried brown leaves mixed through it. Rust only has one full-size Dying model, so the dry plant is sunk into the soil by a different amount at each stage to match the real plant's size. Tune it on the test bench's **DRY PLANT** page: pick a stage, use **SPAWN TEST PLANT AT THIS STAGE**, then move it **UP / DOWN / LEFT / RIGHT / FORWARD / BACK**, **TURN** it, or **HIDE** it at that stage. Change any of it from `/cctest`; it saves to the config.

## Strain pictures

The shop cards and the strain name bar use illustrations of each strain's plant (in-game leaf colours, berry buds in the strain's colour; more Y genes = more berries) (`images/strain_*.png`).

### Inventory icons

Clone items show their strain's picture in the inventory with no Workshop or Steam step: see
"Clone inventory icons" below. The source art for those icons is in `workshop/` (512×512); the plugin uses the
256×256 copies `images/icon_*.png`.

## Look-at strain name

When a player's crosshair is on a strain plant (or its buds), a small label appears just above the crosshair with a dot in the strain's colour and its name and genes. It uses normal UI, so it needs no special flags. Rust's own plant panel (the one that says **Hemp**) is drawn by the game and can't be renamed by a server. To cover that word with the strain name, change `Look-at label position from screen centre` and `Look-at label size` in the config (the defaults are measured to sit over the title at 1920×1080). The same label shows when your crosshair lands on a bud bush, so it also covers the berry panel's title, and the bud bushes carry the strain's genes so that panel's genes are right too. By default it sits exactly over the title bar of Rust's plant panel (measured at 1920×1080) with a solid background, so the panel reads e.g. **● BLUE DREAM** instead of HEMP or BLACK BERRY. Turn it off or change the wording with `Show strain name in the UI when looking at a strain plant` and `Look-at label text`.

Like Rust's own plant panel, the label hides while you hold a weapon or tool: melee tools and weapons (axes, picks, swords, hammers…), guns and bows, and throwables. Each group can be switched off in the config, and `Plant label: also hide while holding these items` / `Plant label: always show while holding these items` take item shortnames for anything that doesn't match Rust. `/ccwhy` shows what you're holding and whether it hides the label.

## 4. Things to fill in


## 5. If it doesn't load

The first load is the real compile check. The lines most likely to need a tweak after a Rust update:

- **Gene code:** `GrowableGenes`, `GrowableGeneEncoding.EncodeGenesToInt / DecodeIntToGenes` and `GrowableGene.Set(...)`.
- **`OnGrowableStateChange` hook:** this keeps bud bushes frozen. If it's named differently in your uMod or Carbon version, bushes may grow, wilt or drop berries.
- **`CanTakeCutting`, `OnRemoveDying` hooks:** these block cloning and removing the bud bush.
- **`CuiInputFieldComponent.ReadOnly`:** if it doesn't exist, delete `ReadOnly = true,`. Players can then type in the Discord box, but it won't do anything.

Send me the console error and I'll fix it.

## Kits for admins

Admins (the `cropcircles.admin` permission) have no kit cooldowns: every kit shows Ready and can be claimed again straight away. Players keep the normal timers.

## Commands

Player: `/info` (toggle panel), `/shop`, `/rules`, `/grow`, `/wipe`
Admin: `/cctest`, `/ccwhy` (look at a plant: shows what your crosshair hits, the item in your hand, and whether the plant label would show)
Data: plant strains are kept in `oxide/data/CropCircles.json`. Purchases are logged to `oxide/logs/CropCircles/`.

### Home Grown label

Ordinary hemp (wild seeds and plain clones, not bought from the shop) also gets the look-at label. It says
"Home Grown" with a plain green plant picture (`images/strain_home_grown.png`). Change the name or picture in
the config under "Name for ordinary hemp plants" / "Picture for ordinary hemp plants", or turn it off with
"Show a label on ordinary hemp plants too".

### Fast panel: preloading and tab switching

- **Preload on join:** a couple of seconds after a player joins, every panel picture is sent to them as an
  invisible 1-pixel image off the edge of the screen. Their game downloads and keeps them all, so the panel
  opens with every picture already there. Turn off with "Preload panel pictures when a player joins".
- **Shown only when built:** the panel (and the dealer laptop) is built off screen and moved into view 0.3 s
  later, so it appears all at once instead of piece by piece. Change the wait with "Menus: build off screen
  and show after this many seconds".
- **Tabs switch without redrawing:** opening the panel builds all six tabs at once; switching tab just moves
  pages in and out of view using Rust's in-place UI update (`"update": true`). Nothing is deleted or downloaded
  again. If a Rust or Oxide/Carbon version ever stops tabs from switching, set
  "Switch tabs by showing/hiding (no redraw)" to false to go back to redrawing each tab.

## Clone inventory icons

Rust lets a server put its own picture on any item (`item.itemImageId`, a PNG stored in the server's FileStorage).
When the plugin loads it downloads its icon PNGs (`images/icon_*.png`, 256×256) and puts them on every strain clone
pack it gives out. Plain clones cut from ordinary hemp get the Home Grown icon. Clones a player already holds get
their icon the next time they're moved into an inventory or box.

Each strain's icon is the config setting "Inventory icon file"; the Home Grown one is
"Inventory icon for ordinary hemp clones". Leave either blank to keep Rust's own clone icon. Admins can test with
`/ccicontest og`.

## Buds

Harvesting a hemp plant gives that strain's **Buds** (e.g. "OG Kush Buds"; plain hemp gives "Home Grown Buds"). **1 bud = 1 gram**, stacks of 28 (an ounce). Each strain gives a real-world indoor yield for a typical healthy plant, less if the plant is unhealthy:

| Strain | Grams per plant |
|---|---|
| OG Kush | 115 |
| Blue Dream | 150 |
| Purple Haze | 100 |
| Northern Lights | 100 |
| Sour Diesel | 145 |
| White Widow | 145 |
| Home Grown | 56 |

Buds carry the strain's name and the plugin's own icon (`images/buds_*.png`). The item they're made from decides what they look like dropped on the floor, and a plugin can't change that, so `Buds: item they are made from` is `auto`: the plugin picks an item that, like a clone, has no dropped model of its own and so drops as Rust's plain red bag (one that does nothing in a player's hands: not placed, held, worn, eaten or crafted; else another crop's clone, and then planting buds is blocked), and says which in the console. `cropcircles.bagitems` lists every such item. Buds made before (bleach) turn into the new item when a player logs in or they're moved. Different strains never stack together.

**Selling** (on Silk Road at a dealer PC) uses UK deals, so bigger deals pay less per gram (1 scrap = £1):

| Deal | Grams | Scrap |
|---|---|---|
| Bag | 1 | 10 |
| Oz | 28 | 200 |
| 9-bar | 252 | 1250 |
| Half a box | 504 | 2250 |
| Box | 1008 | 4000 |

Every strain sells at these prices; Home Grown buds sell for 40% less on oz and up (bags pay the same) (`Buds: Home Grown sell discount`). A single deal sells the strain you hold the most of.

Players can sell one deal at a time (BAG, OZ, 9-BAR, 1/2 BOX, BOX buttons) or **Sell all** (biggest deals first, each strain separately, then 25% off for selling everything at once). There's a 10-second wait between sales, so selling in bulk is quicker but pays less, and selling gram by gram pays more but takes longer. While the dealer's busy, the sell buttons change to the dark page-box style (`images/buy_off.png`) and count down the seconds left. Shop messages (bought, sold, not enough scrap, no room…) show in the menu for 4 seconds instead of chat. The shop lists strains most expensive first. Clone packs hold 100 clones. Blue Dream, the best yielder, costs 25 scrap a clone (`Clone price: scrap per clone for the highest-yielding strain`); the others cost less in line with their yield, rounded to whole scrap a clone: Sour Diesel and White Widow 24, OG Kush 19, Purple Haze and Northern Lights 17. So a pack is Blue Dream 2500, Sour Diesel 2400, White Widow 2400, OG Kush 1900, Purple Haze 1700, Northern Lights 1700.

## Dealer PC

Sitting at a **Twitch Rivals desk** (a Computer Station skin) turns your whole screen into the dealer PC: a monitor like Rust's own computer screen showing a working desktop: double-click an app's icon to open it. Selling happens on **Silk Road** (`silkroad.onion`), in **Toke Browser** (a Tor Browser parody: purple onion icon with a leaf). It opens on its home page (the logo, "Toke. Privately.", a DuckDuckDank search that finds both sites, and both in Favourites). Back, forward, reload and home work, and the address bar shows `about:toke`, the search, or the site. **Search works:** DuckDuckDank lists only the sites that match what you typed (best match first, or "Nothing on the Toke network matches that"), the results page has its own search box, and the address bar can be typed in (a site's address goes there, anything else is searched). DuckDuckDank's results page is laid out like DuckDuckGo's (logo, search box, All/Images/Videos/News/More tabs, results with round favicons), and the results scroll. The address bar and the results page's search box show their text until you click them; then they're empty with the cursor in, ready to type (Enter goes, clicking away puts the text back). **Seized sites:** 103 hidden services (long-gone darknet markets like AlphaBay, Hansa and Dream Market, plus made-up Rust-themed ones: raid crews, scrap launderers, seed banks, casinos, news sites…) turn up in searches with made-up onion addresses (the real v3 format, pointing nowhere; `gen/seized_sites.py`); opening one shows the FIB's "This hidden service has been seized" page, in the browser's theme. Search takes one letter too, and when nothing matches it suggests other sites. Every seized site has its own favicon (`images/seized_N.png`, from `gen/seized_icons.py`): a flat picture on a solid tile like the favourites (a leaf for weed shops, a pistol for gun shops, a coin for mixers…), in the site's own colours. Results are spaced out, and each has a line of sub-page links under it (Silk Road: All listings / Wanted / Clones; Armory: All / Wanted / gun types; seized sites: Login / Register / Vendors / Forum / Support). **Images** and **Videos** show made-up dark-web photos (screenshots of a homepage, vendor page, login or listing, from `gen/darkweb_pics.py`) and videos (GrowTube-style thumbnails) of the seized sites, with rounded corners, and **News** headlines from the network's news sites plus stories about the seized sites; they open the site's seizure page, and what shows is picked from the search words. The **⋮ menu** has **New identity** (back to a fresh home page, history cleared, like Tor's), **Home**, and a **Mark potential scams** switch (the results page then shows Safe search: on): while it's on, scam sites (Robbinhood) get a red outline on their favourite tile and search result, and the address bar turns red with "Potential scam" while you're on one. The switch is per player and resets when the plugin reloads. **Every Toke site only takes ScrapCoin:** prices are set in scrap (the config settings) and shown in SC at the coin's live price, so a listing keeps its worth as SC moves (fewer SC while it spikes); buying spends your SC, selling pays SC, and each site shows your SC balance. A sale worth under 1 SC isn't listed, so Silk Road has no Bag orders.

**Time To Kill** (`timetokill.onion`, the fourth favourite): pay SC to put a contract on a player who's online (pick them with the arrows, reward 10/100/1000/All, at least `HitmanMinReward`). Open contracts are listed one line per target with everything on them added up. Whoever kills the target collects every contract on them, paid in SC, except contracts they placed themselves and kills by the target's own teammates. A contract lasts `HitmanHours` (24); unclaimed, the SC goes back to whoever paid. The target gets a chat warning (turn off with `HitmanWarnTarget`). Contracts are kept with ScrapCoin, so a new wipe clears them. Settings start with `Time To Kill:`; turn the site off with its first one. Both sites are laid out like the real Silk Road (the real Armory was its sister site for guns): logo, name and tagline, your balance, a "Shop by category" box on the left and a scrolling grid of listing cards. Silk Road (camel logo) is where weed is bought and sold: **All** (the default) shows every listing; **Wanted** has a buyer for every strain at every deal size (Bag, Oz, 9-bar, Half a box, Box: what the old sell bar's buttons did, one listing each, at the same price), the strains you carry first, plus "everything you've got" (the old Sell all, 25% off). What you can do comes first, buying above selling: the clone packs you can afford (dearest first), then everything you've got and the orders you have enough buds for (biggest first, down to the smallest). At the bottom, greyed out, are the clones you can't afford and then the orders you can't fill yet. Every listing has its own timer: after you fill an order or buy a clone pack, that listing's SELL or BUY button is greyed and counts down (WAIT 9s…) for the sell wait (`SellCooldown`), while the other listings stay open. Your buds are listed under On you in the sidebar. SELL sells it (at the desk). **Clones for sale** lists the clone packs (each from its own vendor, same packs and prices as the old clone shop). The sidebar's **On you** lists each strain you carry. There's no sell bar: buds are sold by filling Wanted orders. What you just bought or sold shows as a notice at the bottom of the page. Armory works the same for guns (each listing's BUY button counts down for the sell wait after you buy it): **All** (the default) shows every listing sorted like Silk Road (what you can afford, then the orders you can fill, then everything else greyed out), the categories filter them, and **Wanted** holds buyers' orders for guns and ammo (they pay half the price by default; you hand it over from your inventory; `Armory: …` settings). **armory.onion** sells guns and ammo for ScrapCoin (laid out like Silk Road: your balance, a scrolling grid with BUY buttons, and a notice at the bottom when you buy or sell); what you buy goes straight to your inventory, or drops at your feet if it's full. What's for sale and the prices are `Armory: …` config settings (Rust item short names), and `Armory: the gun shop website is on` turns it off. **robbinhood.onion** (feather-in-a-mask logo) looks like a Robinhood-style converter offering 2x the real price for your ScrapCoin. It's a scam: Convert takes your SC and splits it among 1-3 random other players (online players first, then anyone holding SC; with nobody else it just vanishes), who get an anonymous "someone sent you SC" chat message. Then it thanks you and tells you which players your balance was sent to. Each scam is logged to the server console. `Robbinhood: …` config settings turn it off and set the advertised rate. Several apps can be open at once, each in its own window (they open centred); clicking a window behind brings it to the front. X closes a window, - minimises it, the taskbar shows every running app (click to bring it up, or to minimise the one in front), and getting up leaves the PC (the Crop Circles logo on the taskbar is just a logo). There's no full screen. Buds can only be sold here. Only desks placed by admins (or spawned by the server) count, unless `Dealer PC: any player's desk works` is on. The desk needs no power (`Dealer PC: the desk works without power`, on by default). Selling also checks you're still sat at the desk. Admins can open it anywhere with `/ccpc`.

The desktop also has four parody apps, laid out like the apps they mock but in the plugin's own dark purple and green theme (one app runs at a time; double-click to open; Dealer.net is at the bottom of the list):
- **ScrapCoin** (bitcoin-style wallet): a coin you buy and sell with scrap. Its price drifts up and down over the wipe (moves every 5 min around 100 scrap), and once a day, at a random time, it spikes for 1 hour (x1.8 to x3) before drifting back. Laid out like a crypto page (Robinhood): price and its change, a line chart with LIVE / 1D / 1W (green going up, red going down), a PUMPING badge during a spike, and a Buy / Sell card where you pick 10, 100, 1000 or Max and see the price, the total, what you own and your cash before you press Buy or Sell (2% fee each way). The app icon is a gold coin with scrap stamped on it (`images/app_wallet.png`, made by `gen/coin_icon.py`). Holdings and price history are saved in `data/CropCircles_ScrapCoin.json` and reset on a new wipe. All the numbers are `ScrapCoin: …` config settings.
- **GrowTube** (laid out like YouTube, and everything clicks): Home with topic chips and a scrolling grid of every video, Shorts (a tall player with like, dislike, share and up/down), You (your history and the Watch later and Liked videos playlists), Subscriptions, History, search, the bell (new uploads once you subscribe), Create and the mic. Twelve grow-tip videos, each with its own cover. Clicking one opens the watch page: the player always shows YouTube's "An error occurred" message, and the real tip is in the description. Likes, dislikes, subscribers, views, history and Watch later are real and saved to `data/CropCircles_GrowTube.json`. The videos live in `gen/tube_data.py` (one list for both the plugin and the canvas), covers come from `gen/thumbs.py` (`images/tube_1.png` to `tube_12.png`) and icons from `gen/tube_icons.py` (`images/tube_*.png`).
- **Desk name:** the Twitch Rivals desk item shows as **Dealers PC** in inventories, boxes and shops (config `Dealer PC: desk item name`; blank keeps Rust's name). The placed desk's look-at text comes from the game and can't be renamed.
- **High Stakes** (`highstakes.onion`, a favourite in Toke Browser; crash game): one shared round for everyone at a Dealers PC. Bet ScrapCoin during the countdown (`High Stakes: seconds to place bets`, default 5), then the multiplier climbs from 0.00x until it crashes (cashing out under 1.00x pays back less than the bet); cash out before the crash to win bet × multiplier, or set an auto cash out (1.5x, 2x, 5x) that pays at exactly that point. House edge (`High Stakes: house edge`, default 1%, like Stake's and Bustabit's crash): the chance of reaching m is (1 − edge)/m, so every way of playing pays back 99% on average, and 1 round in 100 crashes straight away at 0.00x. Set it to 0 for a fair game. Bets from `High Stakes: smallest bet` to `biggest bet` SC; a round that hits `highest multiplier` (100x) pays everyone still in. If the plugin unloads mid-round, bets still in are refunded. Art: `gen/stakes_art.py` (`hs_graph.png`, `hs_card.png`) and `gen/favicons.py` (`site_stakes.png`).
- **PC remembers where you left off:** getting up from the desk keeps your open and minimised windows (and which is in front), Toke Browser's page and history, the Pisscord channel and scam marking. It's saved in `data/CropCircles_PcState.json`, so it's still there after a restart.
- **Pisscord** (chat): laid out like Discord. Everyone is in one server, shown with our logo (`images/pc_server.png`, made by `gen/pisscord_server.py`). Channels: #welcome and #rules (read-only posts from The Plug; the welcome text is the config's `Pisscord: #welcome posts`, and the rules come from `Rules`) and #general (real chat: last 50 messages until restart, 90 characters max, one message every 2 s, no rich text). A member list on the right shows who's online. The server name is set by `Pisscord: server name`. It's drawn in the plugin's theme: four rounded cards (`gen/pisscord_cards.py`: `pis_rail.png`, `pis_side.png`, `pis_main.png`, `pis_members.png`, `pis_input.png`), the server name in the marker font, and green for what's selected and for The Plug.

Pictures: `images/app_wallet.png`, `app_tube.png`, `app_maps.png`, `app_chat.png`, `app_avatar.png` (made by `gen/app_icons.py`); `app_map.png`, `app_you.png` (made by `gen/app_art.py`). Pictures: `images/pc_screen.png`, `images/pc_window.png`, `images/win_max.png` and `images/win_buttons.png` (made by `gen/pc_screen.py`) and `images/stock_row.png` (made by `gen/stock_row.py`).

Harvesting a plant also gives cloth: half the grams of buds (a 150 g Blue Dream harvest gives 75 cloth), set by `Buds: cloth per gram of buds harvested`.

Config: `Buds: …` settings (on/off, base item, name, keep cloth, cloth per gram, scale by health, stack size, Home Grown icon and yield, sell prices, seconds between sales) and, per strain, `Buds inventory icon file` and `Buds yield per healthy plant (grams)`.

**Kits** (a tab on the info panel, also `/kits` or `/kit`): up to 4 kits from the config's `Kits` list, two by two. Each card shows the first item's icon, the name, how often it can be claimed, a description, every item with its amount, then Ready / Ready in 3h 12m / VIP only and a CLAIM button. The plugin gives the items itself (no kits plugin needed); anything that doesn't fit drops at your feet. A kit's `Permission` (blank = everyone, must start with `cropcircles.`) limits who can claim it: the default VIP kit needs `cropcircles.vip`. Claims are saved in `data/CropCircles_Kits.json`, and a new wipe makes every kit ready again. Default kits: Starter (1h), Grower, Daily and VIP (24h). Art: `gen/kits_art.py` (`icon_kits.png`, `kit_card.png`).

The strain label over plants hides while the info panel or the dealer PC is open. Every app on the PC shows the same SC balance (the ScrapCoin app's BALANCE box shows SC, with scrap under Cash), and when your SC changes every open window that shows it is redrawn.

## Tool cupboard: Auto Upgrade + Raid Protection

Opening a tool cupboard you're authorised on shows a panel over Rust's loot screen, framing the cupboard's own slots.

- **Auto Upgrade** (ported from AutoUpgrade 0.7.4): one card per grade (wood, stone, metal, HQM). UPGRADE upgrades every
  block below that grade, nearest the cupboard first, paid from the cupboard at Rust's own cost per block. STOP ends it
  early. Blocks hit in the last 30 seconds are skipped. Group discounts and speeds are set in the config
  (`Auto Upgrade: group discounts` / `group speeds`). Optional permission: `cropcircles.upgrade`.
- **Raid Protection**: bought with SC from the cupboard, by the day (1 to 7 at once, up to 14 days left).
  Price = foundations × `Raid Protection: SC per foundation per day` × days. While it's on, players do a fifth of the
  damage to everything in the base (`Raid Protection: damage players do`, 0.2 = raids cost 5x). Decay is unchanged.
  Raiders get a chat note. Saved in `data/CropCircles_RaidProtection.json`, cleared on wipe.

## Tool cupboard: Base skins (wallpaper)

The cupboard panel has a **BASE SKINS** button at the top right. It opens the base skins panel over the whole cupboard
panel, in the skin box's look. **BACK** closes it.

1. The panel lists the skins, 16 to a page (NONE first, to take wallpaper off).
2. Clicking one opens a smaller panel on top: pick **WHERE**, any mix of **INSIDE WALLS**, **OUTSIDE WALLS**,
   **FLOORS** (the top of floors and foundations) and **CEILINGS** (under floors and roofs).
3. **APPLY** (or **REMOVE** for NONE): every one of those surfaces in the base gets that skin. **CANCEL** or X closes it. Paid in cloth from the
   cupboard, `Wallpaper: cloth per surface` (5), less the group discount. Removing is free. Twig isn't papered.

A wall face counts as inside when part of the same building is above it (a floor or roof over it). If INSIDE WALLS papers
the outside, turn on `Wallpaper: swap a wall's inside and outside`. If floor paper ends up underneath, swap
`Wallpaper: floor side` and `ceiling side` (0 and 1). **Check both the first time in game.**

Rust takes wallpaper off faces that are outside. With `Wallpaper: keep wallpaper on outside walls` (on) the plugin
skips that check while it's loaded, by patching Rust's `BuildingBlock.CheckWallpaper` through Harmony (part of Oxide and
Carbon, no other plugin needed). If it can't, the console says so and outside wallpaper won't last.

The skins are in `Wallpaper: skins` (name, picture, Workshop IDs). The default is **PANDA FILM**: the glossy white side
of black-and-white grow poly, 2048x2048 (tick High Quality in the uploader), with silver duct tape round every edge (so the tape runs along each block joint), made by
`gen/wallpaper_art.py`. It's uploaded three times, once per wallpaper type: `images/wallpaper/pandafilm/` (Wall),
`pandafilm_floor/` (Floor) and `pandafilm_ceiling/` (Ceiling). Each folder has a file for each box in
Spray/Wallpaper Creator: `main.png` (Main Texture), `bump.png` (Bump Map) and `occlusion.png` (Occlusion Map). All three uploads use the same dark `_SpecGlossMap0.png` in the Gloss box (walls and floors: main texture plus gloss), so walls, floors and ceilings match (a white gloss map is what made the first upload look like chrome; with none, Rust uses its own, and on ceilings its tile grid shows through). `pandafilm_room.png` is a check render of a room papered with it (`gen/wallpaper_room.py`). Set **Item Type** to Wall, Floor or Ceiling, not Spray Can Decal. A floor tile holds a floor or a ceiling, not both (Rust's own rule): FLOORS papers foundations and floor tiles with more of the base above them, CEILINGS the underside of floor tiles with nothing above (the top of the base) and roofs. A skin has `Workshop ID` (the
wall one), `Floor Workshop ID` and `Ceiling Workshop ID` (0 = use the wall one); until it has one, its card says
COMING SOON. PANDA FILM's wall upload is 3863637930 and its floor upload 3863651517 and its ceiling upload 3863989224 (main, bump, occlusion and the dark gloss map `_SpecGlossMap0.png`). Add as many skins as you like: the list pages 16 at a time.

**Rust's Wallpaper Tool.** Rust's own skin menu (right click with the tool) only lists skins a player owns, so a plugin can't add to it. Instead, the same right click that opens Rust's skin menu also opens a Crop Circles one exactly over it and closes when Rust's does: ours takes no mouse cursor of its own, so when Rust's menu closes the view starts turning again (or the player walks), and the server sees that. X, or RUST'S OWN, closes ours alone and leaves Rust's. Each player's pick is saved in `oxide/data/CropCircles_WallpaperTool.json`, so it lasts through reloads. Admins: `/wtdebug` shows in chat (and the server console) what the tool does: RUST'S OWN, then every base skin. Once a player picks one, whatever their tool puts up becomes that skin (walls, floors, and ceilings when they paper a floor tile from below). It works by a Harmony prefix on `BuildingBlock.SetWallpaper`, so it needs Harmony (Oxide and Carbon both load it). Turn it off with "Wallpaper tool: right click ..." in the config.

## Redraws

UI is only sent when it changes. Every redraw is compared with what the player already has, and parts that look the
same aren't sent again:

- **Dealer PC:** opening, closing, minimising or focusing a window only draws that window (and the taskbar, if it
  changed). The other windows stay as they are. A window whose contents look the same isn't redrawn.
- **High Stakes:** the live layer is sent only on ticks where it changed. When someone bets or cashes out, other
  players only get the live layer, not the whole browser.
- **Silk Road / Armory:** the countdown only redraws buttons whose text changed.
- **Kits:** claiming one redraws only the Kits page.
- **Cupboard panel:** each card, the block count, upkeep, raid protection and the heading are separate parts, so an
  upgrade in progress only redraws its own card (and whatever else actually changed).

## Pictures

The server downloads every panel picture once (from `Image base URL`) and serves it to players itself, the way Rust
serves pictures. Players' games no longer fetch each picture from the web. A copy of each is kept in
`oxide/data/CropCircles_Images`, so after a restart they're ready straight away; the web copies are checked in the
background and changed ones are swapped in. When a player joins (and again once they've woken up), every picture is
drawn invisibly off-screen and left there until they leave, so their game keeps all of them loaded.

## Dealer PC start-up and log-in

Each time you sit at the desk the PC starts up (dark screen, logo, loading bar, about 2 seconds), then shows a log-in
screen on its wallpaper: the time and date, your name and LOG IN, centred. LOG IN shows "Hello, [name]" for a moment, then a fresh desktop: nothing
stays open once you get up (windows, Toke's page and history, GrowTube's page and Pisscord's channel all reset). Config: `Dealer PC: start-up and log-in screens each time you sit down`, `start-up seconds`, `start-up title`,
`log-in subtitle`.

## Instant craft

Crafting takes no time for everyone (config: `Instant craft for everyone`). Workbench levels and costs are Rust's own.
Each blueprint's real craft time is put back when the plugin unloads.

## Dealer PC search

Next to the logo on the taskbar there's a search bar, like Windows: click it, type, and press Enter. A small pop-up
straight above the logo and search bar (as wide as both together) shows the Results for what you typed and, under them,
Suggested apps; click one to open it. At the
bottom of the pop-up are your name and a power button (Shut down). The logo opens or closes the pop-up too.

The power button in the search pop-up shows a "Shutting down..." screen with the
bar emptying (`Dealer PC: shut-down seconds`, 1.5), then gets you up from the desk.

## Pisscord #general

#general keeps the whole wipe: Pisscord messages and players' in-game global chat (`Pisscord: copy in-game global chat
into #general`), newest at the bottom, scroll up for older ones (the last 100 are shown, up to 2000 are kept). It's
saved in `data/CropCircles_Pisscord.json` and emptied when the map wipes. Players show with their Steam profile
picture (fetched straight from Steam, no other plugin; `Steam profile pictures on Pisscord and GrowTube`).

## Shop layer

Opening a vending machine (customers; owners keep Rust's screen) or an Outpost / Bandit Camp shop opens Rust's own shop
screen, and the plugin's layer covers all of it, on the same background as the Auto Upgrade panel. The header
shows the logo, the shop's name and how many offers it has; each offer is a card with the item and how many you get, how
many are left, the currency and price, the mark-up, and our own - / amount / + / BUY where Rust's are. Buying is Rust's
own transaction. More than 7 offers scroll. Config: `Shops: the Crop Circles layer over the shop screen...`.

## Vending machine skin

`images/vending_skin.png` is the Workshop skin for the vending machine (Workshop item **3862543593**): Rust's own texture
with only its blue paint (now purple) and white paint (now neon green) recoloured, its graffiti saying Crop Circles, and
leaves on the paint (made by `gen/vending_skin.py` on `models/vending_machine.obj` + `models/vendingmachine_bc.png`, checked
with `gen/vending_view.py`). The plugin puts it on every vending machine by default, the monuments' (Outpost, Bandit Camp
...) and players', when it spawns and on the ones already out at load (`Vending machines: Workshop skin ...` in the
config; 0 = off). A player's machine that they gave their own skin keeps it. To change the skin, edit the PNG, publish it
as a new Workshop item and put its ID in the config.

## Large wood box skin

`images/box_skin.png` is the Workshop skin for the large wood box, made the same way as the vending machine's
(`gen/box_skin.py` on `models/box_wooden_large.obj` + `models/large_wood_storage_bc.png`, checked with `gen/skin_view.py`):
Rust's own texture with only the wood recoloured purple and the black iron bands neon green; the rust spots, rope and
nails stay Rust's, and the panels get weed leaves. It's published as Workshop item **3862548694**, and the plugin puts it on
every large wood box by default (`Large wood boxes: Workshop skin ...` in the config, 0 = off). A box a player gave their own skin keeps it.

## Wood storage box skin

`images/small_box_skin.png` is the Workshop skin for the small wood storage box, made the same way (`gen/small_box_skin.py`
on `models/box_wooden.obj` + `models/wooden_box_bc.png`): Rust's own texture with the wood recoloured purple; this box has
no iron, so the green goes on the planks' worn edges (found from Rust's normal map, `models/wooden_box_nrm.png`). Leaves on
the planks. It's published as Workshop item **3862561242**, and the plugin puts it on every small wood storage box by default (`Wood storage boxes: Workshop skin ...` in the config, 0 = off).

## Furnace skin

`images/furnace_skin.png` is the Workshop skin for the small furnace, made the same way (`gen/furnace_skin.py` on
`models/furnace.obj` + `models/furnace_v3_bc.png`): Rust's own texture with the orange clay recoloured purple and the pale
base stones neon green; the soot, the fire mouth and the mortar stay Rust's. Leaves on the clay. Publish it as a Furnace
item: it's Workshop item 3862566605, on every small furnace by default (`Small furnaces: Workshop skin ...`, 0 = off).

## Sleeping bag skin

`images/sleepingbag_skin.png` is the Workshop skin for the sleeping bag (`gen/sleepingbag_skin.py` on `models/sleepingbag.obj`
+ `models/sleepingbag_leather_bc.png`): Rust's own texture with the brown leather, patches and stitching recoloured purple
(the only green outside is the leaves) and the fur lining (the inside) neon green. Leaves on the leather. It's Workshop item 3862569070, on every
sleeping bag by default (`Sleeping bags: Workshop skin ...`, 0 = off).

## Armored door skin

`images/door_skin.png` is the Workshop skin for the armored door (`gen/door_skin.py` on `models/door_toptier.obj` +
`models/metal_door_tier2_bc.png`), made like the vending machine and the boxes: the riveted panels purple and the frame,
edges, slot surrounds, hinge and lock plates neon green, rust and rivets kept, leaves on the panels. It's Workshop item
3862602215, on every armored door by default (`Armored doors: Workshop skin ...`, 0 = off).

`images/door_double_skin.png` is the armored double door's (same script, `models/door_double_toptier.obj`): Rust's double
door texture is the single door's with its mirror beside it, so this is the single door skin and its mirror. It's
Workshop item 3862603478, on every armored double door by default (`Armored double doors: Workshop skin ...`, 0 = off).

## Outfit skins

One Crop Circles outfit, seven pieces, made by `gen/outfit_skins.py` from Rust's own textures in `models/` (the main colour
recoloured purple, the boot socks and soles and the gloves a darker purple, wear and shading kept, rust, laces, soles and buckles left as Rust's, the only green the weed leaves):
`images/outfit_hoodie_skin.png`, `outfit_pants_skin.png`, `outfit_facemask_skin.png` (metal facemask),
`outfit_chestplate_skin.png` (metal chest plate), `outfit_boots_skin.png`, `outfit_kilt_skin.png` (roadsign kilt) and
`outfit_gloves_skin.png` (roadsign gloves). Each has a check render beside Rust's original (`outfit_<piece>_compare.png`).
They're Workshop items 3862599031 (hoodie), 3862598134 (pants), 3862598650 (facemask), 3862599476 (chest plate),
3862595293 (boots), 3862597355 (kilt) and 3862597707 (gloves), on every one of those items by default (`Outfit: Workshop skin on
every ...`, 0 = off): when an item lands in any container, and on what players carry and wear when the plugin loads or they join.
An item a player gave their own skin keeps it.
`images/outfit_character.png` (`gen/outfit_view.py`, `--two` for the second outfit) shows both outfits on a player, front,
side, back and three-quarter: the Crop Circles outfit on top, and below it the roadsign outfit, the same with the coffee
can helmet and roadsign jacket in place of the metal facemask and chest plate.

The roadsign outfit's two new pieces come from `gen/outfit_skins.py` the same way: `images/outfit_jacket_skin.png`
(roadsign jacket: the sign plates purple, as bright as the kilt, the dark STOP red lifted to match, lettering showing through darker, rusty straps kept, leaves on the plates) and
`images/outfit_helmet_skin.png` (coffee can helmet: the red paint and white lettering purple, rust kept, leaves on the
can). They're Workshop items 3862618566 (roadsign jacket) and 3862617808 (coffee can helmet), and the plugin puts them
on every roadsign jacket and coffee can helmet by default, worn ones too (config keys `Outfit: Workshop skin on every
roadsign jacket` and `Outfit: Workshop skin on every coffee can helmet`, 0 = off).

### Garage door skin

`images/garagedoor_skin.png` (2048 × 2048, like Rust's) is made by `gen/garagedoor_skin.py` from Rust's own garage door
texture: the roller drum, its end caps, the brackets and the two riveted steel bands neon green; everything else (slats,
plank, rails, gaps, rope, hinges, graffiti) one flat purple, the double door's panel colour; rust kept; weed leaves on the
slats. Upload it in Rust's Workshop
editor. It's Workshop item 3862607270, and the plugin puts it on every garage door by default (config key `Garage doors: Workshop skin on every garage door`, 0 = off).

### Sheet metal door skin

`images/metal_door_skin.png` (512 × 1024, like Rust's) is made by `gen/metal_door_skin.py` from Rust's own sheet metal
door texture, laid out like the armored door: a thick neon green frame round the whole door, edges included; everything
else, the lock box too, one flat purple, the double door's panel colour; small rust spots kept; two small weed leaves in
the top corners, a medium one mid-door and a big one low down. It's Workshop item 3862609420, and the plugin puts it on every sheet metal door by default
(config key `Sheet metal doors: Workshop skin on every sheet metal door`, 0 = off).

### Sheet metal double door skin

`images/metal_door_double_skin.png` (1024 × 1024, like Rust's) is made by `gen/metal_door_double_skin.py`. Rust's sheet
metal double door texture is the single door's with its mirror image beside it, so this skin is the sheet metal door
skin and its mirror, and both doors match exactly, like the armored double door. It's Workshop item 3862610805, and the plugin puts it on every sheet
metal double door by default (config key `Sheet metal double doors: Workshop skin on every sheet metal double door`, 0 = off).

### Wooden door skins

`images/wood_door_skin.png` (2048 × 2048, like Rust's) is made by `gen/wood_door_skin.py`. Rust's wooden door uses a
shared sheet, so `gen/uv_bake.py` works out where each texel sits on the door, and the skin is laid out like the armored
door: a thick neon green frame round both faces, the edges, the back's cross braces and the handle neon green; every
other part of the door one flat purple, the double door's panel colour; the armored door's leaves on both faces.

`images/wood_door_double_skin.png` (2048 × 1024) is made by `gen/wood_door_double_skin.py`: Rust's wooden double door
texture is the single door's sheet at half width with its mirror beside it, so this is the wooden door skin the same
way, and both doors match. They're Workshop items 3862614705 (wooden door) and 3862614352 (wooden double
door), and the plugin puts them on every wooden door and wooden double door by default (config keys `Wooden doors: …`
and `Wooden double doors: …`, 0 = off).

## /remove (admins)

Admins (the `cropcircles.admin` permission, or server admins) type `/remove` to turn remove mode on: each hit with a hammer
removes what it hits (building blocks, doors, deployables, anything but players), with nothing refunded. `/remove` again
turns it off, and so do 60 seconds without a hit. Every removal is logged to the server console.

## Skin box: `/skin`

`/skin` opens a panel in the tool cupboard's style (the same frame, tiles and buttons), in the middle of the screen. The
top half shows what the player carries and wears that has more than one look (up to 24, starting on the item in hand);
the bottom half shows that item's looks, the current one framed green:

- **RUST**: no skin.
- **CROP CIRCLES**: the server's own skin for that item (the default skins above).
- **WORKSHOP**: extra Workshop IDs from `Skin Box: more Workshop skins` in the config, per item shortname, for example
  `"rifle.ak": [1234567890, 2345678901]`. Only Workshop items go here, never approved store skins.

A player who picks RUST on an item that has a Crop Circles skin keeps the plain look: the default skin isn't put back on
that item (kept in `oxide/data/CropCircles_SkinBox.json`, cleared each wipe). Config: `Skin Box: /skin opens it`, and
`Skin Box: need the cropcircles.skin permission` (off by default, so everyone can use it). Pictures: `sb_frame.png`,
`sb_tile.png`, `sb_tile_on.png` (made by `gen/cupboard_art.py`). Design canvas board: **SkinBox**.


## Pot grids

A large planter, once placed, is taken away and a 4 x 4 grid of single plant pots goes in the same square, turned the same
way: 16 plants where Rust's planter holds 9. A **small planter** becomes a row of 4 pots, and a **triangle planter** becomes rows of 3, 2 and 1 (6 pots), spaced to fit inside it and pointing the way it points; both work the same way and give their own planter back when picked up (config: `Pot grids: a placed small planter…` / `…triangle planter…`, plus a switch each to turn the rows if they come out the wrong way). Whatever angle a planter is put down at, its pots line up with the floor, foundation or roof under them (square planters in 90° steps, the triangle in 30° steps so an edge runs along a wall). Every large planter item shows the pot grid icon (`images/icon_potgrid.png`) in
inventories, boxes and loot; Rust's crafting menu draws its icons from the game's own files, so it keeps Rust's planter
picture. The grid works like one planter: plant a seed or clone in any pot and the other empty pots are planted too (with the same item from your inventory, until it runs out), and crop one ripe plant and every other ripe plant in the grid is cropped (buds and all). Take clones from one plant and clones are taken from every other plant in the grid that can be cloned. The pots are a set: picking up any one picks up the whole set and gives the large planter back (every pot must
be empty first), so a planter never turns into 16 loose pots. Sets are kept in `oxide/data/CropCircles_PotGrids.json`.
On a boat or train it stays a planter. Each pot can stand on or in a tray: any deployable set by its short name, sunk into the floor so only its top shows (how much shows, upside down or not, and whether the pots stand on it or inside it are settings). By default it's a second plant pot sunk into the floor so only its top 20 cm shows, with the pot set 18 cm down into it, looking like a terracotta saucer, attached to the pot standing in it: on its own, a sunk pot flickers, because the game hides an object whose base is under the floor. (The tuna can lamp stood on a post, and a ceiling light's shade swings on its cord.) The saucers belong to the set and go when it's picked up. Config: `Pot grids: ...` (grid size, 0 = off; the icon file; the tray item). Admins can tune it in game with `/potgrid`: grid size, fill (how much of the square the pots spread across), saucer height, pot height (above the saucers), on wallpaper (how much higher the whole grid sits on a floor, foundation or roof with wallpaper), saucers on/off, saved as you change them, and every change re-lays the grid you're looking at (if its pots are empty).



Saucers are off by default (config version 67 turns them off and re-lays every grid already out: saucers gone, each pot set down on the floor, plants kept). `/potgrid respawn` does the same again at any time.

## Admin: grow every plant

`/growall` sets every growing plant on the server to Ripe. `/growall mature` (or seedling, sapling, crossbreed, fruiting,
ripe, dying) picks the stage, and a number limits it to plants within that many metres of you: `/growall ripe 30`.
Bud bushes are left alone, and dying plants are only touched by `/growall dying`.

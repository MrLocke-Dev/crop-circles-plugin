using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Oxide.Core;
using Oxide.Core.Plugins;
using Oxide.Game.Rust.Cui;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("Crop Circles", "Crop Circles", "1.0.0")]
    [Description("Crop Circles welcome panel, clone shop, coloured strain buds and an admin test bench.")]
    public class CropCircles : RustPlugin
    {
        #region Fields

        [PluginReference] private Plugin ImageLibrary, Economics, ServerRewards;

        private const string PermAdmin = "cropcircles.admin";
        private const string RootUi = "CropCircles.Welcome";
        private const string FrameUi = "CropCircles.Welcome.Frame";
        private const string NavUi = "CropCircles.Welcome.Nav";
        private const string ContentUi = "CropCircles.Welcome.Content";
        private const string BalanceUi = "CropCircles.Welcome.Balance";
        private const string PreloadUi = "CropCircles.Preload";
        private const float HiddenShift = 20000f;   // hidden tab pages sit this far off to the side
        private const string TestUi = "CropCircles.Test";

        private const string FontBold = "robotocondensed-bold.ttf";
        private const string FontRegular = "robotocondensed-regular.ttf";
        private const string FontMono = "droidsansmono.ttf";
        private const string FontMarker = "robotocondensed-bold.ttf";   // titles: Rust no longer draws permanentmarker.ttf (they came out blank)

        private const string ColText = "0.95 0.94 0.98 1";
        private const string ColMuted = "0.66 0.62 0.72 1";
        private const string ColSoft = "0.85 0.81 0.92 1";
        private const string ColNeon = "0.61 0.89 0.23 1";
        private const string ColGold = "0.96 0.77 0.26 1";
        private const string ColBad = "1 0.54 0.54 1";
        private const string ColOnGreen = "0.07 0.13 0.04 1";

        private const float PanelW = 1040f, PanelH = 600f, ContentW = 784f, ContentH = 436f;

        // (no Shop tab: clones are bought, and buds sold, on Silk Road at a dealer PC)
        private static readonly string[] Tabs = { "home", "kits", "rules", "grow", "wipe", "cmds" };
        private static readonly string[] TabLabels = { "HOME", "KITS", "RULES", "GROW GUIDE", "WIPE INFO", "COMMANDS" };
        private static readonly PlantProperties.State[] TestStages =
        {
            PlantProperties.State.Seedling, PlantProperties.State.Sapling, PlantProperties.State.Mature,
            PlantProperties.State.Fruiting, PlantProperties.State.Ripe, PlantProperties.State.Dying
        };

        private Configuration config;
        private StoredData data;

        private string hempPrefab;
        private readonly Dictionary<string, string> berryPrefabs = new Dictionary<string, string>();
        private readonly Dictionary<string, int> encodedGenes = new Dictionary<string, int>();

        // plant net id -> bud bush, and the reverse set for fast hook checks
        private readonly Dictionary<ulong, GrowableEntity> buds = new Dictionary<ulong, GrowableEntity>();
        private readonly Dictionary<ulong, GrowableEntity> topBuds = new Dictionary<ulong, GrowableEntity>();
        private readonly Dictionary<ulong, GrowableEntity> dryOverlays = new Dictionary<ulong, GrowableEntity>();
        private readonly Dictionary<ulong, GrowableEntity> strainPlants = new Dictionary<ulong, GrowableEntity>();
        private Timer aimTimer;
        private const string AimUi = "CropCircles.Aim";
        private readonly Dictionary<ulong, ulong> aimShowing = new Dictionary<ulong, ulong>();
        private readonly Dictionary<ulong, int> aimMisses = new Dictionary<ulong, int>();
        private readonly HashSet<ulong> budIds = new HashSet<ulong>();
        private readonly HashSet<ulong> testPlants = new HashSet<ulong>();
        private readonly HashSet<ulong> shownThisSession = new HashSet<ulong>();
        private readonly Dictionary<ulong, string> openTab = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, float> buyCooldown = new Dictionary<ulong, float>();
        private readonly Dictionary<ulong, float> sellCooldown = new Dictionary<ulong, float>();
        private bool bypassStateHook;
        private readonly HashSet<ulong> openTest = new HashSet<ulong>();
        private readonly Dictionary<ulong, string> testPage = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, string> dryEditStage = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, string> topEditStage = new Dictionary<ulong, string>();
        private static readonly string[] DryStageNames = { "Seedling", "Sapling", "Mature", "Fruiting", "Ripe" };

        #endregion

        #region Configuration

        // A kit on the info panel's Kits page: the plugin gives the items itself (no kits plugin needed).
        private class KitItem { public string Item; public int Amount = 1; }
        private class KitDef
        {
            public string Key, Name, Description;
            [JsonProperty("Cooldown (hours)")] public float CooldownHours;
            [JsonProperty("Permission (blank = everyone; must start with cropcircles.)")] public string Permission = "";
            public List<KitItem> Items = new List<KitItem>();
        }

        private class Strain
        {
            public string Key;
            public string Name;
            public string Type;
            public string Genes;
            public string Description;
            public int Price;
            [JsonProperty("Bud colour (red, blue, green, yellow, white, black)")] public string BudColour;
            [JsonProperty("Clone image file")] public string Image;
            [JsonProperty("Inventory icon file (PNG in the image folder, blank = Rust's own)")] public string Icon;
            // Old configs had a Workshop skin id here; it's no longer used and is dropped on the next save.
            [JsonProperty("Clone item skin id (Workshop; 0 = none, then the inventory icon file is used)")] public ulong SkinId;
            public bool ShouldSerializeSkinId() => false;
            [JsonProperty("Dry-looking plant")] public bool DryPlant = false;
            [JsonProperty("Buds inventory icon file (PNG in the image folder)")] public string BudIcon;
            [JsonProperty("Buds yield per healthy plant (grams)")] public int BudYield = -1;
        }

        // Something for sale on Armory (Toke Browser): a Rust item by its short name, how many, and the price.
        private class GunOffer
        {
            [JsonProperty("Item short name")] public string Item;
            [JsonProperty("Name shown")] public string Name;
            [JsonProperty("Type (Pistol, Shotgun, SMG, Rifle, Ammo...)")] public string Kind;
            [JsonProperty("Amount")] public int Amount = 1;
            [JsonProperty("Price")] public int Price;
        }

        private class BudDeal
        {
            public string Name;
            public float Grams;
            public int Price;
            [JsonProperty("Button label (blank = no sell button for this deal)")] public string Button = "";
        }

        private class StageTop
        {
            public bool Show = true;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Offset (x, y, z)")] public float[] Offset = { 0.05f, 0.8f, -0.05f };
            [JsonProperty("Extra turn (degrees)")] public float Turn = 45f;
            [JsonProperty("Growth stage (size)")] public string Size = "Sapling";
            public bool Flip = true;
        }

        private class DryStage
        {
            public bool Show = true;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Offset (x, y, z)")] public float[] Offset = { 0f, 0f, 0f };
            public float Turn = 37f;
        }

        private class Configuration
        {
            [JsonProperty("Config version (do not edit)")] public int ConfigVersion = 0; // missing in old files -> 0, so upgrades run (current: 9)
            [JsonProperty("Image base URL (folder holding the PNGs, ending in /)")] public string ImageBaseUrl = "https://raw.githubusercontent.com/MrLocke-Dev/crop-circles-plugin/main/images/";
            [JsonProperty("Use ImageLibrary if installed (only for pictures this plugin couldn't download itself)")] public bool UseImageLibrary = true;
            [JsonProperty("Open welcome panel on every connect")] public bool OpenOnConnect = true;
            [JsonProperty("Preload panel pictures when a player joins")] public bool PreloadImages = true;
            [JsonProperty("Switch tabs by showing/hiding (no redraw)")] public bool SwitchTabsInPlace = true;

            [JsonProperty("Gather rate label")] public string GatherRate = "5x";
            [JsonProperty("Crop yield label")] public string CropYield = "[X]x";
            [JsonProperty("Team limit label")] public string TeamLimit = "5";
            [JsonProperty("Next wipe (UTC, ISO 8601)")] public string NextWipeUtc = "2027-01-07T19:00:00Z";
            [JsonProperty("Map label")] public string MapLabel = "[MAP SIZE] · [SEED]";
            [JsonProperty("Menus: build off screen and show after this many seconds, so they appear fully loaded")] public float RevealDelay = 0.3f;
            [JsonProperty("Website (shown in the footer)")] public string Website = "www.cropcirclesrust.co.uk";
            [JsonProperty("Discord invite")] public string Discord = "discord.gg/[YOUR-INVITE]";
            [JsonProperty("Store URL")] public string Store = "[YOUR-STORE-URL]";

            [JsonProperty("Pisscord: server name")] public string PisscordName = "Crop Circles";
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Pisscord: #welcome posts")] public List<string> PisscordWelcome = new List<string>
            {
                "Welcome to Crop Circles! This is Pisscord, where everyone at a Dealer PC hangs out.",
                "Read #rules first, then come and say hi in #general.",
                "Sell your buds on silkroad.onion and buy guns on armory.onion in Toke Browser.",
                "Keep your grow locked down. Raiding grows is fair game."
            };

            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Rules (title|description)")] public List<string> Rules = new List<string>
            {
                "No cheats, scripts or macros|Instant permanent ban — ESP, recoil scripts, exploit tools.",
                "Team limit: 5|No alliances or swapping members to dodge the limit.",
                "No hate speech or harassment|Banter is fine. Slurs and targeting players are not.",
                "No bug exploiting|Found a way under the map? Report it on Discord for a reward.",
                "Raiding grows is fair game|Crops, clones and planters can be stolen. Lock it down.",
                "Admin decisions are final|Appeals go through Discord tickets, not global chat."
            };

            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Kits (claimed on the info panel's Kits page; up to 4 are shown)")] public List<KitDef> Kits = new List<KitDef>
            {
                new KitDef { Key = "starter", Name = "Starter", Description = "Basic tools and food to get you going.", CooldownHours = 1, Items = new List<KitItem> {
                    new KitItem { Item = "stonehatchet" }, new KitItem { Item = "stone.pickaxe" }, new KitItem { Item = "torch" }, new KitItem { Item = "bandage", Amount = 5 }, new KitItem { Item = "can.beans", Amount = 2 } } },
                new KitDef { Key = "grower", Name = "Grower", Description = "Everything for your first grow.", CooldownHours = 24, Items = new List<KitItem> {
                    new KitItem { Item = "planter.large" }, new KitItem { Item = "planter.small", Amount = 2 }, new KitItem { Item = "waterjug" }, new KitItem { Item = "seed.hemp", Amount = 5 } } },
                new KitDef { Key = "daily", Name = "Daily", Description = "Free resources once a day.", CooldownHours = 24, Items = new List<KitItem> {
                    new KitItem { Item = "scrap", Amount = 50 }, new KitItem { Item = "wood", Amount = 1000 }, new KitItem { Item = "stones", Amount = 1000 }, new KitItem { Item = "metal.fragments", Amount = 250 } } },
                new KitDef { Key = "vip", Name = "VIP", Description = "For supporters. Thanks for keeping the server running.", CooldownHours = 24, Permission = "cropcircles.vip", Items = new List<KitItem> {
                    new KitItem { Item = "pistol.semiauto" }, new KitItem { Item = "ammo.pistol", Amount = 64 }, new KitItem { Item = "coffeecan.helmet" }, new KitItem { Item = "roadsign.jacket" }, new KitItem { Item = "largemedkit", Amount = 2 } } },
            };
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Commands (command|description)")] public List<string> Commands = new List<string>
            {
                "/info|Reopen this panel", "/rules|Jump to the rules",
                "/grow|Jump to the grow guide", "/wipe|Next wipe time in chat", "/kits|Claim your kits", "/skin|Change your items' skins",
                "[/tpr]|[Your teleport plugin]", "[/home]|[Your homes plugin]"
            };


            [JsonProperty("Shop currency (Scrap, Economics, ServerRewards)")] public string Currency = "Scrap";
            [JsonProperty("Scrap item shortname")] public string ScrapItem = "scrap";
            [JsonProperty("Clones per purchase")] public int PackSize = 100;
            [JsonProperty("Clone price: scrap per clone for the highest-yielding strain; others cost less by yield (0 = use each strain's Price)")] public float ClonePriceTop = 25f;
            [JsonProperty("Purchase cooldown (seconds)")] public float BuyCooldown = 1f;

            [JsonProperty("Coloured buds enabled")] public bool BudsEnabled = true;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Show buds at these stages")] public List<string> BudStages = new List<string> { "Fruiting", "Ripe" };
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Bud offset from plant base (x, y, z)")] public float[] BudOffset = { 0.05f, 0.85f, 0f };
            [JsonProperty("Flip buds upside down")] public bool BudFlip = true;
            [JsonProperty("Bud rotation (degrees, relative to the plant)")] public float BudYaw = 90f;
            [JsonProperty("Top bud enabled")] public bool TopBudEnabled = true;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Stages that show only the top bud")] public List<string> TopOnlyStages = new List<string> { "Mature" };
            [JsonProperty("Top bud at Mature")] public StageTop MatureTop = new StageTop { Offset = new[] { 0.05f, 0.8f, -0.05f } };
            [JsonProperty("Top bud at Fruiting")] public StageTop FruitingTop = new StageTop { Offset = new[] { 0.05f, 1.1f, -0.05f } };
            // legacy keys from older configs: read once, then dropped from the file
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Mature top bud offset (x, y, z)")] public float[] LegacyMatureOffset;
            [JsonProperty("Mature top bud extra turn (degrees)")] public float? LegacyMatureYaw;
            [JsonProperty("Mature top bud growth stage")] public string LegacyMatureStage;
            [JsonProperty("Mature top bud flip upside down")] public bool? LegacyMatureFlip;
            public bool ShouldSerializeLegacyMatureOffset() => false;
            public bool ShouldSerializeLegacyMatureYaw() => false;
            public bool ShouldSerializeLegacyMatureStage() => false;
            public bool ShouldSerializeLegacyMatureFlip() => false;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Dry plant per stage (full dry plant sunk to match the real plant's size)")]
            public Dictionary<string, DryStage> DryStages = new Dictionary<string, DryStage>
            {
                { "Seedling", new DryStage { Offset = new[] { 0f, -0.9f, 0f } } },
                { "Sapling", new DryStage { Offset = new[] { 0f, -0.7f, 0f } } },
                { "Mature", new DryStage { Offset = new[] { 0f, -0.4f, 0f } } },
                { "Fruiting", new DryStage { Offset = new[] { 0f, -0.15f, 0f } } },
                { "Ripe", new DryStage { Offset = new[] { 0f, 0f, 0f } } }
            };
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Top bud offset from plant base (x, y, z)")] public float[] TopBudOffset = { 0.05f, 1.1f, -0.05f };
            [JsonProperty("Top bud growth stage (younger = smaller: Sapling, Mature, Fruiting, Ripe)")] public string TopBudStage = "Sapling";
            [JsonProperty("Top bud flip upside down")] public bool TopBudFlip = true;
            [JsonProperty("Top bud extra turn (degrees, added to the main bud turn)")] public float TopBudYaw = 45f;
            [JsonProperty("Top bud follows the main bud sideways position")] public bool TopFollowsMain = true;
            [JsonProperty("Show strain name in the UI when looking at a strain plant")] public bool AimLabel = true;
            [JsonProperty("Strain name label's UI layer (Hud is the lowest, under Rust's menus and hold-E wheel; then Hud.Menu, Overlay, Overall on top of everything)")] public string AimLayer = "Hud";
            [JsonProperty("Look-at label range (metres)")] public float AimRange = 3f;
            [JsonProperty("Show a label on ordinary hemp plants too")] public bool HomeGrownLabel = true;
            // Rust keeps its own plant panel shut while you hold a weapon or tool, so the label does too.
            [JsonProperty("Plant label: hide while holding melee tools/weapons (axes, picks, swords, hammers...)")] public bool AimHideMelee = true;
            [JsonProperty("Plant label: hide while holding guns and bows")] public bool AimHideGuns = true;
            [JsonProperty("Plant label: hide while holding throwables (grenades, spears thrown...)")] public bool AimHideThrown = true;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Plant label: also hide while holding these items (shortnames)")] public List<string> AimHideItems = new List<string>();
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Plant label: always show while holding these items (shortnames)")] public List<string> AimShowItems = new List<string>();
            [JsonProperty("Name for ordinary hemp plants")] public string HomeGrownName = "Home Grown";
            [JsonProperty("Picture for ordinary hemp plants")] public string HomeGrownImage = "strain_home_grown.png";
            [JsonProperty("Inventory icon for ordinary hemp clones (blank = Rust's own)")] public string HomeGrownIcon = "icon_home_grown.png";
            [JsonProperty("Buds: give buds when a hemp plant is harvested")] public bool HarvestBuds = true;
            [JsonProperty("Buds: item they are made from (auto = one that drops as the clone's red bag; or an item short name)")] public string BudItem = "auto";
            [JsonProperty("Buds: name ({name} = strain name)")] public string BudsNameFormat = "{name} Buds";
            [JsonProperty("Buds: keep the cloth a harvest normally gives")] public bool BudsKeepCloth = true;
            [JsonProperty("ScrapCoin: starting / average price in scrap")] public float CoinBasePrice = 100f;
            [JsonProperty("ScrapCoin: price moves every this many minutes")] public float CoinTickMinutes = 5f;
            [JsonProperty("ScrapCoin: how wild each move is (0.03 = about 3%)")] public float CoinVolatility = 0.03f;
            [JsonProperty("ScrapCoin: daily 1 hour spike, lowest multiplier")] public float CoinSpikeMin = 1.8f;
            [JsonProperty("ScrapCoin: daily 1 hour spike, highest multiplier")] public float CoinSpikeMax = 3f;
            [JsonProperty("ScrapCoin: fee on every buy and sell (0.02 = 2%)")] public float CoinFee = 0.02f;
            [JsonProperty("Dealer PC: Twitch Rivals desks open the dealer PC")] public bool LaptopEnabled = true;
            [JsonProperty("Dealer PC: desk item name (blank keeps Rust's name)")] public string DeskItemName = "Dealers PC";
            [JsonProperty("Instant craft for everyone (crafting takes no time; workbenches and costs stay the same)")] public bool InstantCraft = true;
            [JsonProperty("Shops: the Crop Circles layer over the shop screen of vending machines and the Outpost / Bandit Camp shops")] public bool ShopsEnabled = true;
            [JsonProperty("Vending machines: Workshop skin on every vending machine, players' and the monuments' (Outpost, Bandit Camp...) (0 = off)")] public ulong VendingSkin = 3862543593;
            [JsonProperty("Large wood boxes: Workshop skin on every large wood box (0 = off)")] public ulong BoxSkin = 3862548694;
            [JsonProperty("Pot grids: a placed large planter becomes this many by this many single plant pots in the same square (0 = off; Rust's planter holds 9 plants, 4 gives 16)")] public int PotGrid = 4;
            [JsonProperty("Pot grids: how much of the planter's square the pots spread across (metres; the planter is 2.7)")] public float PotGridSpan = 2.7f;
            [JsonProperty("Pot grids: a placed small planter becomes a row of 4 single plant pots")] public bool PotGridSmall = true;
            [JsonProperty("Pot grids: small planter row turned 90 degrees (if it comes out across it)")] public bool PotGridSmallTurn = false;
            [JsonProperty("Pot grids: a placed triangle planter becomes rows of 3, 2 and 1 single plant pots")] public bool PotGridTriangle = true;
            [JsonProperty("Pot grids: triangle point the other way (if the rows come out backwards)")] public bool PotGridTriangleFlip = false;
            [JsonProperty("Pot grids: inventory icon on every large planter (Rust's crafting menu keeps its own; blank = Rust's)")] public string PotGridIcon = "icon_potgrid.png";
            [JsonProperty("Pot grids: tray under each pot (a deployable's short name, sunk into the floor so only its top shows; blank = no trays)")] public string PotGridTray = "";
            [JsonProperty("Pot grids: how much of the tray shows above the floor (metres)")] public float PotGridTrayHeight = .2f;
            [JsonProperty("Pot grids: turn the tray upside down")] public bool PotGridTrayUpsideDown = false;
            [JsonProperty("Pot grids: pots stand on top of the tray (false = on the floor, inside it)")] public bool PotGridPotsOnTray = true;
            [JsonProperty("Pot grids: raise the whole grid by this much on a floor, foundation or roof with wallpaper on top (metres)")] public float PotGridWallpaperLift = .02f;
            [JsonProperty("Pot grids: attach each tray to the pot on it (the game then shows or hides them together, instead of the sunk tray flickering)")] public bool PotGridTrayAttach = true;
            [JsonProperty("Pot grids: pot height above the top of the tray (metres; below 0 the pot sits down inside it)")] public float PotGridPotGap = -.18f;
            [JsonProperty("Pot grids: lay the tray flat (true for something that normally stands up, like a sign or target)")] public bool PotGridTrayFlat = false;
            [JsonProperty("Wood storage boxes: Workshop skin on every small wood storage box (0 = off)")] public ulong SmallBoxSkin = 3862561242;
            [JsonProperty("Small furnaces: Workshop skin on every small furnace (0 = off)")] public ulong FurnaceSkin = 3862566605;
            [JsonProperty("Sleeping bags: Workshop skin on every sleeping bag (beach towels and beds left alone) (0 = off)")] public ulong SleepingBagSkin = 3862569070;
            [JsonProperty("Armored doors: Workshop skin on every armored door (0 = off)")] public ulong DoorSkin = 3862602215;
            [JsonProperty("Armored double doors: Workshop skin on every armored double door (0 = off)")] public ulong DoubleDoorSkin = 3862603478;
            [JsonProperty("Garage doors: Workshop skin on every garage door (0 = off)")] public ulong GarageDoorSkin = 3862607270;
            [JsonProperty("Sheet metal doors: Workshop skin on every sheet metal door (0 = off)")] public ulong MetalDoorSkin = 3862609420;
            [JsonProperty("Sheet metal double doors: Workshop skin on every sheet metal double door (0 = off)")] public ulong MetalDoubleDoorSkin = 3862610805;
            [JsonProperty("Wooden doors: Workshop skin on every wooden door (0 = off)")] public ulong WoodDoorSkin = 3862614705;
            [JsonProperty("Wooden double doors: Workshop skin on every wooden double door (0 = off)")] public ulong WoodDoubleDoorSkin = 3862614352;
            [JsonProperty("Outfit: Workshop skin on every hoodie (0 = off)")] public ulong OutfitHoodieSkin = 3862599031;
            [JsonProperty("Outfit: Workshop skin on every pair of pants (0 = off)")] public ulong OutfitPantsSkin = 3862598134;
            [JsonProperty("Outfit: Workshop skin on every metal facemask (0 = off)")] public ulong OutfitFacemaskSkin = 3862598650;
            [JsonProperty("Outfit: Workshop skin on every metal chest plate (0 = off)")] public ulong OutfitChestplateSkin = 3862599476;
            [JsonProperty("Outfit: Workshop skin on every pair of boots (0 = off)")] public ulong OutfitBootsSkin = 3862595293;
            [JsonProperty("Outfit: Workshop skin on every roadsign kilt (0 = off)")] public ulong OutfitKiltSkin = 3862597355;
            [JsonProperty("Outfit: Workshop skin on every pair of roadsign gloves (0 = off)")] public ulong OutfitGlovesSkin = 3862597707;
            [JsonProperty("Outfit: Workshop skin on every roadsign jacket (0 = off)")] public ulong OutfitJacketSkin = 3862618566;
            [JsonProperty("Outfit: Workshop skin on every coffee can helmet (0 = off)")] public ulong OutfitHelmetSkin = 3862617808;
            [JsonProperty("Dealer PC: start-up and log-in screens each time you sit down")] public bool PcLogin = true;
            [JsonProperty("Pisscord: copy in-game global chat into #general")] public bool PisscordGameChat = true;
            [JsonProperty("Pisscord: #general messages kept (the whole wipe, up to this many)")] public int PisscordKept = 2000;
            [JsonProperty("Pisscord: #general messages shown (scroll up through them)")] public int PisscordShown = 100;
            [JsonProperty("Steam profile pictures on Pisscord and GrowTube (fetched from Steam)")] public bool SteamPictures = true;
            [JsonProperty("Dealer PC: start-up seconds")] public float PcBootSeconds = 2f;
            [JsonProperty("Dealer PC: shut-down seconds")] public float PcShutSeconds = 1.5f;
            [JsonProperty("Dealer PC: start-up title")] public string PcBootTitle = "Crop Circles OS";
            [JsonProperty("Dealer PC: log-in subtitle")] public string PcLoginSubtitle = "Dealer PC";
            [JsonProperty("Dealer PC: greeting after LOG IN (followed by the player's name)")] public string PcHello = "Hello";
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Dealer PC: desk prefab names containing any of these")] public List<string> LaptopPrefabs = new List<string> { "twitchrivals" };
            [JsonProperty("Dealer PC: any player's desk works (false = only desks placed by admins)")] public bool LaptopAnyDesk = false;
            [JsonProperty("Dealer PC: buds can only be sold at a dealer PC")] public bool SellOnlyAtLaptop = true;
            [JsonProperty("Dealer PC: how far from the desk you can be while selling (metres)")] public float LaptopRange = 4f;
            [JsonProperty("Dealer PC: the desk works without power")] public bool LaptopNoPower = true;
            [JsonProperty("Armory: the gun shop website is on")] public bool GunsEnabled = true;
            [JsonProperty("Armory: how many buy orders are open at once")] public int ArOrders = 6;
            [JsonProperty("Armory: buy orders pay this much of the item's price (0.5 = half)")] public float ArPay = 0.5f;
            [JsonProperty("Robbinhood: the scam converter website is on (it gives your SC to random players)")] public bool RobbinEnabled = true;
            [JsonProperty("Robbinhood: advertised rate (x the real ScrapCoin sell price)")] public float RobbinRate = 2f;
            [JsonProperty("High Stakes: the crash game app is on (bets in SC)")] public bool HsEnabled = true;
            [JsonProperty("High Stakes: house edge (%): the share of every bet the house keeps on average (0 = fair)")] public float HsHouseEdge = 1f;
            [JsonProperty("High Stakes: smallest bet (SC)")] public long HsMinBet = 1;
            [JsonProperty("High Stakes: biggest bet (SC)")] public long HsMaxBet = 1000;
            [JsonProperty("High Stakes: seconds to place bets before each round")] public float HsBetSeconds = 5f;
            [JsonProperty("High Stakes: highest multiplier (a round that gets there pays everyone still in)")] public double HsMaxMultiplier = 100;
            [JsonProperty("Auto Upgrade: the upgrade panel shows when you open a tool cupboard")] public bool AuEnabled = true;
            [JsonProperty("Auto Upgrade: need the cropcircles.upgrade permission (false = anyone authorised on the cupboard)")] public bool AuNeedPermission = false;
            [JsonProperty("Auto Upgrade: keep the cupboard's toolbox row empty (it's under the panel, so things put there couldn't be taken out)")] public bool AuNoTools = true;
            [JsonProperty("Auto Upgrade: blocks upgraded per second")] public int AuSpeed = 10;
            [JsonProperty("Auto Upgrade: group speeds (permission group: blocks per second, 1 to 100)")] public Dictionary<string, int> AuSpeeds = new Dictionary<string, int>();
            [JsonProperty("Auto Upgrade: group discounts (permission group: percent off, 100 = free)")] public Dictionary<string, int> AuDiscounts = new Dictionary<string, int>();
            [JsonProperty("Auto Upgrade: skip blocks damaged in the last seconds (Rust's own rule is 30)")] public float AuAttackedSeconds = 30f;
            [JsonProperty("Auto Upgrade: title")] public string AuTitle = "Auto Upgrade";
            [JsonProperty("Auto Upgrade: subtitle")] public string AuSubtitle = "Upgrade the whole base, paid from this cupboard";
            [JsonProperty("Skin Box: /skin opens it")] public bool SbEnabled = true;
            [JsonProperty("Skin Box: need the cropcircles.skin permission (false = everyone)")] public bool SbNeedPermission = false;
            [JsonProperty("Skin Box: title")] public string SbTitle = "Skin Box";
            [JsonProperty("Skin Box: subtitle")] public string SbSubtitle = "Pick an item, then pick its skin";
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Skin Box: more Workshop skins (item shortname: Workshop IDs; only Workshop items, never approved store skins)")]
            public Dictionary<string, List<ulong>> SbSkins = new Dictionary<string, List<ulong>>();
            [JsonProperty("Wallpaper: the cupboard has a WALLPAPER tab")] public bool WpEnabled = true;
            [JsonProperty("Wallpaper: cloth per surface (paid from the cupboard; group discounts apply)")] public int WpCloth = 5;
            [JsonProperty("Wallpaper: title")] public string WpTitle = "Base Skins";
            [JsonProperty("Wallpaper: subtitle")] public string WpSubtitle = "Wallpaper the whole base, paid from this cupboard";
            [JsonProperty("Wallpaper tool: right click with Rust's Wallpaper Tool also shows the base skins, over Rust's own skin menu")] public bool WtEnabled = true;
            [JsonProperty("Wallpaper tool: title")] public string WtTitle = "Wallpaper Tool";
            [JsonProperty("Wallpaper tool: subtitle")] public string WtSubtitle = "Pick what your wallpaper tool puts up";
                        [JsonProperty("Wallpaper: keep wallpaper on outside walls (stops Rust taking it off faces that are outside)")] public bool WpKeepOutside = true;
            [JsonProperty("Wallpaper: swap a wall's inside and outside (if INSIDE WALLS papers the outside)")] public bool WpSwapSides = false;
            [JsonProperty("Wallpaper: floor side (the top of floors and foundations: 0 or 1)")] public int WpFloorSide = 0;
            [JsonProperty("Wallpaper: ceiling side (the underside of floors: 0 or 1)")] public int WpCeilingSide = 0;   // Rust's own tool uses the floor's one slot: a ceiling skin shows underneath
            [JsonProperty("Wallpaper: foundation side (the top of foundations: 0 or 1)")] public int WpFoundationSide = 0;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Wallpaper: skins (Workshop ID 0 = not uploaded yet; picture: images/wp_<picture>.png)")]
            public List<WpSkin> WpSkins = new List<WpSkin>
            {
                new WpSkin { Name = "PANDA FILM", Picture = "pandafilm", Id = 3863637930, FloorId = 3863651517, CeilingId = 3863989224 }   // wall, floor and ceiling uploads (the ceiling with blank detail maps), main texture only
            };
            [JsonProperty("Raid Protection: can be bought at the tool cupboard (paid in SC)")] public bool RpEnabled = true;
            [JsonProperty("Raid Protection: SC per foundation per day")] public float RpPerFoundation = 1f;
            [JsonProperty("Raid Protection: damage players do to a protected base (0.2 = a fifth, so raiding costs 5x)")] public float RpDamage = 0.2f;
            [JsonProperty("Raid Protection: most days bought at once")] public int RpMaxDays = 7;
            [JsonProperty("Raid Protection: most days a base can have left")] public int RpMaxBanked = 14;
            [JsonProperty("Raid Protection: description")] public string RpText = "Raiding this base costs 5x more while it's on";
            [JsonProperty("Raid Protection: tell raiders the base is protected (once every 30 seconds)")] public bool RpWarnRaiders = true;
            [JsonProperty("Time To Kill: the contracts website is on (pay SC to put a bounty on a player)")] public bool HitmanEnabled = true;
            [JsonProperty("Time To Kill: smallest reward (SC)")] public int HitmanMinReward = 10;
            [JsonProperty("Time To Kill: hours a contract lasts (then the SC goes back)")] public float HitmanHours = 24f;
            [JsonProperty("Time To Kill: tell the target someone took a contract out on them")] public bool HitmanWarnTarget = true;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Armory: what's for sale (paid in the shop's currency)")]
            public List<GunOffer> GunOffers = new List<GunOffer>
            {
                new GunOffer { Item = "pistol.revolver", Name = "Revolver", Kind = "Pistol", Price = 75 },
                new GunOffer { Item = "pistol.semiauto", Name = "Semi-Automatic Pistol", Kind = "Pistol", Price = 150 },
                new GunOffer { Item = "pistol.python", Name = "Python Revolver", Kind = "Pistol", Price = 300 },
                new GunOffer { Item = "shotgun.double", Name = "Double Barrel Shotgun", Kind = "Shotgun", Price = 120 },
                new GunOffer { Item = "shotgun.pump", Name = "Pump Shotgun", Kind = "Shotgun", Price = 350 },
                new GunOffer { Item = "smg.2", Name = "Custom SMG", Kind = "SMG", Price = 300 },
                new GunOffer { Item = "smg.thompson", Name = "Thompson", Kind = "SMG", Price = 350 },
                new GunOffer { Item = "smg.mp5", Name = "MP5A4", Kind = "SMG", Price = 500 },
                new GunOffer { Item = "rifle.semiauto", Name = "Semi-Automatic Rifle", Kind = "Rifle", Price = 400 },
                new GunOffer { Item = "rifle.bolt", Name = "Bolt Action Rifle", Kind = "Rifle", Price = 750 },
                new GunOffer { Item = "rifle.lr300", Name = "LR-300 Assault Rifle", Kind = "Rifle", Price = 1000 },
                new GunOffer { Item = "rifle.ak", Name = "Assault Rifle", Kind = "Rifle", Price = 1200 },
                new GunOffer { Item = "ammo.pistol", Name = "Pistol Bullet x100", Kind = "Ammo", Amount = 100, Price = 60 },
                new GunOffer { Item = "ammo.shotgun", Name = "12 Gauge Buckshot x32", Kind = "Ammo", Amount = 32, Price = 50 },
                new GunOffer { Item = "ammo.rifle", Name = "5.56 Rifle Ammo x100", Kind = "Ammo", Amount = 100, Price = 100 },
            };
            [JsonProperty("Buds: cloth per gram of buds harvested (0.5 = half the buds; 0 = Rust's normal cloth)")] public float ClothPerBudGram = 0.5f;
            [JsonProperty("Buds: fewer grams from an unhealthy plant")] public bool BudsScaleByHealth = true;
            [JsonProperty("Buds: stack size (1 bud = 1 g; 28 = an ounce)")] public int BudStackSize = 28;
            [JsonProperty("Buds: inventory icon for Home Grown buds")] public string HomeGrownBudIcon = "buds_home_grown.png";
            [JsonProperty("Buds: Home Grown yield per healthy plant (grams)")] public int HomeGrownBudYield = 56;
            [JsonProperty("Buds: Home Grown sell discount on oz and up (0.4 = 40% less; bags pay the same)")] public float HomeGrownSellDiscount = 0.4f;
            [JsonProperty("Buds: seconds between sales (big deals are quicker, small deals pay more)")] public float SellCooldown = 10f;
            [JsonProperty("Buds: Sell all discount (0.25 = pays 25% less than selling the deals one by one)")] public float SellAllDiscount = 0.25f;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Buds: sell prices (UK deals; bigger deals pay less per gram)")]
            public List<BudDeal> BudDeals = new List<BudDeal>
            {
                // UK weights and names (scrap = £)
                new BudDeal { Name = "Box", Grams = 1008f, Price = 4000, Button = "BOX" },
                new BudDeal { Name = "Half a box", Grams = 504f, Price = 2250, Button = "1/2 BOX" },
                new BudDeal { Name = "9-bar", Grams = 252f, Price = 1250, Button = "9-BAR" },
                new BudDeal { Name = "Oz", Grams = 28f, Price = 200, Button = "OZ" },
                new BudDeal { Name = "Bag", Grams = 1f, Price = 10, Button = "BAG" }
            };
            [JsonProperty("Look-at label text ({NAME} = capitals, {name}, {genes}, {stage})")] public string AimFormat = "{NAME}";
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Look-at label position from screen centre (x, y)")] public float[] AimPos = { 200f, 147f };
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Look-at label size (width, height)")] public float[] AimSize = { 247f, 39f };
            [JsonProperty("Look-at label solid background (to cover the word Hemp)")] public bool AimSolid = true;
            [JsonProperty("Look-at label solid background colour")] public string AimSolidColour = "0.176 0.161 0.141 1";
            [JsonProperty("Look-at label icon cell colour")] public string AimCellColour = "0.231 0.216 0.204 1";
            [JsonProperty("Look-at label text colour")] public string AimTextColour = "0.72 0.69 0.65 1";
            [JsonProperty("Maximum bud bushes on the server")] public int MaxBuds = 600;
            [JsonProperty("Match planted clones by genes when the item is gone")] public bool MatchByGenes = true;
            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace, PropertyName = "Berry bush prefab overrides (colour -> prefab path)")] public Dictionary<string, string> BerryOverrides = new Dictionary<string, string>();
            [JsonProperty("Hemp plant prefab override")] public string HempOverride = "";

            [JsonProperty("Freeze test bench plants at their stage")] public bool FreezeTestPlants = true;

            [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
            public List<Strain> Strains = new List<Strain>
            {
                new Strain { Key = "og", Name = "OG Kush", Type = "Hybrid", Genes = "YYYYGG", Description = "Heavy yield, classic all-rounder.", Price = 2500, BudColour = "green", Image = "strain_og_kush.png", Icon = "icon_og_kush.png", BudIcon = "buds_og_kush.png", BudYield = 115 },
                new Strain { Key = "bd", Name = "Blue Dream", Type = "Sativa", Genes = "GGGYYY", Description = "Fast grower with solid harvests.", Price = 2500, BudColour = "blue", Image = "strain_blue_dream.png", Icon = "icon_blue_dream.png", BudIcon = "buds_blue_dream.png", BudYield = 150 },
                new Strain { Key = "ph", Name = "Purple Haze", Type = "Sativa", Genes = "GGGGYY", Description = "Quickest to harvest.", Price = 2500, BudColour = "black", Image = "strain_purple_haze.png", Icon = "icon_purple_haze.png", BudIcon = "buds_purple_haze.png", BudYield = 100 },
                new Strain { Key = "nl", Name = "Northern Lights", Type = "Indica", Genes = "YYYHHG", Description = "Hardy, made for cold biomes.", Price = 2500, BudColour = "red", Image = "strain_northern_lights.png", Icon = "icon_northern_lights.png", BudIcon = "buds_northern_lights.png", BudYield = 100 },
                new Strain { Key = "sd", Name = "Sour Diesel", Type = "Sativa", Genes = "GGYYYY", Description = "Big yields, quick turnaround.", Price = 2500, BudColour = "yellow", Image = "strain_sour_diesel.png", Icon = "icon_sour_diesel.png", BudIcon = "buds_sour_diesel.png", BudYield = 145 },
                new Strain { Key = "ww", Name = "White Widow", Type = "Hybrid", Genes = "GYYYYH", Description = "Max yield with a hardy gene.", Price = 2500, BudColour = "white", Image = "strain_white_widow.png", Icon = "icon_white_widow.png", BudIcon = "buds_white_widow.png", BudYield = 145 }
            };
        }

        public class WpSkin
        {
            public string Name = "";
            [JsonProperty("Picture")] public string Picture = "";
            [JsonProperty("Workshop ID")] public ulong Id;   // the wall wallpaper (and floors/ceilings when they have no ID of their own)
            [JsonProperty("Floor Workshop ID (0 = use the one above)")] public ulong FloorId;
            [JsonProperty("Ceiling Workshop ID (0 = use the one above)")] public ulong CeilingId;
        }

        protected override void LoadDefaultConfig() => config = new Configuration { ConfigVersion = 67 };

        protected override void LoadConfig()
        {
            base.LoadConfig();
            try
            {
                config = Config.ReadObject<Configuration>();
                if (config == null) throw new Exception("empty config");
                if (string.IsNullOrEmpty(config.ImageBaseUrl) || config.ImageBaseUrl.Contains("YOUR-HOST"))
                {
                    config.ImageBaseUrl = new Configuration().ImageBaseUrl;
                    Puts($"Image base URL was still the placeholder; set it to {config.ImageBaseUrl}");
                }
                else if (!config.ImageBaseUrl.EndsWith("/")) config.ImageBaseUrl += "/";
                if (config.ConfigVersion < 2)
                {
                    // Version 2: the strain name label sits over the title bar of Rust's plant panel.
                    var fresh = new Configuration();
                    config.AimPos = fresh.AimPos;
                    config.AimSize = fresh.AimSize;
                    config.AimSolid = fresh.AimSolid;
                    config.AimSolidColour = fresh.AimSolidColour;
                    config.AimFormat = fresh.AimFormat;
                    config.AimRange = fresh.AimRange;
                    config.ConfigVersion = 2;
                    Puts("Config updated to version 2: moved the strain name label over Rust's plant panel title.");
                }
                if (config.ConfigVersion < 4)
                {
                    if (config.TopOnlyStages == null || config.TopOnlyStages.Count == 0) config.TopOnlyStages = new List<string> { "Mature" };
                }
                if (config.ConfigVersion < 3)
                {
                    // Version 3: label colours matched to Rust's own plant panel title bar.
                    var fresh = new Configuration();
                    config.AimSolidColour = fresh.AimSolidColour;
                    config.AimCellColour = fresh.AimCellColour;
                    config.AimTextColour = fresh.AimTextColour;
                    config.AimSolid = true;
                    config.ConfigVersion = 3;
                    Puts("Config updated to version 3: strain name label now matches Rust's panel style.");
                }
                if (config.ConfigVersion < 4) config.ConfigVersion = 4;
                if (config.MatureTop == null) config.MatureTop = new StageTop();
                if (config.LegacyMatureOffset != null && config.LegacyMatureOffset.Length == 3) config.MatureTop.Offset = config.LegacyMatureOffset;
                if (config.LegacyMatureYaw.HasValue) config.MatureTop.Turn = config.LegacyMatureYaw.Value;
                if (!string.IsNullOrEmpty(config.LegacyMatureStage)) config.MatureTop.Size = config.LegacyMatureStage;
                if (config.LegacyMatureFlip.HasValue) config.MatureTop.Flip = config.LegacyMatureFlip.Value;
                if (config.FruitingTop == null || config.ConfigVersion < 5)
                {
                    // Fruiting starts from the normal top bud settings, so nothing moves unexpectedly
                    config.FruitingTop = new StageTop { Show = true, Offset = (float[])config.TopBudOffset.Clone(), Turn = config.TopBudYaw, Size = config.TopBudStage, Flip = config.TopBudFlip };
                }
                if (config.ConfigVersion < 5) config.ConfigVersion = 5;
                if (config.ConfigVersion < 7)
                {
                    // Version 7: new strain pictures (strain_*.png).
                    foreach (var st in config.Strains)
                        if (!string.IsNullOrEmpty(st.Image) && st.Image.StartsWith("clone_")) st.Image = "strain_" + st.Image.Substring("clone_".Length);
                }
                if (config.ConfigVersion < 6)
                {
                    // Version 6: the label controls were removed from the test bench, so put the label back on Rust's title bar.
                    var fresh = new Configuration();
                    config.AimPos = fresh.AimPos;
                    config.AimSize = fresh.AimSize;
                    config.AimSolid = true;
                    config.ConfigVersion = 6;
                    Puts("Config updated to version 6: strain name label reset over Rust's plant panel title.");
                }
                if (config.ConfigVersion < 7)
                {
                    config.ConfigVersion = 7;
                    Puts("Config updated to version 7: new strain pictures.");
                }
                if (config.ConfigVersion < 8)
                {
                    // Inventory icons now come from the plugin's own PNGs; the test Workshop skin showed a headwrap.
                    foreach (var st in config.Strains) if (st != null && st.SkinId == 3859841123UL) st.SkinId = 0;
                    config.ConfigVersion = 8;
                    Puts("Config updated to version 8: clone inventory icons now come from the plugin's own pictures.");
                }
                if (config.ConfigVersion < 9)
                {
                    config.ConfigVersion = 9;
                    Puts("Config updated to version 9: Workshop skins removed; every clone uses the plugin's own icons.");
                }
                if (config.ConfigVersion < 10)
                {
                    config.ConfigVersion = 10;
                    Puts("Config updated to version 10: strain Buds (harvest, sell in the shop).");
                }
                if (config.ConfigVersion < 11)
                {
                    // Real-world bud weights and prices make a plant worth thousands of scrap, so clone packs cost more.
                    foreach (var st in config.Strains) if (st != null && st.Price == 100) st.Price = 2500;
                    if (config.BudStackSize == 1000) config.BudStackSize = 28;
                    config.ConfigVersion = 11;
                    Puts("Config updated to version 11: real bud weights and UK street prices; clone packs now 2500.");
                }
                if (config.ConfigVersion < 12)
                {
                    if (config.PackSize == 5) config.PackSize = 100;
                    config.ConfigVersion = 12;
                    Puts("Config updated to version 12: packs of 100 clones, priced at 10x the strain's grams per plant.");
                }
                if (config.ConfigVersion < 15)
                {
                    // UK deals: bag (1 g), oz (28 g), 9-bar (252 g), half a box (504 g), box (1008 g).
                    config.BudDeals = new Configuration().BudDeals;
                    config.ConfigVersion = 15;
                    Puts("Config updated to version 15: bud deals bag, oz, 9-bar, half a box, box.");
                }
                if (config.ConfigVersion < 16)
                {
                    foreach (var d in config.BudDeals ?? new List<BudDeal>())
                    {
                        if (d == null) continue;
                        if (Mathf.Approximately(d.Grams, 252f) && d.Price == 1250) d.Price = 1500;
                        if (Mathf.Approximately(d.Grams, 504f) && d.Price == 2000) d.Price = 2500;
                    }
                    config.ConfigVersion = 16;
                    Puts("Config updated to version 16: 9-bar 1500, half a box 2500.");
                }
                if (config.ConfigVersion < 17)
                {
                    foreach (var d in config.BudDeals ?? new List<BudDeal>())
                    {
                        if (d == null) continue;
                        if (Mathf.Approximately(d.Grams, 252f) && (d.Price == 1500 || d.Price == 1250)) d.Price = 1250;
                        if (Mathf.Approximately(d.Grams, 504f) && (d.Price == 2500 || d.Price == 2000)) d.Price = 2250;
                    }
                    config.ConfigVersion = 17;
                    Puts("Config updated to version 17: 9-bar 1250, half a box 2250.");
                }
                if (config.ConfigVersion < 18)
                {
                    config.ConfigVersion = 18;
                }
                if (config.ConfigVersion < 19)
                {
                    if (Mathf.Approximately(config.HomeGrownSellDiscount, 0.2f)) config.HomeGrownSellDiscount = 0.4f;
                    config.ConfigVersion = 19;
                    Puts("Config updated to version 19: Home Grown sells 40% cheaper (oz and up).");
                }
                if (config.ConfigVersion < 20)
                {
                    // Real indoor yields per plant (a typical healthy plant), not big outdoor plants. Only old defaults change.
                    var oldYields = new Dictionary<string, int> { { "og", 450 }, { "bd", 600 }, { "ph", 400 }, { "nl", 400 }, { "sd", 575 }, { "ww", 575 } };
                    var newYields = new Dictionary<string, int> { { "og", 115 }, { "bd", 150 }, { "ph", 100 }, { "nl", 100 }, { "sd", 145 }, { "ww", 145 } };
                    int o;
                    foreach (var st in config.Strains ?? new List<Strain>())
                        if (st != null && st.Key != null && oldYields.TryGetValue(st.Key, out o) && st.BudYield == o) st.BudYield = newYields[st.Key];
                    if (config.HomeGrownBudYield == 224) config.HomeGrownBudYield = 56;
                    config.ConfigVersion = 20;
                    Puts("Config updated to version 20: real indoor yields per plant (Blue Dream 150 g, Home Grown 56 g).");
                }
                if (config.ConfigVersion < 21)
                {
                    config.ConfigVersion = 21;
                    Puts("Config updated to version 21: clones cost 25 scrap each for Blue Dream, the rest less by yield.");
                }
                if (config.ConfigVersion < 22)
                {
                    if (Mathf.Approximately(config.ClothPerBudGram, 2f)) config.ClothPerBudGram = 0.5f;
                    config.ConfigVersion = 22;
                    Puts("Config updated to version 22: harvest cloth is half the grams of buds.");
                }
                if (config.ConfigVersion < 23)
                {
                    foreach (var d in config.BudDeals ?? new List<BudDeal>()) if (d != null && d.Button == "HALF BOX") d.Button = "1/2 BOX";
                    config.ConfigVersion = 23;
                    Puts("Config updated to version 23: the half box button reads 1/2 BOX.");
                }
                if (config.ConfigVersion < 24)
                {
                    config.Commands?.RemoveAll(cmd => cmd != null && cmd.StartsWith("/shop|"));
                    config.ConfigVersion = 24;
                    Puts("Config updated to version 24: /shop is gone from the commands list (clones are on Silk Road now).");
                }
                if (config.ConfigVersion < 25) config.ConfigVersion = 25;              // (was: add /outpost and /bandit; removed again in 26)
                if (config.ConfigVersion < 26)
                {
                    config.Commands?.RemoveAll(cmd => cmd != null && (cmd.StartsWith("/outpost|") || cmd.StartsWith("/bandit|")));
                    config.ConfigVersion = 26;
                    Puts("Config updated to version 26: /outpost and /bandit are gone (the monument teleport was removed).");
                }
                if (config.ConfigVersion < 27)
                {
                    if (config.WoodDoorSkin == 3862614352UL && config.WoodDoubleDoorSkin == 3862614705UL)   // the two wooden door IDs were swapped
                    { config.WoodDoorSkin = 3862614705UL; config.WoodDoubleDoorSkin = 3862614352UL; }
                    config.ConfigVersion = 27;
                    Puts("Config updated to version 27: the wooden door and wooden double door skins are the right way round.");
                }
                if (config.ConfigVersion < 28)
                {
                    // the outfit skin IDs were each on the wrong piece (a hoodie got the boots' skin, and so on): put each on its own
                    if (config.OutfitHoodieSkin == 3862595293UL) config.OutfitHoodieSkin = 3862599031UL;
                    if (config.OutfitPantsSkin == 3862597355UL) config.OutfitPantsSkin = 3862598134UL;
                    if (config.OutfitFacemaskSkin == 3862597707UL) config.OutfitFacemaskSkin = 3862598650UL;
                    if (config.OutfitChestplateSkin == 3862598134UL) config.OutfitChestplateSkin = 3862599476UL;
                    if (config.OutfitBootsSkin == 3862598650UL) config.OutfitBootsSkin = 3862595293UL;
                    if (config.OutfitKiltSkin == 3862599031UL) config.OutfitKiltSkin = 3862597355UL;
                    if (config.OutfitGlovesSkin == 3862599476UL) config.OutfitGlovesSkin = 3862597707UL;
                    if (config.OutfitJacketSkin == 3862617808UL) config.OutfitJacketSkin = 3862618566UL;
                    if (config.OutfitHelmetSkin == 3862618566UL) config.OutfitHelmetSkin = 3862617808UL;
                    config.ConfigVersion = 28;
                    Puts("Config updated to version 28: each outfit skin is on its own piece of clothing.");
                }
                if (config.ConfigVersion < 29)
                {
                    if (config.Commands != null && !config.Commands.Any(cmd => cmd != null && cmd.StartsWith("/skin|")))
                    {   // after /kits, or at the end
                        var at = config.Commands.FindIndex(cmd => cmd != null && cmd.StartsWith("/kits|"));
                        config.Commands.Insert(at < 0 ? config.Commands.Count : at + 1, "/skin|Change your items' skins");
                    }
                    config.ConfigVersion = 29;
                    Puts("Config updated to version 29: the skin box (/skin) is in, and in the commands list.");
                }
                if (config.ConfigVersion < 30) { config.ConfigVersion = 30; Puts("Config updated to version 30: the cupboard has a WALLPAPER tab."); }
                if (config.ConfigVersion < 31)
                {
                    if (config.WpTitle == "Wallpaper") config.WpTitle = "Base Skins";
                    config.ConfigVersion = 31; Puts("Config updated to version 31: the cupboard's BASE SKINS panel.");
                }
                if (config.ConfigVersion < 32)
                {
                    config.ConfigVersion = 32; Puts("Config updated to version 32: base skins are single skins you put where you pick (the sets are gone).");
                }
                if (config.ConfigVersion < 33)
                {
                    if (config.WpSkins != null && !config.WpSkins.Any(k => k != null && k.Picture == "pandafilm")) config.WpSkins.Add(new WpSkin { Name = "PANDA FILM", Picture = "pandafilm" });
                    config.ConfigVersion = 33; Puts("Config updated to version 33: a new base skin, PANDA FILM.");
                }
                if (config.ConfigVersion < 34)
                {   // the first six base skins are gone (their pictures were removed); only panda film is left of the defaults
                    var gone = new HashSet<string> { "cropcircles_wall", "cropcircles_floor", "cropcircles_ceiling", "growtent_wall", "growtent_floor", "growtent_ceiling" };
                    config.WpSkins?.RemoveAll(k => k != null && gone.Contains(k.Picture));
                    config.ConfigVersion = 34; Puts("Config updated to version 34: only the PANDA FILM base skin is left of the defaults.");
                }
                if (config.ConfigVersion < 35)
                {
                    var pf = config.WpSkins?.FirstOrDefault(k => k != null && k.Picture == "pandafilm");
                    if (pf != null && pf.Id == 0) pf.Id = 3863588939UL;
                    config.ConfigVersion = 35; Puts("Config updated to version 35: PANDA FILM has its Workshop wallpaper (3863588939).");
                }
                if (config.ConfigVersion < 36)
                {   // the first upload (3863588939) looked like chrome; the new one is the main texture alone
                    foreach (var k in config.WpSkins ?? new List<WpSkin>())
                    {
                        if (k == null) continue;
                        if (k.Id == 3863588939UL || (k.Picture == "pandafilm" && k.Id == 0)) k.Id = 3863602741UL;
                        if (k.FloorId == 3863588939UL) k.FloorId = 0;
                        if (k.CeilingId == 3863588939UL) k.CeilingId = 0;
                    }
                    config.ConfigVersion = 36; Puts("Config updated to version 36: PANDA FILM uses Workshop wallpaper 3863602741.");
                }
                if (config.ConfigVersion < 37)
                {
                    if (config.WpSkins != null && !config.WpSkins.Any(k => k != null && k.Id == 3863606794UL)) config.WpSkins.Add(new WpSkin { Name = "TEST GRID", Picture = "test", Id = 3863606794UL });
                    config.ConfigVersion = 37; Puts("Config updated to version 37: a TEST GRID base skin, to see how Rust lays a wallpaper picture on a block.");
                }
                if (config.ConfigVersion < 38)
                {
                    config.WpSkins?.RemoveAll(k => k != null && k.Id == 3863606794UL);   // the test is done: one picture per block, upright
                    config.ConfigVersion = 38; Puts("Config updated to version 38: the TEST GRID base skin is gone again.");
                }
                if (config.ConfigVersion < 39)
                {
                    var pf = config.WpSkins?.FirstOrDefault(k => k != null && k.Picture == "pandafilm");
                    if (pf != null && pf.FloorId == 0) pf.FloorId = 3863610142UL;
                    config.ConfigVersion = 39; Puts("Config updated to version 39: PANDA FILM has its floor wallpaper (3863610142).");
                }
                if (config.ConfigVersion < 40)
                {
                    var pf = config.WpSkins?.FirstOrDefault(k => k != null && k.Picture == "pandafilm");
                    if (pf != null && pf.CeilingId == 0) pf.CeilingId = 3863611266UL;
                    config.ConfigVersion = 40; Puts("Config updated to version 40: PANDA FILM has its ceiling wallpaper (3863611266).");
                }
                if (config.ConfigVersion < 41)
                {   // floors showed Rust's stock floor and ceilings its stock ceiling: each upload was on the other face
                    if (config.WpFloorSide == 0 && config.WpCeilingSide == 1) { config.WpFloorSide = 1; config.WpCeilingSide = 0; }
                    config.ConfigVersion = 41; Puts("Config updated to version 41: floor wallpaper goes on the top of floors, ceiling wallpaper underneath.");
                }
                if (config.ConfigVersion < 42)
                {   // checked in game with /wplook: on a floor tile side 0 is the top and side 1 the underside (version 41 had them swapped)
                    if (config.WpFloorSide == 1 && config.WpCeilingSide == 0) { config.WpFloorSide = 0; config.WpCeilingSide = 1; }
                    config.ConfigVersion = 42; Puts("Config updated to version 42: floor wallpaper on side 0 (the top), ceiling wallpaper on side 1 (underneath), as checked in game.");
                }
                if (config.ConfigVersion < 43)
                {
                    foreach (var k in config.WpSkins ?? new List<WpSkin>()) if (k != null && k.Id == 3863602741UL) k.Id = 3863637930UL;
                    config.ConfigVersion = 43; Puts("Config updated to version 43: PANDA FILM's wall wallpaper is 3863637930.");
                }
                if (config.ConfigVersion < 44)
                {   // the first floor upload was packed as a spray decal
                    foreach (var k in config.WpSkins ?? new List<WpSkin>()) if (k != null && (k.FloorId == 3863610142UL || (k.Picture == "pandafilm" && k.FloorId == 0))) k.FloorId = 3863638475UL;
                    config.ConfigVersion = 44; Puts("Config updated to version 44: PANDA FILM's floor wallpaper is 3863638475.");
                }
                if (config.ConfigVersion < 45)
                {   // the first ceiling upload was packed as a spray decal
                    foreach (var k in config.WpSkins ?? new List<WpSkin>())
                        if (k != null && k.Picture == "pandafilm") { k.Id = 3863637930UL; k.FloorId = 3863638475UL; k.CeilingId = 3863639004UL; }
                    config.ConfigVersion = 45; Puts("Config updated to version 45: PANDA FILM is wall 3863637930, floor 3863638475, ceiling 3863639004.");
                }
                if (config.ConfigVersion < 46)
                {   // all three remade: wall 3863637930, floor 3863651517, ceiling 3863639004
                    foreach (var k in config.WpSkins ?? new List<WpSkin>())
                        if (k != null && k.Picture == "pandafilm") { k.Id = 3863637930UL; k.FloorId = 3863651517UL; k.CeilingId = 3863639004UL; }
                    config.ConfigVersion = 46; Puts("Config updated to version 46: PANDA FILM is wall 3863637930, floor 3863651517, ceiling 3863639004.");
                }
                if (config.ConfigVersion < 47)
                {   // the ceiling remade
                    foreach (var k in config.WpSkins ?? new List<WpSkin>()) if (k != null && k.Picture == "pandafilm") k.CeilingId = 3863665759UL;
                    config.ConfigVersion = 47; Puts("Config updated to version 47: PANDA FILM's ceiling wallpaper is 3863665759.");
                }
                if (config.ConfigVersion < 48)
                {   // Rust's own wallpaper tool put a ceiling on side 0 of the floor: a floor tile has one slot, which shows on top
                    // for a floor skin and underneath for a ceiling skin. Side 1 only ever showed Rust's plain ceiling tiles.
                    config.WpCeilingSide = config.WpFloorSide;
                    config.ConfigVersion = 48; Puts("Config updated to version 48: ceiling wallpaper uses the floor tile's one slot, like Rust's own tool.");
                }
                if (config.ConfigVersion < 49)
                {   // the ceiling upload again, with blank detail maps so Rust's own tile pattern doesn't show through
                    foreach (var k in config.WpSkins ?? new List<WpSkin>()) if (k != null && k.Picture == "pandafilm") k.CeilingId = 3863971961UL;
                    config.ConfigVersion = 49; Puts("Config updated to version 49: PANDA FILM's ceiling wallpaper is 3863971961.");
                }
                if (config.ConfigVersion < 50)
                {   // the ceiling again: the app only uploads its own five pictures, so the blank detail maps go up as the
                    // emission and gloss pictures, renamed to the detail slots in the manifest
                    foreach (var k in config.WpSkins ?? new List<WpSkin>()) if (k != null && k.Picture == "pandafilm") k.CeilingId = 3863982910UL;
                    config.ConfigVersion = 50; Puts("Config updated to version 50: PANDA FILM's ceiling wallpaper is 3863982910.");
                }
                if (config.ConfigVersion < 51)
                {   // the ceiling with a dark gloss map: without one Rust uses its own ceiling gloss, whose tile grid showed through
                    foreach (var k in config.WpSkins ?? new List<WpSkin>()) if (k != null && k.Picture == "pandafilm") k.CeilingId = 3863989224UL;
                    config.ConfigVersion = 51; Puts("Config updated to version 51: PANDA FILM's ceiling wallpaper is 3863989224.");
                }
                if (config.ConfigVersion < 52)
                {   // the new settings come in with their defaults
                    config.ConfigVersion = 52; Puts("Config updated to version 52: right click with the Wallpaper Tool also shows the base skins.");
                }
                if (config.ConfigVersion < 53)
                {
                    config.ConfigVersion = 53; Puts("Config updated to version 53: a placed large planter becomes a 5 x 5 grid of plant pots.");
                }
                if (config.ConfigVersion < 54)
                {   // the Grower kit gives a Pot Grid Planter and has no cooldown
                    var g = config.Kits?.FirstOrDefault(k => k != null && k.Key == "grower");
                    if (g != null) { g.CooldownHours = 0; if (g.Items == null) g.Items = new List<KitItem>(); if (!g.Items.Any(i => i != null && i.Item == "potgrid")) g.Items.Add(new KitItem { Item = "potgrid" }); }
                    config.ConfigVersion = 54; Puts("Config updated to version 54: the Grower kit gives a Pot Grid Planter and has no cooldown.");
                }
                if (config.ConfigVersion < 55)
                {   // back to: every large planter becomes the pot grid (no separate item); the Grower kit as it was
                    var g = config.Kits?.FirstOrDefault(k => k != null && k.Key == "grower");
                    if (g != null) { if (g.CooldownHours <= 0) g.CooldownHours = 24; g.Items?.RemoveAll(i => i != null && i.Item == "potgrid"); }
                    config.ConfigVersion = 55; Puts("Config updated to version 55: every large planter becomes the pot grid again; the Grower kit has its 24h cooldown back.");
                }
                if (config.ConfigVersion < 56)
                {
                    if (string.IsNullOrEmpty(config.PotGridTray)) config.PotGridTray = "tunalight";
                    config.ConfigVersion = 56; Puts("Config updated to version 56: each pot in a pot grid sits on a tuna can lamp tray.");
                }
                if (config.ConfigVersion < 57)
                {   // the tuna can lamp stood on a post and put the pots on stilts: a bamboo barrel sunk into the floor instead
                    if (config.PotGridTray == "tunalight") config.PotGridTray = "bamboo.barrel";
                    config.ConfigVersion = 57; Puts("Config updated to version 57: pot grid trays are bamboo barrel tops sunk into the floor.");
                }
                if (config.ConfigVersion < 58)
                {   // an upside-down ceiling light round each pot, like a saucer; the pots stand on the floor inside it
                    if (string.IsNullOrEmpty(config.PotGridTray) || config.PotGridTray == "bamboo.barrel") { config.PotGridTray = "ceilinglight"; config.PotGridTrayHeight = .1f; }
                    config.ConfigVersion = 58; Puts("Config updated to version 58: pot grid trays are upside-down ceiling lights.");
                }
                if (config.ConfigVersion < 59)
                {   // a ceiling light's shade swings on its cord, so it can't sit still as a dish: no trays for now
                    if (config.PotGridTray == "ceilinglight") config.PotGridTray = "";
                    config.ConfigVersion = 59; Puts("Config updated to version 59: pot grid trays off (the ceiling light swings on its cord).");
                }
                if (config.ConfigVersion < 60)
                {   // a second plant pot sunk into the floor under each pot: its rim shows as a terracotta saucer round the base
                    if (string.IsNullOrEmpty(config.PotGridTray)) { config.PotGridTray = "plantpot.single"; config.PotGridTrayHeight = .04f; config.PotGridTrayUpsideDown = false; config.PotGridPotsOnTray = true; }
                    config.ConfigVersion = 60; Puts("Config updated to version 60: each pot in a pot grid stands on a sunk-in pot, its rim showing as a saucer.");
                }
                if (config.ConfigVersion < 61)
                {
                    if (config.PotGridTray == "plantpot.single" && config.PotGridTrayHeight < .1f) config.PotGridTrayHeight = .1f;
                    config.ConfigVersion = 61; Puts("Config updated to version 61: pot grid saucers show 10 cm above the floor.");
                }
                if (config.ConfigVersion < 62)
                {   // anything sunk into the floor flickers (the game hides it when its base is under the floor): saucers off
                    if (config.PotGridTray == "plantpot.single") config.PotGridTray = "";
                    config.PotGridPotGap = 0f;
                    config.ConfigVersion = 62; Puts("Config updated to version 62: pot grid saucers off (sunk-in saucers flicker).");
                }
                if (config.ConfigVersion < 63)
                {   // saucers back, each attached to the pot standing on it
                    if (string.IsNullOrEmpty(config.PotGridTray)) config.PotGridTray = "plantpot.single";
                    if (config.PotGridPotGap == 0f) config.PotGridPotGap = .02f;
                    config.ConfigVersion = 63; Puts("Config updated to version 63: pot grid saucers back on, each attached to its pot.");
                }
                if (config.ConfigVersion < 64)
                {   // Hud.Menu still drew over Rust's hold-E wheel: the lowest layer instead
                    if (config.AimLayer == "Hud.Menu") config.AimLayer = "Hud";
                    config.ConfigVersion = 64; Puts("Config updated to version 64: the strain name label is on the Hud layer.");
                }
                if (config.ConfigVersion < 66)
                {   // the LED grow light is gone; dropped buds look like the clone's red bag (not a bleach bottle); 4 x 4 pot grids
                    config.Kits?.FirstOrDefault(k => k != null && k.Key == "grower")?.Items?.RemoveAll(x => x != null && x.Item == "ledlight");
                    if (config.BudItem == "bleach") config.BudItem = "auto";
                    if (config.PotGrid == 5) config.PotGrid = 4;
                    config.ConfigVersion = 66; Puts("Config updated to version 66: buds drop as a red bag, pot grids are 4 x 4.");
                }
                if (config.ConfigVersion < 67)
                {   // no saucers; every pot grid already out is re-laid without them once the server's up
                    config.PotGridTray = ""; pgRespawnAll = true;
                    config.ConfigVersion = 67; Puts("Config updated to version 67: pot grids have no saucers; every grid is re-laid without them.");
                }
                if (config.BudDeals == null || config.BudDeals.Count == 0) config.BudDeals = new Configuration().BudDeals;
                if (config.GunOffers == null) config.GunOffers = new Configuration().GunOffers;
                // Fill in inventory icons, bud icons and bud prices that ship with the plugin, for strains that don't have one yet.
                var defaultStrains = new Configuration().Strains;
                foreach (var st in config.Strains)
                {
                    if (st == null) continue;
                    var def = defaultStrains.FirstOrDefault(d => d.Key == st.Key);
                    if (st.Icon == null && def != null) st.Icon = def.Icon;
                    if (st.BudIcon == null) st.BudIcon = def != null ? def.BudIcon : "";
                    if (st.BudYield < 0) st.BudYield = def != null ? def.BudYield : 56;
                }
                if (config.DryStages == null || config.DryStages.Count == 0) config.DryStages = new Configuration().DryStages;
                foreach (var dsv in config.DryStages.Values) if (dsv != null && (dsv.Offset == null || dsv.Offset.Length != 3)) dsv.Offset = new[] { 0f, 0f, 0f };
                // Older versions appended default lists on every load; collapse any duplicates.
                var before = config.Strains.Count + config.Rules.Count + config.Commands.Count + config.BudStages.Count;
                config.Strains = config.Strains.Where(x => x != null && !string.IsNullOrEmpty(x.Key)).GroupBy(x => x.Key).Select(grp => grp.First()).ToList();
                config.Rules = config.Rules.Distinct().ToList();
                config.Commands = config.Commands.Distinct().ToList();
                config.BudStages = config.BudStages.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (config.TopOnlyStages != null) config.TopOnlyStages = config.TopOnlyStages.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                var after = config.Strains.Count + config.Rules.Count + config.Commands.Count + config.BudStages.Count;
                if (after < before) Puts($"Removed {before - after} duplicated entries from the config.");
            }
            catch (Exception e)
            {
                PrintError($"Config file is invalid ({e.Message}); using defaults. Fix the JSON and reload.");
                LoadDefaultConfig();
            }
            SaveConfig();
        }

        protected override void SaveConfig() => Config.WriteObject(config, true);

        private class StoredData
        {
            public Dictionary<ulong, string> PlantStrains = new Dictionary<ulong, string>();
        }

        private void LoadData()
        {
            data = Interface.Oxide.DataFileSystem.ReadObject<StoredData>(Name) ?? new StoredData();
        }

        private void SaveData() => Interface.Oxide.DataFileSystem.WriteObject(Name, data);

        #endregion

        #region Lifecycle

        private void Init()
        {
            permission.RegisterPermission(PermAdmin, this);
            foreach (var k in config.Kits ?? new List<KitDef>())   // each kit's permission (only cropcircles.* can be registered here)
                if (k != null && !string.IsNullOrEmpty(k.Permission) && k.Permission.StartsWith("cropcircles.", StringComparison.OrdinalIgnoreCase) && !permission.PermissionExists(k.Permission, this))
                    permission.RegisterPermission(k.Permission, this);
            kitClaims = Interface.Oxide.DataFileSystem.ReadObject<Dictionary<ulong, Dictionary<string, DateTime>>>(Name + "_Kits") ?? new Dictionary<ulong, Dictionary<string, DateTime>>();
            LoadData();
            coin = Interface.Oxide.DataFileSystem.ReadObject<CoinData>(Name + "_ScrapCoin") ?? new CoinData();
            tube = Interface.Oxide.DataFileSystem.ReadObject<TubeData>(Name + "_GrowTube") ?? new TubeData();
            tube.Unsubs.Clear();   // CropCircles TV can't be unsubscribed from: anyone who did is subscribed again
            LoadPcState();
            LoadPisscord();
            AuInit();
            SbInit();
            WpPatch();
            WtLoad();
        }

        // Every hemp plant on the map. Plants have no hit shape on the server, so they can't be found by looking around.
        private readonly HashSet<GrowableEntity> allPlants = new HashSet<GrowableEntity>();

        private void OnEntitySpawned(GrowableEntity plant)
        {
            if (plant != null && !pgFilling && pgOf.Count > 0) { var pl = plant; NextTick(() => PgPlanted(pl)); }   // a pot grid: fill the rest
            if (plant != null && IsHemp(plant)) allPlants.Add(plant);
        }

        private List<GrowableEntity> PlantsNear(Vector3 pos, float radius)
        {
            var list = new List<GrowableEntity>();
            var r2 = radius * radius;
            allPlants.RemoveWhere(p => p == null || p.IsDestroyed);
            foreach (var p in allPlants)
                if (p.net != null && !budIds.Contains(p.net.ID.Value) && (p.transform.position - pos).sqrMagnitude <= r2) list.Add(p);
            return list;
        }

        private void OnServerInitialized()
        {
            try { PgLoad(); if (pgRespawnAll) { pgRespawnAll = false; PgRespawnAll(); } }   // after Rust has loaded the map's entities, so the pots it lists can be found
            catch (Exception ex) { PrintWarning("Pot grids: couldn't load the saved grids: " + ex.Message); }   // never stops the rest of startup
            PowerAllDesks();                                   // dealer PC desks need no power
            SkinAllVending();                                  // vending machines already out get the Crop Circles skin
            SkinAllBoxes();                                    // and large wood boxes theirs
            SkinAllFurnaces();                                 // and furnaces theirs
            SkinAllSleepingBags();                             // and sleeping bags theirs
            SkinAllDoors();                                    // and armored doors and double doors theirs
            foreach (var p in BasePlayer.activePlayerList.ToList()) SkinPlayerItems(p);   // and the outfit on what players wear
            foreach (var p in BasePlayer.activePlayerList)       // desks already in inventories get the Dealers PC name too
                foreach (var box in new[] { p.inventory.containerMain, p.inventory.containerBelt, p.inventory.containerWear })
                    if (box?.itemList != null) foreach (var it in box.itemList.ToList()) NameDeskItem(it);
            srTimer = timer.Every(60f, ArTopUp);   // Armory's buy orders come and go
            deskPowerTimer = timer.Every(10f, PowerAllDesks);
            hitTimer = timer.Every(60f, ExpireContracts);     // Time To Kill contracts run out
            HsStartTimer();                                    // High Stakes rounds
            CoinStart();
            foreach (var e in BaseNetworkable.serverEntities)
            {
                var g = e as GrowableEntity;
                if (g != null && IsHemp(g)) allPlants.Add(g);
            }
            FindPrefabs();
            foreach (var s in config.Strains) encodedGenes[s.Key] = EncodeGenes(s.Genes);
            RegisterImages();
            LoadIcons();
            LoadPanelImages();
            ApplyInstantCraft();
            SetBudStackSize();
            foreach (var p in BasePlayer.activePlayerList.ToList()) BudConvertPlayer(p);   // buds made before the red bag switch
            // give ImageLibrary a moment to have its copies ready, then preload for everyone already online
            timer.Once(5f, () => { foreach (var p in BasePlayer.activePlayerList) PreloadImages(p); });
            RebuildAllBuds();
            StartLabelTimer();
            AuStart();
        }

        private void Unload()
        {
            HsRefundAll();
            SavePisscord();
            foreach (var p in BasePlayer.activePlayerList) CuiHelper.DestroyUi(p, ShopUi);
            RestoreCraftTimes();
            AuUnload();
            SbUnload();
            WpUnpatch();
            foreach (var p in BasePlayer.activePlayerList) CuiHelper.DestroyUi(p, WtUi);
            if (imgLoader != null) ServerMgr.Instance.StopCoroutine(imgLoader);
            SavePcState();
            SaveCoin();
            SaveTube();
            if (budDef != null && budStackBefore > 0) budDef.stackable = budStackBefore;
            foreach (var ht in hitTests.Values) ht?.Destroy();
            foreach (var p in BasePlayer.activePlayerList)
            {
                CuiHelper.DestroyUi(p, RootUi);
                CuiHelper.DestroyUi(p, LaptopUi);
                CuiHelper.DestroyUi(p, TestUi);
                CuiHelper.DestroyUi(p, PreloadUi);
                CuiHelper.DestroyUi(p, HitUi);
                CuiHelper.DestroyUi(p, PreloadIconsUi);
            }
            foreach (var bush in buds.Values.Concat(topBuds.Values).Concat(dryOverlays.Values).ToList()) if (bush != null && !bush.IsDestroyed) bush.Kill();
            buds.Clear();
            topBuds.Clear();
            dryOverlays.Clear();
            aimTimer?.Destroy();
            if (iconLoader != null) ServerMgr.Instance.StopCoroutine(iconLoader);
            foreach (var p in BasePlayer.activePlayerList) DestroyAimLabel(p, true);
            budIds.Clear();
            SaveData();
        }

        private void OnServerSave() { PgSave(); SaveData(); SaveTube(); SavePcState(); SavePisscord(); }

        private void OnPlayerConnected(BasePlayer player)
        {
            timer.Once(2f, () => PreloadImages(player));
            timer.Once(3f, () => SkinPlayerItems(player));     // the outfit skins on what they wear
            timer.Once(3f, () => BudConvertPlayer(player));    // buds made before the red bag switch
        }

        private readonly HashSet<ulong> wokeThisSession = new HashSet<ulong>();
        private void OnPlayerSleepEnded(BasePlayer player)
        {
            // once per visit, when they're surely in the game (UI sent while they're still loading in can be lost)
            if (player != null && wokeThisSession.Add(player.userID)) PreloadImages(player, true); else PreloadImages(player);
            if (!config.OpenOnConnect || player == null || shownThisSession.Contains(player.userID)) return;
            shownThisSession.Add(player.userID);
            OpenWelcome(player, "home");
        }

        private void OnPlayerDisconnected(BasePlayer player)
        {
            aimShowing.Remove(player.userID);
            aimMisses.Remove(player.userID);
            shownThisSession.Remove(player.userID);
            preloaded.Remove(player.userID);
            wokeThisSession.Remove(player.userID);
            openTab.Remove(player.userID);
            laptopDesk.Remove(player.userID);
            buyCooldown.Remove(player.userID);
            sellCooldown.Remove(player.userID);
            orderCooldown.Remove(player.userID);
            srSellBtns.Remove(player.userID);
            uiMemo.Remove(player.userID); pcShown.Remove(player.userID); pcFocus.Remove(player.userID);
            shopOpen.Remove(player.userID); shopQty.Remove(player.userID);
            auViewing.Remove(player.userID);
            auDays.Remove(player.userID); auTab.Remove(player.userID); skPick.Remove(player.userID); skPlaces.Remove(player.userID); skPage.Remove(player.userID); skPop.Remove(player.userID);
            sbOpen.Remove(player.userID);
        }

        private void OnPlayerDeath(BasePlayer player, HitInfo info)
        {
            if (player == null) return;
            CollectContracts(player, info);
            CuiHelper.DestroyUi(player, RootUi);
            CuiHelper.DestroyUi(player, TestUi);
            openTab.Remove(player.userID);
            SbClose(player);
        }

        #endregion

        #region Prefabs, genes and images

        private static readonly string[] BudColours = { "red", "blue", "green", "yellow", "white", "black" };

        // Every plantable item knows the plant it grows into, so ask the item instead of guessing paths.
        private static string PrefabFromItem(params string[] shortnames)
        {
            foreach (var shortname in shortnames)
            {
                var def = ItemManager.FindItemDefinition(shortname);
                var deployable = def == null ? null : def.GetComponent<ItemModDeployable>();
                var path = deployable?.entityPrefab?.resourcePath;
                if (!string.IsNullOrEmpty(path)) return path;
            }
            return null;
        }

        private static IEnumerable<string> ManifestPaths()
        {
            var seen = new HashSet<string>();
            if (GameManifest.Current?.entities != null)
                foreach (var p in GameManifest.Current.entities) if (p != null && seen.Add(p)) yield return p;
        }

        private static string FromManifest(Func<string, bool> match) => ManifestPaths().FirstOrDefault(match);

        private void FindPrefabs()
        {
            hempPrefab = !string.IsNullOrEmpty(config.HempOverride)
                ? config.HempOverride
                : PrefabFromItem("clone.hemp", "seed.hemp")
                  ?? FromManifest(p => p.Contains("hemp") && p.Contains("entity") && !p.Contains("collectable"));
            if (hempPrefab == null) PrintWarning("Could not find the hemp plant prefab. Run 'cropcircles.prefabs hemp' in the server console and put the path under 'Hemp plant prefab override'.");
            else Puts($"Hemp prefab: {hempPrefab}");

            berryPrefabs.Clear();
            foreach (var colour in BudColours)
            {
                string path;
                if (!config.BerryOverrides.TryGetValue(colour, out path) || string.IsNullOrEmpty(path))
                {
                    var c = colour;
                    path = PrefabFromItem($"clone.{c}.berry", $"seed.{c}.berry")
                           ?? FromManifest(p => p.Contains("berry") && p.Contains("entity") && Path.GetFileName(p).Contains(c) && !p.Contains("collectable"));
                }
                if (path == null) PrintWarning($"No berry bush prefab found for '{colour}'. Run 'cropcircles.prefabs berry' and add it under 'Berry bush prefab overrides'.");
                else
                {
                    berryPrefabs[colour] = path;
                    Puts($"Bud prefab ({colour}): {path}");
                }
            }
        }

        // which items drop as the same red bag as a clone: buds need an item with that world model that players can't get
        // otherwise (the drop model comes from the item itself, on each player's game, so a plugin can only pick the item)
        [ConsoleCommand("cropcircles.bagitems")]
        private void CmdBagItems(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player != null && !IsAdmin(player)) return;
            var bag = BagKey(ItemManager.FindItemDefinition("clone.hemp"));
            var lines = new List<string> { $"clone.hemp drops as: {(bag == "" ? "the plain red bag (no model of its own)" : bag)}; buds are made from {budItem}. Items that drop the same ('ok' = does nothing in a player's hands):" };
            foreach (var d in ItemManager.itemList.Where(d => d != null && BagKey(d) == bag).OrderBy(d => d.shortname))
                {
                    var craft = d.Blueprint != null && d.Blueprint.userCraftable;
                    var deploy = d.GetComponent<ItemModDeployable>() != null;
                    lines.Add($"  {(BagHarmless(d) ? "ok " : "   ")} {d.shortname}  ({d.displayName?.english}){(craft ? "  craftable" : "")}{(deploy ? "  deployable" : "")}  stack {d.stackable}  category {d.category}");
                }
            var text = string.Join("\n", lines);
            if (player != null) player.ConsoleMessage(text); else Puts(text);
        }

        [ConsoleCommand("cropcircles.prefabs")]
        private void CmdPrefabs(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player != null && !IsAdmin(player)) return;
            FindPrefabs();
            var word = arg.GetString(0, "").ToLowerInvariant();
            var lines = new List<string>
            {
                $"Hemp prefab in use: {hempPrefab ?? "NONE"}",
                $"From item clone.hemp: {PrefabFromItem("clone.hemp") ?? "none"} | seed.hemp: {PrefabFromItem("seed.hemp") ?? "none"}"
            };
            foreach (var c in BudColours)
            {
                string p;
                berryPrefabs.TryGetValue(c, out p);
                lines.Add($"Bud {c}: {p ?? "NONE"}");
            }
            if (!string.IsNullOrEmpty(word))
            {
                var matches = ManifestPaths().Where(p => p.ToLowerInvariant().Contains(word)).Take(40).ToList();
                lines.Add($"Prefab paths containing '{word}' ({matches.Count} shown):");
                lines.AddRange(matches);
            }
            arg.ReplyWith(string.Join("\n", lines.ToArray()));
            if (player != null && openTest.Contains(player.userID)) DrawTest(player);
        }

        private static GrowableGenetics.GeneType CharToGene(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'G': return GrowableGenetics.GeneType.GrowthSpeed;
                case 'Y': return GrowableGenetics.GeneType.Yield;
                case 'H': return GrowableGenetics.GeneType.Hardiness;
                case 'W': return GrowableGenetics.GeneType.WaterRequirement;
                default: return GrowableGenetics.GeneType.Empty;
            }
        }

        private int EncodeGenes(string genes)
        {
            var g = new GrowableGenes();
            for (var i = 0; i < 6 && i < genes.Length; i++) g.Genes[i].Set(CharToGene(genes[i]), true);
            return GrowableGeneEncoding.EncodeGenesToInt(g);
        }

        // Sets genes as the plant's original genes (first set), so Rust shows one clean row instead of a crossbreed change.
        private static void SetGenes(GrowableGenes genes, string pattern)
        {
            if (genes?.Genes == null) return;
            for (var i = 0; i < genes.Genes.Length && i < pattern.Length; i++) genes.Genes[i].Set(CharToGene(pattern[i]), true);
        }

        private void ApplyGenes(GrowableEntity plant, Strain strain)
        {
            SetGenes(plant.Genes, strain.Genes);
            plant.SendNetworkUpdate();
        }

        private string ImageUrl(string file) => config.ImageBaseUrl + file;

        private void RegisterImages()
        {
            if (!config.UseImageLibrary || ImageLibrary == null) return;
            foreach (var file in AllImageFiles()) ImageLibrary.Call("AddImage", ImageUrl(file), "cc_" + file, 0UL);
        }

        private IEnumerable<string> AllImageFiles()
        {
            var files = new List<string>
            {
                "frame.png", "logo.png", "close.png", "tab_on.png", "tab_off.png", "hero_grow.png", "hero_wipe.png",
                "stat.png", "steps.png", "tip.png", "cmd.png", "gene.png", "target.png", "info.png", "leaf.png", "field.png",
                "field_st.png", "shop_card.png", "buy.png", "buy_off.png", "balance.png", "pc_screen.png", "pc_window.png", "app_wallet.png", "app_tube.png", "app_chat.png", "pc_server.png", "kit_card.png", "icon_kits.png", "pis_rail.png", "pis_side.png", "pis_main.png", "pis_members.png", "pis_input.png", "hs_graph.png", "hs_card.png", "site_stakes.png", "app_avatar.png", "app_map.png", "app_you.png", "app_search.png", "tube_1.png", "tube_2.png", "tube_3.png", "tube_4.png", "tube_5.png", "tube_6.png", "tube_7.png", "tube_8.png", "tube_9.png", "tube_10.png", "tube_11.png", "tube_12.png", "tube_home.png", "tube_shorts.png", "tube_you.png", "tube_subs.png", "tube_later.png", "tube_history.png", "tube_like.png", "tube_dislike.png", "tube_mic.png", "tube_bell.png", "tube_plus.png", "tube_more.png", "tube_next.png", "tube_prev.png", "tube_up.png", "tube_down.png", "tube_play.png", "tube_share.png", "tube_save.png", "tube_dot.png", "tube_alert.png", "tube_reload.png", "app_toke.png", "coin_card.png", "balance_wide.png", "fav_box.png", "addr_bar.png", "toke_bar.png", "site_armory.png", "site_silkroad.png", "sr_side.png", "sr_card.png", "site_robbin.png", "site_hitman.png", "toke_menu.png", "fav_box_scam.png", "addr_bar_scam.png", "scam_result.png", "ddd_logo.png", "fib_seal.png", "fib_card.png", "site_seized.png", "stock_row.png", "icon_home.png", "icon_shop.png", "icon_rules.png",
                "icon_grow.png", "icon_wipe.png", "icon_cmds.png", "sell_bar.png", "buds_og_kush.png",
                "au_card.png", "au_row.png", "au_prot.png", "au_btn.png", "au_btn_off.png", "au_btn_stop.png", "au_buy.png", "au_buy_off.png", "au_sq.png", "au_days.png", "au_chip_ok.png", "au_chip_bad.png", "au_shield.png", "au_frame_top.png", "au_frame_bot.png", "au_frame_l.png", "au_frame_r.png", "au_btn_w.png", "au_btn_w_off.png", "au_btn_w_stop.png", "sk_card.png", "sk_pop.png", "wt_panel.png", "sk_place_w.png", "sk_place_w_on.png", "wp_pandafilm.png", "sb_frame.png", "sb_tile.png", "sb_tile_on.png", "pc_boot.png", "pc_login.png", "pc_avatar.png", "pc_search.png", "pc_search_on.png", "pc_menu_top.png", "pc_menu_mid.png", "pc_menu_foot.png", "pc_power.png", "pc_logo_small.png", "pc_avatar_small.png", "avatar_mask_card.png", "avatar_mask_win.png", "shop_bg.png", "shop_row.png", "shop_slot.png"
            };
            files.AddRange(config.Strains.Select(s => s.Image));
            for (var i = 0; i < SeizedSites.Length; i++) files.Add($"seized_{i}.png");   // each seized site's favicon
            foreach (var k in new[] { "home", "vendor", "login", "listing" }) for (var n = 0; n < 3; n++) files.Add($"photo_{k}_{n}.png");   // DuckDuckDank's photos
            files.Add("photo_logo.png"); files.Add("hit_row.png");
            for (var n = 0; n < 6; n++) files.Add($"vid_{n}.png");   // and video thumbnails
            if (!string.IsNullOrEmpty(config.HomeGrownImage)) files.Add(config.HomeGrownImage);
            return files;
        }

        // ---- Panel pictures, served by this server ----
        // Every panel picture is downloaded once by the server (from the image base URL) and stored in the server's own
        // file storage, the way Rust serves pictures. Players' games then fetch them over the game connection and keep
        // them, instead of each game downloading every picture from the web, which is slow and starts over each time.
        // A copy of each picture is kept in oxide/data/CropCircles_Images, so after a restart they're ready at once; the
        // web copies are checked in the background and any that changed are swapped in.
        private readonly Dictionary<string, uint> imgCrc = new Dictionary<string, uint>();   // file name -> stored picture
        private readonly Dictionary<string, int> imgSize = new Dictionary<string, int>();
        private Coroutine imgLoader;
        private string ImgCacheDir => System.IO.Path.Combine(Interface.Oxide.DataDirectory, Name + "_Images");

        private void LoadPanelImages()
        {
            var files = AllImageFiles().Distinct().ToList();
            try
            {   // the copies kept from last time: ready straight away
                System.IO.Directory.CreateDirectory(ImgCacheDir);
                foreach (var f in files)
                {
                    var path = System.IO.Path.Combine(ImgCacheDir, f);
                    if (!System.IO.File.Exists(path)) continue;
                    var bytes = System.IO.File.ReadAllBytes(path);
                    var crc = bytes.Length > 0 ? StorePng(bytes) : 0;
                    if (crc != 0) { imgCrc[f] = crc; imgSize[f] = bytes.Length; }
                }
            }
            catch (Exception ex) { PrintWarning("Reading the saved pictures: " + ex.Message); }
            if (imgCrc.Count > 0) Puts($"{imgCrc.Count} panel pictures ready from the saved copies.");
            if (imgLoader != null) ServerMgr.Instance.StopCoroutine(imgLoader);
            imgLoader = ServerMgr.Instance.StartCoroutine(DownloadPanelImages(files));
        }

        private System.Collections.IEnumerator DownloadPanelImages(List<string> files)
        {
            int got = 0, changed = 0, failed = 0;
            foreach (var f in files)
            {
                using (var www = UnityEngine.Networking.UnityWebRequest.Get(ImageUrl(f)))
                {
                    yield return www.SendWebRequest();
                    if (www.result != UnityEngine.Networking.UnityWebRequest.Result.Success) { failed++; continue; }
                    var bytes = www.downloadHandler.data;
                    if (bytes == null || bytes.Length == 0) { failed++; continue; }
                    got++;
                    var crc = StorePng(bytes);
                    if (crc == 0) continue;
                    uint had; if (imgCrc.TryGetValue(f, out had) && had == crc) continue;   // the same picture as the saved copy
                    imgCrc[f] = crc; imgSize[f] = bytes.Length; changed++;
                    try { System.IO.File.WriteAllBytes(System.IO.Path.Combine(ImgCacheDir, f), bytes); } catch { }
                }
            }
            imgLoader = null;
            Puts($"Panel pictures: {imgCrc.Count} served by this server ({got} checked online, {changed} new or changed{(failed > 0 ? $", {failed} couldn't be downloaded" : "")}).");
            if (changed > 0) foreach (var p in BasePlayer.activePlayerList) PreloadImages(p, true);   // everyone gets the new ones now
        }

        // ---- Inventory icons ----
        // Rust shows a custom picture on any item whose itemImageId is the CRC of a PNG in the server's FileStorage.
        // The plugin downloads its own icon PNGs once, stores them, and remembers each CRC by strain key.
        private readonly Dictionary<string, uint> iconCrc = new Dictionary<string, uint>();
        private Coroutine iconLoader;

        private void LoadIcons()
        {
            if (iconLoader != null) ServerMgr.Instance.StopCoroutine(iconLoader);
            iconCrc.Clear();
            var jobs = config.Strains.Where(s => s != null && !string.IsNullOrEmpty(s.Icon)).Select(s => new KeyValuePair<string, string>(s.Key, s.Icon)).ToList();
            if (!string.IsNullOrEmpty(config.HomeGrownIcon)) jobs.Add(new KeyValuePair<string, string>("home", config.HomeGrownIcon));
            foreach (var st in config.Strains)
                if (st != null && !string.IsNullOrEmpty(st.BudIcon)) jobs.Add(new KeyValuePair<string, string>("bud:" + st.Key, st.BudIcon));
            if (!string.IsNullOrEmpty(config.HomeGrownBudIcon)) jobs.Add(new KeyValuePair<string, string>("bud:home", config.HomeGrownBudIcon));
            if (!string.IsNullOrEmpty(config.PotGridIcon)) jobs.Add(new KeyValuePair<string, string>("potgrid", config.PotGridIcon));
            iconLoader = ServerMgr.Instance.StartCoroutine(DownloadIcons(jobs));
        }

        private System.Collections.IEnumerator DownloadIcons(List<KeyValuePair<string, string>> jobs)
        {
            foreach (var job in jobs)
            {
                using (var www = UnityEngine.Networking.UnityWebRequest.Get(ImageUrl(job.Value)))
                {
                    yield return www.SendWebRequest();
                    if (www.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
                    {
                        PrintWarning($"Couldn't download inventory icon {job.Value}: {www.error}");
                        continue;
                    }
                    var bytes = www.downloadHandler.data;
                    if (bytes == null || bytes.Length == 0) continue;
                    var crc = StorePng(bytes);
                    if (crc != 0) iconCrc[job.Key] = crc;
                }
            }
            Puts($"Loaded {iconCrc.Count} inventory icons (clones and buds).");
            IconMember();
            foreach (var p in BasePlayer.activePlayerList) PreloadIcons(p);
            iconLoader = null;
        }

        // Any hemp clone that lands in a container without an icon gets one: shop strains by their name
        // ("OG Kush Clone"), plain clones cut from ordinary hemp get the Home Grown icon.
        private void OnItemAddedToContainer(ItemContainer container, Item item)
        {
            AuChanged(container); AuKickTool(container, item);   // an open cupboard's panel follows its contents
            SkinDefaultItem(item);                              // vending machines, boxes, furnaces, bags get the Crop Circles skin
            if (NameDeskItem(item)) return;
            if (PgIsItem(item)) { uint pc; if (iconCrc.TryGetValue("potgrid", out pc) && GetItemIcon(item) != pc) { SetItemIcon(item, pc); RefreshIconLater(item); } return; }
            if (item?.info != null && budDef != null && item.info.shortname != budItem && (item.info.shortname == "bleach" || item.info.shortname == config.BudItem)) { var old = item; NextTick(() => BudConvert(old)); return; }
            if (item?.info != null && item.info.shortname == budItem)
            {
                var bs = BudStrain(item);
                uint bc;
                if (bs != null && iconCrc.TryGetValue("bud:" + bs.Key, out bc) && GetItemIcon(item) != bc) { SetItemIcon(item, bc); RefreshIconLater(item); }
                return;
            }
            if (item?.info == null || item.info.shortname != "clone.hemp") return;
            var homeName = HomeGrown().Name + " Clone";

            // which strain is it? shop clones carry the strain's name; any other clone (cut from a plant) is matched by its
            // genes, so a clone with exactly a strain's genes is that strain, whoever grew it. Everything else is Home Grown.
            var strain = string.IsNullOrEmpty(item.name) ? null : config.Strains.FirstOrDefault(s => s != null && item.name == s.Name + " Clone");
            var unnamed = string.IsNullOrEmpty(item.name) || item.name == homeName;
            if (strain == null && unnamed && config.MatchByGenes && item.instanceData != null)
            {
                var code = item.instanceData.dataInt;
                strain = config.Strains.FirstOrDefault(s => s != null && encodedGenes.ContainsKey(s.Key) && encodedGenes[s.Key] == code);
            }
            if (strain == null && !unnamed) return; // a name from somewhere else: leave it alone

            var wantName = strain != null ? strain.Name + " Clone" : (config.HomeGrownLabel ? homeName : item.name);
            uint crc = 0;
            var hasIcon = iconCrc.TryGetValue(strain != null ? strain.Key : "home", out crc);
            var nameChanged = wantName != item.name;
            if (nameChanged) item.name = wantName;
            if (hasIcon && GetItemIcon(item) != crc)
            {
                SetItemIcon(item, crc);
                RefreshIconLater(item);
            }
            else if (nameChanged) item.MarkDirty();
        }

        // Clones with different pictures (or a strain clone and a plain one) must not merge into one stack,
        // or the stack keeps the old look and the new picture disappears.
        private object CanStackItem(Item item, Item targetItem)
        {
            // different strains' buds never merge
            if (item?.info != null && targetItem?.info != null && item.info.shortname == budItem && targetItem.info.shortname == budItem
                && (item.name != targetItem.name)) return false;
            if (item?.info == null || targetItem?.info == null || item.info.shortname != "clone.hemp" || targetItem.info.shortname != "clone.hemp") return null;
            if (IconMember() == null) return null;
            if (GetItemIcon(item) != GetItemIcon(targetItem) || item.name != targetItem.name) return false;
            return null;
        }

        // Rust's per-item picture (a FileStorage CRC) isn't named the same in every version, so find it once: a uint
        // field or property on Item whose name mentions "image" or "icon". Without one, clones keep Rust's icon.
        private System.Reflection.MemberInfo iconMember;
        private bool iconMemberChecked;

        private System.Reflection.MemberInfo IconMember()
        {
            if (iconMemberChecked) return iconMember;
            iconMemberChecked = true;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var candidates = new List<System.Reflection.MemberInfo>();
            foreach (var f in typeof(Item).GetFields(flags))
                if (f.FieldType == typeof(uint) && (f.Name.IndexOf("image", StringComparison.OrdinalIgnoreCase) >= 0 || f.Name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0)) candidates.Add(f);
            foreach (var p in typeof(Item).GetProperties(flags))
                if (p.PropertyType == typeof(uint) && p.CanWrite && (p.Name.IndexOf("image", StringComparison.OrdinalIgnoreCase) >= 0 || p.Name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0)) candidates.Add(p);
            iconMember = candidates.FirstOrDefault(m => m.Name.IndexOf("image", StringComparison.OrdinalIgnoreCase) >= 0) ?? candidates.FirstOrDefault();
            if (iconMember != null) Puts($"Clone inventory icons use Item.{iconMember.Name}.");
            else
            {
                var names = typeof(Item).GetFields(flags).Select(f => f.FieldType.Name + " " + f.Name)
                    .Concat(typeof(Item).GetProperties(flags).Select(p => p.PropertyType.Name + " " + p.Name)).ToList();
                PrintWarning("This Rust version has no per-item picture field, so clones keep Rust's icon. Item has: " + string.Join(", ", names));
            }
            return iconMember;
        }

        // A player's game draws the item before it has fetched the picture, and only redraws when the item changes.
        // Nudging the item a moment later makes the picture appear without the player moving it.
        private void RefreshIconLater(Item item)
        {
            foreach (var delay in new[] { 0.5f, 1.5f })
                timer.Once(delay, () => { if (item != null && item.parent != null) item.MarkDirty(); });
        }

        private uint GetItemIcon(Item item)
        {
            var m = IconMember();
            if (m == null) return 1; // nothing to set; treat as already done
            var v = m is System.Reflection.FieldInfo ? ((System.Reflection.FieldInfo)m).GetValue(item) : ((System.Reflection.PropertyInfo)m).GetValue(item, null);
            return v is uint ? (uint)v : 0;
        }

        private void SetItemIcon(Item item, uint crc)
        {
            var m = IconMember();
            if (m == null || item == null) return;
            item.skin = 0;   // an old Workshop skin would hide the picture
            if (m is System.Reflection.FieldInfo) ((System.Reflection.FieldInfo)m).SetValue(item, crc);
            else ((System.Reflection.PropertyInfo)m).SetValue(item, crc, null);
            item.MarkDirty();
        }

        // Storing a picture so the game can fetch it. When the game shows a stored PNG it asks for slot
        // (entity, part = the picture's CRC), so the picture is filed under its own CRC (Rust's StoreByCrc), plus a
        // copy in part 0 for older lookups. Arguments are filled by type, because their order differs between Rust
        // versions (this server: Store(NetworkableId, UInt64 part, Type, Byte[])).
        private bool storeReported;

        private uint StorePng(byte[] bytes)
        {
            var methods = typeof(FileStorage).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            Func<string, System.Reflection.MethodInfo> find = name => methods.FirstOrDefault(m => m.Name == name
                && m.GetParameters().Any(p => p.ParameterType == typeof(byte[])) && m.GetParameters().Any(p => p.ParameterType == typeof(FileStorage.Type)));
            var byCrc = find("StoreByCrc");
            var store = find("Store");
            try
            {
                uint crc = 0;
                if (byCrc != null) crc = Convert.ToUInt32(byCrc.Invoke(FileStorage.server, StoreArgs(byCrc, bytes, 0UL)));
                if (store != null)
                {
                    if (crc == 0) crc = Convert.ToUInt32(store.Invoke(FileStorage.server, StoreArgs(store, bytes, Crc32(bytes))));
                    store.Invoke(FileStorage.server, StoreArgs(store, bytes, 0UL));   // second copy in part 0
                }
                if (crc == 0 && !storeReported)
                {
                    storeReported = true;
                    PrintError("Couldn't store icons. FileStorage has: " + string.Join(" | ", methods.Where(m => m.Name.StartsWith("Store")).Select(m => m.ToString())));
                }
                return crc;
            }
            catch (Exception ex)
            {
                if (!storeReported) { storeReported = true; PrintError($"Storing an icon failed: {ex.InnerException?.Message ?? ex.Message}"); }
                return 0;
            }
        }

        private static object[] StoreArgs(System.Reflection.MethodInfo m, byte[] bytes, ulong part)
        {
            var pars = m.GetParameters();
            var args = new object[pars.Length];
            for (var i = 0; i < pars.Length; i++)
            {
                var t = pars[i].ParameterType;
                if (t == typeof(byte[])) args[i] = bytes;
                else if (t == typeof(FileStorage.Type)) args[i] = FileStorage.Type.png;
                else if (t == typeof(NetworkableId)) args[i] = CommunityEntity.ServerInstance.net.ID;
                else if (t == typeof(ulong)) args[i] = part;
                else if (t == typeof(uint)) args[i] = (uint)part;
                else if (pars[i].HasDefaultValue) args[i] = pars[i].DefaultValue;
                else args[i] = t.IsValueType ? Activator.CreateInstance(t) : null;
            }
            return args;
        }

        // Standard CRC-32 (the picture ID this Rust version gives a PNG), used only if there's no StoreByCrc.
        private static uint Crc32(byte[] data)
        {
            uint crc = 0xFFFFFFFF;
            foreach (var b in data)
            {
                crc ^= b;
                for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
            return ~crc;
        }

        private CuiRawImageComponent Raw(string file, string color = "1 1 1 1")
        {
            var raw = new CuiRawImageComponent { Color = color };
            uint crc; if (imgCrc.TryGetValue(file, out crc)) { raw.Png = crc.ToString(); return raw; }   // served by this server
            if (config.UseImageLibrary && ImageLibrary != null)
            {
                var id = ImageLibrary.Call("GetImage", "cc_" + file) as string;
                if (!string.IsNullOrEmpty(id) && id != "0") { raw.Png = id; return raw; }
            }
            raw.Url = ImageUrl(file);
            return raw;
        }

        #endregion

        #region Strains and buds

        private Strain StrainByKey(string key) => config.Strains.FirstOrDefault(s => s.Key == key);

        // ---- Buds ----
        // Buds are an unused item (bleach by default) given the strain's name ("OG Kush Buds") and the plugin's own icon.
        private ItemDefinition budDef;
        private string budItem = "bleach";   // the item buds are made from now (config "auto" picks it at load)
        private bool budPlantable;           // that item could be planted (another crop's clone): planting it is blocked
        // A dropped item looks like its item's world model, drawn by each player's game: a plugin can't change it, only
        // choose the item. "auto" picks one that drops as the same red bag as a hemp clone: first one nobody can craft or
        // place, else another crop's clone (planting buds is then blocked). Nothing found: bleach, as before.
        private string BudPickItem()
        {
            budPlantable = false;
            var want = (config.BudItem ?? "").Trim();
            if (!string.IsNullOrEmpty(want) && want != "auto")
            {
                budPlantable = ItemManager.FindItemDefinition(want)?.GetComponent<ItemModDeployable>() != null;
                return want;
            }
            // the clone has no world model of its own: Rust drops anything like that as its plain red bag
            var bag = BagKey(ItemManager.FindItemDefinition("clone.hemp"));
            var same = ItemManager.itemList.Where(d => d != null && d.shortname != "clone.hemp" && BagKey(d) == bag).OrderBy(d => d.shortname).ToList();
            var free = same.FirstOrDefault(BagHarmless);
            if (free != null) { Puts($"Buds are made from {free.shortname} ({free.displayName?.english}): they drop as the clone's red bag."); return free.shortname; }
            var clone = same.FirstOrDefault(d => d.shortname.StartsWith("clone."));
            if (clone != null) { budPlantable = true; Puts($"Buds are made from {clone.shortname}: they drop as the clone's red bag (planting buds is blocked)."); return clone.shortname; }
            PrintWarning("Buds: no other item drops as the clone's red bag (run cropcircles.bagitems); buds stay bleach.");
            return "bleach";
        }
        // what an item looks like dropped: its world model's path, or "" for none (the plain red bag)
        private static string BagKey(ItemDefinition d) => d?.worldModelPrefab != null && d.worldModelPrefab.isValid ? d.worldModelPrefab.resourcePath : "";
        // an item that does nothing in a player's hands: not placed, held, worn, eaten or crafted, not a seed or a blueprint
        private static bool BagHarmless(ItemDefinition d) => d != null && d.GetComponent<ItemModDeployable>() == null && d.GetComponent<ItemModEntity>() == null
            && d.GetComponent<ItemModWearable>() == null && d.GetComponent<ItemModConsume>() == null && d.GetComponent<ItemModConsumable>() == null
            && (d.Blueprint == null || !d.Blueprint.userCraftable) && !d.shortname.StartsWith("seed.") && !d.shortname.StartsWith("clone.") && !d.shortname.Contains("blueprint")
            && d.category != ItemCategory.Weapon && d.category != ItemCategory.Tool && d.category != ItemCategory.Ammunition && d.category != ItemCategory.Attire;
        // buds made before the switch (another item, the same strain name) become the new item, same amount, same place
        private void BudConvert(Item item)
        {
            if (item?.info == null || budDef == null || item.info.shortname == budItem || string.IsNullOrEmpty(item.name)) return;
            if (item.info.shortname != "bleach" && item.info.shortname != config.BudItem) return;
            if (!config.Strains.Any(x => x != null && BudName(x) == item.name) && BudName(HomeGrown()) != item.name) return;
            var box = item.parent; var slot = item.position; var amount = item.amount; var name = item.name;
            var fresh = ItemManager.CreateByName(budItem, amount); if (fresh == null) return;
            fresh.name = name;
            item.RemoveFromContainer(); item.Remove();
            if (box == null || !fresh.MoveToContainer(box, slot) && !fresh.MoveToContainer(box)) { var owner = box?.playerOwner; if (owner != null) owner.GiveItem(fresh); else fresh.Remove(); }
        }
        private void BudConvertPlayer(BasePlayer p)
        {
            if (p?.inventory == null) return;
            foreach (var box in new[] { p.inventory.containerMain, p.inventory.containerBelt })
                if (box?.itemList != null) foreach (var it in box.itemList.ToList()) BudConvert(it);
        }
        // buds made from another crop's clone can't be planted
        private object CanBuild(Planner planner, Construction prefab, Construction.Target target)
        {
            if (!budPlantable || planner == null) return null;
            var it = planner.GetItem();
            if (BudStrain(it) == null) return null;
            planner.GetOwnerPlayer()?.ChatMessage("Buds can't be planted. Plant a clone or a seed.");
            return false;
        }
        private int budStackBefore;

        private void SetBudStackSize()
        {
            budItem = BudPickItem();
            budDef = ItemManager.FindItemDefinition(budItem);
            if (budDef == null) { PrintWarning($"Buds item '{budItem}' not found; buds are off."); return; }
            budStackBefore = budDef.stackable;
            if (config.BudStackSize > 0) budDef.stackable = config.BudStackSize;
        }

        private string BudName(Strain strain) => config.BudsNameFormat.Replace("{name}", strain.Name);

        private Strain BudStrain(Item item)
        {
            if (item?.info == null || item.info.shortname != budItem || string.IsNullOrEmpty(item.name)) return null;
            var s = config.Strains.FirstOrDefault(x => x != null && BudName(x) == item.name);
            if (s != null) return s;
            return BudName(HomeGrown()) == item.name ? HomeGrown() : null;
        }

        private int BudYield(Strain strain) => strain.Key == "home" ? config.HomeGrownBudYield : Math.Max(0, strain.BudYield);

        // What a dealer pays for this many grams: the biggest deals first (ounces, halves, quarters, eighths, grams),
        // so a big sale earns less per gram, like real street prices. Worked in half grams because an eighth is 3.5 g.
        // Every strain sells at the same prices; Home Grown sells for less on the bigger deals (a bag is a bag).
        private int DealPrice(BudDeal d, Strain strain) =>
            strain.Key == "home" && d.Grams > 1f ? (int)Math.Round(d.Price * (1.0 - (double)(decimal)Mathf.Clamp01(config.HomeGrownSellDiscount)), MidpointRounding.AwayFromZero) : d.Price;

        private int DealValue(int grams, Strain strain)
        {
            var units = grams * 2;
            var value = 0;
            var deals = config.BudDeals.Where(d => d != null && d.Grams > 0 && d.Price > 0).OrderByDescending(d => d.Grams).ToList();
            foreach (var d in deals)
            {
                var du = Mathf.RoundToInt(d.Grams * 2);
                if (du <= 0) continue;
                value += units / du * DealPrice(d, strain);
                units %= du;
            }
            var smallest = deals.LastOrDefault();
            if (smallest != null && units > 0) value += units * DealPrice(smallest, strain) / Mathf.Max(1, Mathf.RoundToInt(smallest.Grams * 2));
            return value;
        }

        private List<Item> BudItems(BasePlayer player) =>
            player.inventory.containerMain.itemList.Concat(player.inventory.containerBelt.itemList).Where(it => BudStrain(it) != null).ToList();

        private Item CreateBudItem(Strain strain, int amount)
        {
            var item = ItemManager.CreateByName(budItem, amount);
            if (item == null) return null;
            item.name = BudName(strain);
            uint crc;
            if (iconCrc.TryGetValue("bud:" + strain.Key, out crc)) { SetItemIcon(item, crc); RefreshIconLater(item); }
            else item.MarkDirty();
            return item;
        }

        // Harvesting a hemp plant gives its strain's real yield in buds (1 bud = 1 g; Home Grown for plain hemp),
        // less from an unhealthy plant.
        private void OnGrowableGathered(GrowableEntity plant, Item item, BasePlayer player)
        {
            if (!pgHarvesting && player != null && pgOf.Count > 0) PgHarvestSoon(plant, player);
            if (!config.HarvestBuds || budDef == null || plant?.net == null || player == null || item?.info == null) return;
            if (!IsHemp(plant) || budIds.Contains(plant.net.ID.Value) || item.info.shortname != "cloth") return;
            string key;
            var strain = data.PlantStrains.TryGetValue(plant.net.ID.Value, out key) ? StrainByKey(key) : null;
            if (strain == null) strain = HomeGrown();
            var health = config.BudsScaleByHealth ? Mathf.Clamp01(plant.healthFraction) : 1f;
            var grams = Mathf.Max(1, Mathf.RoundToInt(BudYield(strain) * health));
            if (config.BudsKeepCloth && config.ClothPerBudGram > 0f)
            {
                item.amount = Mathf.Max(1, Mathf.RoundToInt(grams * config.ClothPerBudGram)); // e.g. 150 g of buds -> 75 cloth
                item.MarkDirty();
            }
            var stack = Mathf.Max(1, config.BudStackSize);
            while (grams > 0)
            {
                var n = Mathf.Min(grams, stack);
                grams -= n;
                var buds = CreateBudItem(strain, n);
                if (buds != null && !player.inventory.GiveItem(buds)) buds.Drop(player.GetDropPosition(), player.GetDropVelocity());
            }
            if (!config.BudsKeepCloth)
            {
                var clothId = item.info.itemid; var clothAmount = item.amount;
                NextTick(() => { if (player != null && player.inventory != null) player.inventory.Take(null, clothId, clothAmount); });
            }
        }

        // Grams held and what Sell all would pay: each strain sold as its own deals, less the Sell all discount.
        private void CountBuds(BasePlayer player, out int grams, out int value)
        {
            grams = 0; var full = 0;
            foreach (var grp in BudItems(player).GroupBy(it => BudStrain(it).Key))
            {
                var g = grp.Sum(it => it.amount);
                grams += g; full += DealValue(g, BudStrain(grp.First()));
            }
            value = Mathf.FloorToInt(full * (1f - Mathf.Clamp01(config.SellAllDiscount)));
        }

        // cropcircles.shop.sellbuds        -> sell everything (biggest deals first)
        // cropcircles.shop.sellbuds <grams> -> sell one deal of that size (any strain), e.g. 1 g at the full gram price
        [ConsoleCommand("cropcircles.shop.sellbuds")]
        private void CmdSellBuds(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null) return;
            if (config.LaptopEnabled && config.SellOnlyAtLaptop && !AtLaptop(player))
            {
                var away = LaptopOpen(player);
                CloseLaptop(player);
                player.ChatMessage(away ? "Sit at the dealer PC to sell." : "Buds can only be sold at a <color=#9BE33A>dealer PC</color>.");
                return;
            }
            float last;
            if (sellCooldown.TryGetValue(player.userID, out last))
            {
                var wait = config.SellCooldown - (Time.realtimeSinceStartup - last);
                if (wait > 0f) { SellNote(player, $"<color=#FF8A8A>Dealer's busy</color> · sell again in {Mathf.CeilToInt(wait)}s"); return; }
            }

            var items = BudItems(player);
            var have = items.Sum(it => it.amount);
            if (have == 0) { SellNote(player, "<color=#FF8A8A>No buds to sell</color> · harvest first"); return; }

            int sold, total;
            var want = arg.GetInt(0, 0);
            if (want <= 0)
            {
                int g; CountBuds(player, out g, out total);
                sold = have;
                foreach (var it in items) { it.RemoveFromContainer(); it.Remove(); }
            }
            else
            {
                var deal = config.BudDeals.FirstOrDefault(d => d != null && Mathf.Approximately(d.Grams, want));
                if (deal == null) return;
                // one deal is one strain: the strain you hold the most of
                var pick = items.GroupBy(it => BudStrain(it).Key).Select(grp => new { Strain = BudStrain(grp.First()), Items = grp.ToList(), Grams = grp.Sum(it => it.amount) })
                    .Where(x => x.Grams >= want).OrderByDescending(x => x.Grams).FirstOrDefault();
                if (pick == null) { SellNote(player, $"<color=#FF8A8A>Need {want} g of one strain</color>"); return; }
                var left = want;
                foreach (var it in pick.Items.OrderBy(it => it.amount))
                {
                    if (left <= 0) break;
                    var take = Mathf.Min(left, it.amount);
                    left -= take;
                    if (take >= it.amount) { it.RemoveFromContainer(); it.Remove(); }
                    else { it.amount -= take; it.MarkDirty(); }
                }
                sold = want; total = DealPrice(deal, pick.Strain);
            }
            sellCooldown[player.userID] = Time.realtimeSinceStartup;
            if (total > 0) Refund(player, total);
            SellNote(player, $"Sold <color=#9BE33A>{sold} g</color> for {total} {CurrencyName()}");
            LogToFile("purchases", $"{DateTime.UtcNow:u} {player.displayName} ({player.UserIDString}) sold {sold} g of buds for {total} {CurrencyName()}", this);
            NextTick(() => { RedrawBalance(player); RedrawSell(player); StartSellCountdown(player); });
        }

        // A pack costs 10 scrap per gram the strain yields per plant (OG Kush 115 g -> 1150), unless set to 0.
        // Price per clone follows the strain's yield: the best-yielding strain costs ClonePriceTop a clone, the rest pay the
        // same per gram of yield, rounded to whole scrap a clone. A pack is that x the pack size.
        private int PackPrice(Strain strain)
        {
            if (config.ClonePriceTop <= 0f) return strain.Price;
            var top = config.Strains.Where(st => st != null).Select(st => BudYield(st)).DefaultIfEmpty(1).Max();
            var perClone = Mathf.RoundToInt(config.ClonePriceTop * BudYield(strain) / Mathf.Max(1, top));
            return perClone * Math.Max(1, config.PackSize);
        }

        private int FreeSlots(BasePlayer player) =>
            (player.inventory.containerMain.capacity - player.inventory.containerMain.itemList.Count) +
            (player.inventory.containerBelt.capacity - player.inventory.containerBelt.itemList.Count);

        // Gives clones in as many stacks as the clone item allows. Returns false (giving nothing) if there isn't room.
        private bool GiveClones(BasePlayer player, Strain strain, int amount)
        {
            var def = ItemManager.FindItemDefinition("clone.hemp");
            var stack = Mathf.Max(1, def != null ? def.stackable : amount);
            if (FreeSlots(player) < (amount + stack - 1) / stack) return false;
            while (amount > 0)
            {
                var n = Mathf.Min(amount, stack);
                amount -= n;
                var item = CreateCloneItem(strain, n);
                if (item == null) return false;
                if (!player.inventory.GiveItem(item)) item.Drop(player.GetDropPosition(), player.GetDropVelocity());
            }
            return true;
        }

        private Item CreateCloneItem(Strain strain, int amount)
        {
            uint icon = 0;
            var hasIcon = iconCrc.TryGetValue(strain.Key, out icon);
            var item = ItemManager.CreateByName("clone.hemp", amount);
            if (item == null) return null;
            if (hasIcon)
            {
                SetItemIcon(item, icon);
                RefreshIconLater(item);
            }
            item.name = strain.Name + " Clone";
            item.instanceData = new ProtoBuf.Item.InstanceData { ShouldPool = false, dataInt = encodedGenes[strain.Key] };
            item.MarkDirty();
            return item;
        }

        private void OnEntityBuilt(Planner planner, GameObject go)
        {
            var planter = go?.ToBaseEntity() as PlanterBox;
            if (planter != null) { var kind = PgKindOf(planter); if (kind != null) { PgReplace(planter, kind); return; } }
            var plant = go?.ToBaseEntity() as GrowableEntity;

            if (plant == null || plant.net == null) return;

            Strain strain = null;
            var item = planner?.GetItem();
            if (item != null && !string.IsNullOrEmpty(item.name))
                strain = config.Strains.FirstOrDefault(s => item.name == s.Name + " Clone");

            if (strain == null && config.MatchByGenes && plant.Genes != null)
            {
                var code = GrowableGeneEncoding.EncodeGenesToInt(plant.Genes);
                strain = config.Strains.FirstOrDefault(s => encodedGenes[s.Key] == code);
            }
            if (strain == null) return;

            data.PlantStrains[plant.net.ID.Value] = strain.Key;
            strainPlants[plant.net.ID.Value] = plant;
            var planted = strain;
            NextTick(() => { if (plant != null && !plant.IsDestroyed) ApplyGenes(plant, planted); });
        }

        private object OnGrowableStateChange(GrowableEntity growable, PlantProperties.State state)
        {
            if (growable == null || growable.net == null || bypassStateHook) return null;
            var id = growable.net.ID.Value;

            if (budIds.Contains(id)) return false; // bud bushes stay ripe forever
            if (config.FreezeTestPlants && testPlants.Contains(id)) return false;

            if (data.PlantStrains.ContainsKey(id))
                NextTick(() => { if (growable != null && !growable.IsDestroyed) UpdateBuds(growable); });
            return null;
        }

        private bool ShouldShowBuds(GrowableEntity plant)
        {
            return config.BudsEnabled && config.BudStages.Any(s => string.Equals(s, plant.State.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        private StageTop StageTopFor(PlantProperties.State state)
        {
            if (state == PlantProperties.State.Mature) return config.MatureTop;
            if (state == PlantProperties.State.Fruiting) return config.FruitingTop;
            return null;
        }

        private int BushCount => buds.Count + topBuds.Count + dryOverlays.Count;

        private void UpdateBuds(GrowableEntity plant)
        {
            if (plant == null || plant.net == null) return;
            var id = plant.net.ID.Value;
            string key;
            if (!data.PlantStrains.TryGetValue(id, out key)) return;
            var strain = StrainByKey(key);

            // Dry look: a decorative hemp frozen at Dying, tucked inside the real plant (which keeps growing normally).
            if (strain != null && strain.DryPlant && hempPrefab != null && plant.State != PlantProperties.State.Seed && plant.State != PlantProperties.State.Dying)
                UpdateDryOverlay(id, plant, strain);
            else KillBush(dryOverlays, id);

            var full = strain != null && ShouldShowBuds(plant);
            var stageTop = StageTopFor(plant.State);
            var topOnly = strain != null && !full && config.BudsEnabled && config.TopBudEnabled
                          && ((config.TopOnlyStages != null && config.TopOnlyStages.Any(x => string.Equals(x, plant.State.ToString(), StringComparison.OrdinalIgnoreCase)))
                              || (plant.State == PlantProperties.State.Fruiting && stageTop != null && stageTop.Show));
            if (!full && !topOnly)
            {
                KillBush(buds, id);
                KillBush(topBuds, id);
                return;
            }

            string prefab;
            if (!berryPrefabs.TryGetValue(strain.BudColour.ToLowerInvariant(), out prefab)) return;

            var mainStage = PlantProperties.State.Ripe;
            if (full) EnsureBush(buds, id, plant, prefab, config.BudOffset, config.BudFlip, mainStage, config.BudYaw, strain);
            else KillBush(buds, id);

            if (config.TopBudEnabled)
            {
                var useStage = stageTop != null && stageTop.Show;
                var src = useStage ? stageTop.Offset : config.TopBudOffset;
                var stageName = useStage ? stageTop.Size : config.TopBudStage;
                PlantProperties.State topStage;
                if (!Enum.TryParse(stageName, true, out topStage)) topStage = PlantProperties.State.Fruiting;
                var topOffset = config.TopFollowsMain
                    ? new[] { config.BudOffset[0] + src[0], src[1], config.BudOffset[2] + src[2] }
                    : src;
                var topYaw = (config.TopFollowsMain ? config.BudYaw : 0f) + (useStage ? stageTop.Turn : config.TopBudYaw);
                EnsureBush(topBuds, id, plant, prefab, topOffset, useStage ? stageTop.Flip : config.TopBudFlip, topStage, topYaw, strain);
            }
            else KillBush(topBuds, id);
        }

        private void EnsureBush(Dictionary<ulong, GrowableEntity> map, ulong plantId, GrowableEntity plant, string prefab, float[] offset, bool flip, PlantProperties.State stage, float yaw, Strain strain)
        {
            GrowableEntity existing;
            if (map.TryGetValue(plantId, out existing) && existing != null && !existing.IsDestroyed)
            {
                // already there: just move/turn/resize it to the settings for the plant's current stage
                existing.transform.localPosition = new Vector3(offset[0], offset[1], offset[2]);
                existing.transform.localRotation = Quaternion.Euler(flip ? 180f : 0f, yaw, 0f);
                if (existing.State != stage)
                {
                    bypassStateHook = true;
                    try { existing.ChangeState(stage, false); }
                    finally { bypassStateHook = false; }
                }
                existing.SendNetworkUpdate();
                return;
            }
            if (BushCount >= config.MaxBuds) return;

            var bush = GameManager.server.CreateEntity(prefab, plant.transform.position) as GrowableEntity;
            if (bush == null) return;
            bush.enableSaving = false;
            bush.SetParent(plant, false, false);
            bush.transform.localPosition = new Vector3(offset[0], offset[1], offset[2]);
            bush.transform.localRotation = Quaternion.Euler(flip ? 180f : 0f, yaw, 0f);
            bush.Spawn();

            budIds.Add(bush.net.ID.Value);
            map[plantId] = bush;
            // If a player's crosshair lands on the bush, Rust shows its plant panel: give it the strain's genes so that panel is right.
            SetGenes(bush.Genes, strain.Genes);

            bypassStateHook = true;
            try { bush.ChangeState(stage, false); }
            finally { bypassStateHook = false; }
            bush.SendNetworkUpdate();
        }

        // Rust has one full-size Dying model, so the dry plant is sunk into the soil per stage to match the real plant's size.
        private void UpdateDryOverlay(ulong plantId, GrowableEntity plant, Strain strain)
        {
            DryStage st;
            if (config.DryStages == null || !config.DryStages.TryGetValue(plant.State.ToString(), out st) || st == null || !st.Show)
            {
                KillBush(dryOverlays, plantId);
                return;
            }
            EnsureBush(dryOverlays, plantId, plant, hempPrefab, st.Offset, false, PlantProperties.State.Dying, st.Turn, strain);
        }

        private void KillBush(Dictionary<ulong, GrowableEntity> map, ulong plantId)
        {
            GrowableEntity bush;
            if (!map.TryGetValue(plantId, out bush)) return;
            map.Remove(plantId);
            if (bush == null) return;
            if (bush.net != null) budIds.Remove(bush.net.ID.Value);
            if (!bush.IsDestroyed) bush.Kill();
        }

        private void RemoveBuds(ulong plantId)
        {
            KillBush(buds, plantId);
            KillBush(topBuds, plantId);
            KillBush(dryOverlays, plantId);
        }

        private void RebuildAllBuds()
        {
            foreach (var id in buds.Keys.Concat(topBuds.Keys).Concat(dryOverlays.Keys).Distinct().ToList()) RemoveBuds(id);
            var alive = new HashSet<ulong>();
            foreach (var plant in BaseNetworkable.serverEntities.OfType<GrowableEntity>().ToList())
            {
                if (plant == null || plant.net == null || budIds.Contains(plant.net.ID.Value)) continue;
                if (!data.PlantStrains.ContainsKey(plant.net.ID.Value)) continue;
                alive.Add(plant.net.ID.Value);
                strainPlants[plant.net.ID.Value] = plant;
                UpdateBuds(plant);
            }
            foreach (var stale in data.PlantStrains.Keys.Where(k => !alive.Contains(k)).ToList()) data.PlantStrains.Remove(stale);
        }

        // Bud bushes are decoration only: no picking, cloning, removing or damage.
        // The buds (berry bushes) and the dry overlay (a dead hemp model) sit on the real plant. Rust's own prompts for them
        // can't be hidden, so anything a player does to one is done to the hemp plant underneath instead (if it can be).
        private GrowableEntity BushOwner(GrowableEntity bush) => bush?.net != null && budIds.Contains(bush.net.ID.Value) ? bush.GetParentEntity() as GrowableEntity : null;
        private object OnGrowableGather(GrowableEntity plant, BasePlayer player)
        {
            if (plant?.net == null) return null;
            if (budIds.Contains(plant.net.ID.Value))
            {
                var real = BushOwner(plant);
                if (real != null && player != null && real.State == PlantProperties.State.Ripe) NextTick(() => PgPick(real, player));
                return false;
            }
            if (!pgHarvesting && player != null && pgOf.Count > 0) PgHarvestSoon(plant, player);   // a pot grid: crop the lot
            return null;
        }

        private object CanTakeCutting(BasePlayer player, GrowableEntity plant)
        {
            if (plant?.net != null && budIds.Contains(plant.net.ID.Value))
            {
                var real = BushOwner(plant);
                if (real != null && player != null) NextTick(() => BushCall(real, "TakeClones", player));
                return false;
            }
            if (!pgCloning && player != null && pgOf.Count > 0) PgCloneSoon(plant, player);   // a pot grid: clone the lot
            return null;
        }

        private object OnRemoveDying(GrowableEntity plant, BasePlayer player)
        {
            if (plant?.net != null && budIds.Contains(plant.net.ID.Value))
            {
                var real = BushOwner(plant);
                if (real != null && player != null && real.State == PlantProperties.State.Dying) NextTick(() => BushCall(real, "RemoveDying", player));
                return false;
            }
            return null;
        }
        // calls one of Rust's GrowableEntity actions by name (its exact parameters vary between versions): the player first,
        // defaults for the rest
        private void BushCall(GrowableEntity g, string name, BasePlayer player)
        {
            if (g == null || g.IsDestroyed || player == null) return;
            var m = typeof(GrowableEntity).GetMethods(AuFlags).FirstOrDefault(x => x.Name == name && x.GetParameters().Length >= 1 && x.GetParameters()[0].ParameterType == typeof(BasePlayer));
            if (m == null) return;
            var args = new object[m.GetParameters().Length]; args[0] = player;
            for (var k = 1; k < args.Length; k++) { var pt = m.GetParameters()[k]; args[k] = pt.HasDefaultValue ? pt.DefaultValue : (pt.ParameterType.IsValueType ? Activator.CreateInstance(pt.ParameterType) : null); }
            try { m.Invoke(g, args); } catch (Exception ex) { PrintWarning($"Couldn't {name} the plant: " + (ex.InnerException ?? ex).Message); }
        }
        private void PgPick(GrowableEntity g, BasePlayer player) => BushCall(g, "PickFruit", player);

        private object OnEntityTakeDamage(BaseCombatEntity entity, HitInfo info)
        {
            if (entity?.net != null && budIds.Contains(entity.net.ID.Value)) return true;
            RpScale(entity, info);   // raid protection: players do a fifth of the damage to a protected base
            return null;
        }

        private void OnEntityKill(BaseNetworkable entity)
        {
            if (entity?.net != null && pgOf.Count > 0) PgForget(entity.net.ID.Value);
            var killedTc = entity as BuildingPrivlidge;   // a cupboard went: its upgrade stops
            if (killedTc != null) { AuJob j; if (auJobs.TryGetValue(AuId(killedTc), out j)) AuEndJob(j, null); return; }
            if (entity?.net == null || !(entity is GrowableEntity)) return;
            allPlants.Remove((GrowableEntity)entity);
            var id = entity.net.ID.Value;
            if (budIds.Remove(id))
            {
                foreach (var pair in buds.Where(p => p.Value == entity).ToList()) buds.Remove(pair.Key);
                foreach (var pair in topBuds.Where(p => p.Value == entity).ToList()) topBuds.Remove(pair.Key);
                foreach (var pair in dryOverlays.Where(p => p.Value == entity).ToList()) dryOverlays.Remove(pair.Key);
                return;
            }
            testPlants.Remove(id);
            strainPlants.Remove(id);
            if (data.PlantStrains.Remove(id)) RemoveBuds(id);
        }

        #endregion

        #region Look-at strain name

        private void StartLabelTimer()
        {
            aimTimer?.Destroy();
            aimTimer = timer.Every(0.05f, UpdateAimLabels); // 20 checks a second, so the label keeps pace with Rust's panel
        }

        // Shows the strain name in the UI while a player's crosshair is on a strain plant (or its buds).
        private void UpdateAimLabels()
        {
            foreach (var player in BasePlayer.activePlayerList)
            {
                if (player == null || !player.IsConnected) continue;
                ulong showing;
                aimShowing.TryGetValue(player.userID, out showing);

                ulong target = 0;
                Strain strain = null;
                GrowableEntity plant = null;
                if (config.AimLabel && (strainPlants.Count > 0 || config.HomeGrownLabel) && !player.IsSleeping() && !player.IsDead() && !HeldHidesLabel(player)
                    && !openTab.ContainsKey(player.userID) && !LaptopOpen(player))   // hidden while the info panel or the dealer PC is open
                {
                    plant = PlantUnderCrosshair(player, showing);
                    string key;
                    if (plant?.net != null && data.PlantStrains.TryGetValue(plant.net.ID.Value, out key))
                    {
                        strain = StrainByKey(key);
                        if (strain != null) target = plant.net.ID.Value;
                    }
                    else if (plant?.net != null && config.HomeGrownLabel && IsHemp(plant))
                    {
                        strain = HomeGrown();
                        target = plant.net.ID.Value;
                    }
                }

                if (target == 0 && showing != 0)
                {
                    int misses;
                    aimMisses.TryGetValue(player.userID, out misses);
                    // Rust's panel starts fading the moment the crosshair leaves the plant, so hide on the first miss
                    // (the hit box already gives the labelled plant a little extra edge, which stops flicker)
                    if (++misses < 1) { aimMisses[player.userID] = misses; continue; }
                }
                aimMisses.Remove(player.userID);
                if (target == showing) continue;
                DestroyAimLabel(player);
                if (target == 0) { aimShowing.Remove(player.userID); continue; }
                aimShowing[player.userID] = target;
                DrawAimLabel(player, strain, plant);
            }
        }

        // Rust hides its plant panel while a weapon or tool is out (axe, gun...), so the label follows the same rule.
        private bool HeldHidesLabel(BasePlayer player)
        {
            var item = player.GetActiveItem();
            if (item == null) return false;
            var name = item.info.shortname;
            if (config.AimShowItems != null && config.AimShowItems.Contains(name)) return false;
            if (config.AimHideItems != null && config.AimHideItems.Contains(name)) return true;
            var held = player.GetHeldEntity();
            if (held == null) return false;
            if (config.AimHideThrown && held is ThrownWeapon) return true;
            if (config.AimHideGuns && held is BaseProjectile) return true;
            if (config.AimHideMelee && held is BaseMelee) return true;
            return false;
        }

        private static bool IsHemp(GrowableEntity plant) =>
            plant != null && plant.ShortPrefabName != null && plant.ShortPrefabName.StartsWith("hemp", StringComparison.OrdinalIgnoreCase);

        // Ordinary hemp (not bought from the shop) gets a plain label: no strain, green, no buds.
        private Strain homeGrown;
        private Strain HomeGrown()
        {
            if (homeGrown == null || homeGrown.Name != config.HomeGrownName || homeGrown.Image != config.HomeGrownImage)
                homeGrown = new Strain { Key = "home", Name = config.HomeGrownName, Type = "", Genes = "", BudColour = "green", Image = config.HomeGrownImage };
            return homeGrown;
        }

        // Mirrors Rust's own targeting as closely as a server can: a ray that also hits trigger colliders (how plants are
        // targeted for interaction), skipping the player and other triggers, stopping at the first solid thing in the way.
        private static readonly int PreventBuildingLayer = LayerMask.NameToLayer("Prevent Building");

        // True for the player and anything hanging off them (held item, its world model, attachments). Some held items
        // have solid hit shapes on the server right in front of the eyes, so without this they blocked the crosshair line.
        private static bool OwnedBy(BaseEntity ent, BasePlayer player)
        {
            for (var e = ent; e != null; e = e.GetParentEntity())
                if (e == player) return true;
            var held = ent as HeldEntity;
            return held != null && held.GetOwnerPlayer() == player;
        }

        private GrowableEntity PlantUnderCrosshair(BasePlayer player, ulong showing = 0)
        {
            var ray = player.eyes.HeadRay();
            var hits = Physics.RaycastAll(ray, config.AimRange, ~0, QueryTriggerInteraction.Collide);
            var blockedAt = float.MaxValue;
            var blockedPoint = Vector3.zero;
            BaseEntity blockedBy = null;
            if (hits.Length > 0)
            {
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var hit in hits)
                {
                    var ent = hit.GetEntity();
                    if (OwnedBy(ent, player)) continue; // the player, the item in their hand, anything attached to them
                    var g = ent as GrowableEntity;
                    if (g != null)
                    {
                        if (g.net != null && budIds.Contains(g.net.ID.Value)) g = g.GetParentEntity() as GrowableEntity;
                        if (g != null) return g;
                        continue;
                    }
                    if (hit.collider != null && hit.collider.isTrigger) continue;
                    // the big invisible "no building" box round planters and deployables: Rust's crosshair ignores it
                    if (hit.collider != null && hit.collider.gameObject.layer == PreventBuildingLayer) continue;
                    blockedAt = hit.distance; // something solid (wall, planter rim, ground) is in the way
                    blockedPoint = hit.point;
                    blockedBy = ent;
                    break;
                }
            }
            // Plants' hit shapes exist only in the player's game, so the server checks against the plant's real size instead.
            // Like Rust's own prompt: the plant counts only if the crosshair line reaches it before the soil, planter
            // or anything else solid. Otherwise Rust shows PICKUP / OPEN and keeps its plant panel shut.
            float at;
            var p = PlantInView(player, showing, out at);
            if (p == null) return null;
            if (at > blockedAt + 0.05f) return null; // something solid before the front of the hit box
            return p;
        }

        // Rust's own plant hit box, measured in game (crosshair recordings lined up with when Rust's plant panel opens):
        // a rounded column round the stem that grows with the plant. Plants have no hit shape on the server, so the
        // plugin checks against these sizes. Width = distance from the stem; top = height of the column; reach = how far
        // from the player's eyes its front edge can be.
        private static void PlantHitBox(GrowableEntity plant, out float width, out float top, out float reach)
        {
            switch (plant.State)
            {
                case PlantProperties.State.Seed: width = 0.45f; top = 0.35f; reach = 2.0f; return;      // measured
                case PlantProperties.State.Seedling: width = 0.5f; top = 0.55f; reach = 1.95f; return;  // between seed and grown
                case PlantProperties.State.Sapling: width = 0.57f; top = 0.9f; reach = 1.9f; return;    // between seed and grown
                default: width = 0.64f; top = 1.3f; reach = 1.8f; return;                                // measured (fruiting, ripe)
            }
        }

        private GrowableEntity PlantInView(BasePlayer player, ulong showing, out float at)
        {
            at = float.MaxValue;
            var origin = player.eyes.position;
            var dir = player.eyes.HeadForward().normalized;
            var maxDist = config.AimRange + 1f;
            GrowableEntity best = null;
            var bestGap = float.MaxValue;

            var candidates = new List<GrowableEntity>(strainPlants.Values);
            if (config.HomeGrownLabel)
            {
                foreach (var g in PlantsNear(origin, maxDist))
                    if (g?.net != null && IsHemp(g) && !budIds.Contains(g.net.ID.Value) && !strainPlants.ContainsKey(g.net.ID.Value)) candidates.Add(g);
            }
            foreach (var plant in candidates)
            {
                if (plant == null || plant.IsDestroyed) continue;
                var a = plant.transform.position;
                if ((a - origin).sqrMagnitude > maxDist * maxDist) continue;

                float width, top, reach;
                PlantHitBox(plant, out width, out top, out reach);
                // closest approach between the view ray and the stem, from the base up to the top of the hit box
                var b = a + Vector3.up * top;
                var seg = b - a;
                var w0 = origin - a;
                float bb = Vector3.Dot(dir, seg), cc = Vector3.Dot(seg, seg), dd = Vector3.Dot(dir, w0), ee = Vector3.Dot(seg, w0);
                var denom = cc - bb * bb; // dir is unit length
                float t, u;
                if (denom < 1e-5f) { t = 0f; u = Mathf.Clamp01(ee / cc); }
                else
                {
                    u = Mathf.Clamp01((ee - bb * dd) / denom);
                    t = Vector3.Dot(a + seg * u - origin, dir);
                }
                if (t < 0.2f) continue;
                var gap = Vector3.Distance(origin + dir * t, a + seg * u);
                // inside the hit box (a little extra for the plant already labelled, so it doesn't flicker at the edge)
                var slack = width + (plant.net != null && plant.net.ID.Value == showing ? 0.03f : 0f);
                if (gap > slack) continue;
                // where the crosshair line enters the hit box, which must be within Rust's reach
                var front = t - Mathf.Sqrt(Mathf.Max(width * width - gap * gap, 0f));
                if (front > reach + (plant.net != null && plant.net.ID.Value == showing ? 0.05f : 0f)) continue;
                if (gap >= bestGap) continue;
                bestGap = gap;
                best = plant;
                at = front;
            }
            return best;
        }

        private const float AimFade = 0.15f; // same fade time as Rust's own plant panel (measured from video)
        private readonly Dictionary<ulong, int> aimParts = new Dictionary<ulong, int>();

        private readonly Dictionary<ulong, string> aimRoot = new Dictionary<ulong, string>();
        private int aimSeq;

        // Fades the label's parts out, then removes their (transparent) container once the fade is done.
        private void DestroyAimLabel(BasePlayer player, bool instant = false)
        {
            string root;
            if (!aimRoot.TryGetValue(player.userID, out root)) return;
            aimRoot.Remove(player.userID);
            int parts;
            if (aimParts.TryGetValue(player.userID, out parts) && !instant)
                for (var i = parts - 1; i >= 0; i--) CuiHelper.DestroyUi(player, $"{root}.{i}");
            aimParts.Remove(player.userID);
            if (instant) { CuiHelper.DestroyUi(player, root); return; }
            timer.Once(AimFade + 0.05f, () => { if (player != null && player.IsConnected) CuiHelper.DestroyUi(player, root); });
        }

        private void DrawAimLabel(BasePlayer player, Strain strain, GrowableEntity plant)
        {
            string hex;
            if (!BudSwatch.TryGetValue(strain.BudColour.ToLowerInvariant(), out hex)) hex = "#FFFFFF";
            if (strain.BudColour.Equals("black", StringComparison.OrdinalIgnoreCase)) hex = "#8A5FB5";
            var text = config.AimFormat.Replace("{NAME}", strain.Name.ToUpperInvariant()).Replace("{name}", strain.Name).Replace("{genes}", strain.Genes).Replace("{stage}", plant.State.ToString());

            float w = config.AimSize[0], h = config.AimSize[1], x = config.AimPos[0], y = config.AimPos[1];
            var root = $"{AimUi}.{++aimSeq}";
            aimRoot[player.userID] = root;
            var c = new CuiElementContainer();
            c.Add(new CuiPanel
            {
                Image = { Color = "0 0 0 0" },
                RectTransform = { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = $"{F(x - w / 2)} {F(y - h / 2)}", OffsetMax = $"{F(x + w / 2)} {F(y + h / 2)}" }
            }, string.IsNullOrEmpty(config.AimLayer) ? "Hud" : config.AimLayer, root);   // under Rust's menus and the hold-E wheel
            if (config.AimSolid)
                c.Add(new CuiPanel
                {
                    Image = { Color = config.AimSolidColour },
                    RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1" }
                }, root);
            if (!config.AimSolid) Img(c, root, "balance.png", 0, 0, w, h, h);

            // Icon cell, like Rust's own: a slightly lighter square on the left holding the strain's clone picture.
            var cell = h * (40f / 39f);
            if (config.AimSolid)
                c.Add(new CuiPanel
                {
                    Image = { Color = config.AimCellColour },
                    RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = "0 0", OffsetMax = $"{F(cell)} {F(h)}" }
                }, root);
            var pad = h * 0.12f;
            uint iconId;
            if (iconCrc.TryGetValue(strain.Key, out iconId) && iconId != 0)
                c.Add(new CuiElement { Parent = root, Name = CuiHelper.GetGuid(), Components = { new CuiRawImageComponent { Png = iconId.ToString() }, Rect(pad, pad, cell - pad * 2, h - pad * 2, h) } });
            else
                Img(c, root, strain.Image, pad, pad, cell - pad * 2, h - pad * 2, h);
            var textX = cell + h * 0.22f;
            Txt(c, root, text, (int)Mathf.Clamp(h * 0.3f, 9f, 16f), FontBold, TextAnchor.MiddleLeft, config.AimTextColour, textX, 0, w - textX - 6, h, h);
            // Match Rust's plant panel: ~0.2 s fade in and out. Each part is named so it can fade out on its own.
            var n = 0;
            foreach (var el in c)
            {
                if (el.Name != root) el.Name = $"{root}.{n++}";
                el.FadeOut = AimFade;
                foreach (var comp in el.Components)
                {
                    var img = comp as CuiImageComponent; if (img != null) img.FadeIn = AimFade;
                    var raw = comp as CuiRawImageComponent; if (raw != null) raw.FadeIn = AimFade;
                    var txt = comp as CuiTextComponent; if (txt != null) txt.FadeIn = AimFade;
                }
            }
            aimParts[player.userID] = n;
            CuiHelper.AddUi(player, c);
        }

        #endregion

        #region Shop

        private string CurrencyName()
        {
            switch (config.Currency.ToLowerInvariant())
            {
                case "economics": return "coins";
                case "serverrewards": return "RP";
                default: return "scrap";
            }
        }

        private int GetBalance(BasePlayer player)
        {
            switch (config.Currency.ToLowerInvariant())
            {
                case "economics":
                    return Economics == null ? 0 : (int)Convert.ToDouble(Economics.Call("Balance", (ulong)player.userID));
                case "serverrewards":
                    var points = ServerRewards?.Call("CheckPoints", (ulong)player.userID);
                    return points is int ? (int)points : 0;
                default:
                    var def = ItemManager.FindItemDefinition(config.ScrapItem);
                    return def == null ? 0 : player.inventory.GetAmount(def.itemid);
            }
        }

        private bool TakeBalance(BasePlayer player, int amount)
        {
            switch (config.Currency.ToLowerInvariant())
            {
                case "economics":
                {
                    var r = Economics?.Call("Withdraw", (ulong)player.userID, (double)amount);
                    return r is bool && (bool)r;
                }
                case "serverrewards":
                {
                    var r = ServerRewards?.Call("TakePoints", (ulong)player.userID, amount);
                    return r is bool ? (bool)r : r != null;
                }
                default:
                    var def = ItemManager.FindItemDefinition(config.ScrapItem);
                    if (def == null || player.inventory.GetAmount(def.itemid) < amount) return false;
                    player.inventory.Take(null, def.itemid, amount);
                    return true;
            }
        }

        private void Refund(BasePlayer player, int amount)
        {
            switch (config.Currency.ToLowerInvariant())
            {
                case "economics": Economics?.Call("Deposit", (ulong)player.userID, (double)amount); break;
                case "serverrewards": ServerRewards?.Call("AddPoints", (ulong)player.userID, amount); break;
                default:
                    var refund = ItemManager.CreateByName(config.ScrapItem, amount);
                    if (refund != null) player.GiveItem(refund);
                    break;
            }
        }

        [ConsoleCommand("cropcircles.shop.buy")]
        private void CmdBuy(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null) return;
            var strain = StrainByKey(arg.GetString(0));
            if (strain == null) return;

            float last;
            if (buyCooldown.TryGetValue(player.userID, out last) && Time.realtimeSinceStartup - last < config.BuyCooldown) return;
            buyCooldown[player.userID] = Time.realtimeSinceStartup;

            var price = PackPrice(strain);
            if (GetBalance(player) < price)
            {
                ShopNote(player, $"<color=#FF8A8A>Not enough {CurrencyName()}</color> for {strain.Name} ({price})");
                return;
            }

            var def = ItemManager.FindItemDefinition("clone.hemp");
            var stacks = def != null && def.stackable > 0 ? (config.PackSize + def.stackable - 1) / def.stackable : 1;
            if (FreeSlots(player) < stacks)
            {
                ShopNote(player, $"<color=#FF8A8A>No room</color> · needs {stacks} free slots · nothing charged");
                return;
            }
            if (!TakeBalance(player, price))
            {
                ShopNote(player, "<color=#FF8A8A>Payment failed</color> · nothing charged");
                return;
            }
            if (!GiveClones(player, strain, config.PackSize))
            {
                Refund(player, price);
                ShopNote(player, "<color=#FF8A8A>Couldn't give the clones</color> · refunded");
                return;
            }

            ShopNote(player, $"Bought <color=#9BE33A>{config.PackSize}x {strain.Name} Clone</color> for {price} {CurrencyName()}");
            LogToFile("purchases", $"{DateTime.UtcNow:u} {player.displayName} ({player.UserIDString}) bought {config.PackSize}x {strain.Name} for {price} {CurrencyName()}", this);
            RedrawBalance(player);
        }

        #endregion

        #region CUI helpers

        private static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        private static CuiRectTransformComponent Rect(float x, float y, float w, float h, float parentH) =>
            new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"{F(x)} {F(parentH - y - h)}", OffsetMax = $"{F(x + w)} {F(parentH - y)}" };

        private void Img(CuiElementContainer c, string parent, string file, float x, float y, float w, float h, float ph, string color = "1 1 1 1")
        {
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { Raw(file, color), Rect(x, y, w, h, ph) } });
        }

        private void Txt(CuiElementContainer c, string parent, string text, int size, string font, TextAnchor align, string color,
            float x, float y, float w, float h, float ph, string name = null)
        {
            c.Add(new CuiElement
            {
                Parent = parent, Name = name ?? CuiHelper.GetGuid(),
                Components = { new CuiTextComponent { Text = text, FontSize = size, Font = font, Align = align, Color = color }, Rect(x, y, w, h, ph) }
            });
        }

        private void Btn(CuiElementContainer c, string parent, string command, float x, float y, float w, float h, float ph,
            string label = "", string bg = "0 0 0 0", int size = 12, string textColor = ColText)
        {
            c.Add(new CuiButton
            {
                Button = { Command = command, Color = bg },
                RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"{F(x)} {F(ph - y - h)}", OffsetMax = $"{F(x + w)} {F(ph - y)}" },
                Text = { Text = label, FontSize = size, Font = FontBold, Align = TextAnchor.MiddleCenter, Color = textColor }
            }, parent, CuiHelper.GetGuid());
        }

        private void Container(CuiElementContainer c, string parent, string name, float x, float y, float w, float h, float ph)
        {
            c.Add(new CuiPanel
            {
                Image = { Color = "0 0 0 0" },
                RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"{F(x)} {F(ph - y - h)}", OffsetMax = $"{F(x + w)} {F(ph - y)}" }
            }, parent, name);
        }

        private static string[] Split(string s)
        {
            var i = s.IndexOf('|');
            return i < 0 ? new[] { s, "" } : new[] { s.Substring(0, i), s.Substring(i + 1) };
        }

        private static string Short(string s, int max) => string.IsNullOrEmpty(s) || s.Length <= max ? s : s.Substring(0, max - 1) + "…";

        private DateTime? NextWipe()
        {
            DateTime t;
            return DateTime.TryParse(config.NextWipeUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t) ? t : (DateTime?)null;
        }

        private string NextWipeShort()
        {
            var t = NextWipe();
            return t.HasValue ? t.Value.ToString("ddd d MMM · HH:mm", CultureInfo.InvariantCulture) + " GMT" : config.NextWipeUtc;
        }

        #endregion

        #region Welcome panel

        private void OpenWelcome(BasePlayer player, string tab)
        {
            if (!Tabs.Contains(tab)) tab = "home";
            CloseLaptop(player);
            openTab[player.userID] = tab;
            CuiHelper.DestroyUi(player, RootUi);
            UiForget(player, RootUi);

            var c = new CuiElementContainer();
            c.Add(new CuiPanel
            {
                Image = { Color = "0 0 0 0.35", Material = "assets/content/ui/uibackgroundblur.mat" },
                RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = HiddenOffset, OffsetMax = HiddenOffset },
                CursorEnabled = true
            }, "Overlay", RootUi);
            c.Add(new CuiPanel
            {
                Image = { Color = "0 0 0 0" },
                RectTransform = { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = "-520 -300", OffsetMax = "520 300" }
            }, RootUi, FrameUi);

            Img(c, FrameUi, "frame.png", 0, 0, PanelW, PanelH, PanelH);
            // 16 in from the green edge all round (the edge is 12 in from the panel's side)
            Img(c, FrameUi, "logo.png", 28, 26, 46, 46, PanelH);
            Txt(c, FrameUi, "Crop Circles", 30, FontMarker, TextAnchor.MiddleLeft, ColNeon, 89, 22, 230, 50, PanelH);
            Txt(c, FrameUi, "5x Monthly", 30, FontMarker, TextAnchor.MiddleLeft, ColText, 269, 22, 260, 50, PanelH);
            Txt(c, FrameUi, "PLAYERS ONLINE", 11, FontRegular, TextAnchor.UpperRight, ColMuted, 764, 28, 192, 16, PanelH);
            Txt(c, FrameUi, $"{BasePlayer.activePlayerList.Count} / {ConVar.Server.maxplayers}", 16, FontBold, TextAnchor.UpperRight, ColText, 764, 44, 192, 22, PanelH);
            Img(c, FrameUi, "close.png", 966, 24, 46, 46, PanelH);
            Btn(c, FrameUi, "cropcircles.ui.close", 966, 24, 46, 46, PanelH);

            // footer: the website as plain centred text
            if (!string.IsNullOrEmpty(config.Website))
                Txt(c, FrameUi, config.Website, 13, FontRegular, TextAnchor.MiddleCenter, ColMuted, 0, 552, PanelW, 34, PanelH);

            CuiHelper.AddUi(player, c);
            DrawNavAndContent(player, tab);
            RevealLater(player, RootUi, () => openTab.ContainsKey(player.userID));
        }

        // Menus are built off screen, then moved on screen a moment later, so the player never sees the pictures
        // and text pop in one by one. The move is a CUI "update" of the root's position only.
        private const string HiddenOffset = "20000 20000";
        private readonly Dictionary<string, Timer> revealTimers = new Dictionary<string, Timer>();

        private void RevealLater(BasePlayer player, string root, Func<bool> stillOpen)
        {
            var key = player.UserIDString + root;
            Timer old;
            if (revealTimers.TryGetValue(key, out old)) old?.Destroy();
            revealTimers[key] = timer.Once(Mathf.Max(0.05f, config.RevealDelay), () =>
            {
                revealTimers.Remove(key);
                if (player == null || !player.IsConnected || !stillOpen()) return;
                CuiHelper.AddUi(player, "[{\"name\":\"" + root + "\",\"update\":true,\"components\":[{\"type\":\"RectTransform\",\"offsetmin\":\"0 0\",\"offsetmax\":\"0 0\"}]}]");
            });
        }

        private void ReadOnlyField(CuiElementContainer c, string text, float x, float y, float w, float h)
        {
            c.Add(new CuiElement
            {
                Parent = FrameUi, Name = CuiHelper.GetGuid(),
                Components =
                {
                    new CuiInputFieldComponent { Text = text, ReadOnly = true, FontSize = 12, Font = FontMono, Align = TextAnchor.MiddleLeft, Color = ColText, CharsLimit = 120 },
                    Rect(x + 16, y, w - 32, h, PanelH)
                }
            });
        }

        private static string PageName(string tab) => ContentUi + "." + tab;
        private static string NavItemName(string tab, bool on) => NavUi + (on ? ".on." : ".off.") + tab;

        // Builds the tab list and ALL six pages in one go. The open tab is placed in view, the others are parked
        // off to the side. Switching tabs then just moves pages (see ShowTab), so nothing is deleted or reloaded.
        private void DrawNavAndContent(BasePlayer player, string tab)
        {
            CuiHelper.DestroyUi(player, NavUi);
            CuiHelper.DestroyUi(player, ContentUi);
            UiForget(player, RootUi);   // the pages are drawn again: their parts are new
            var c = new CuiElementContainer();
            var inPlace = config.SwitchTabsInPlace;

            Container(c, FrameUi, NavUi, 28, 106, 184, Tabs.Length * 54, PanelH);
            var navH = Tabs.Length * 54f;
            for (var i = 0; i < Tabs.Length; i++)
            {
                var y = i * 54f;
                foreach (var on in new[] { true, false })
                {
                    if (!inPlace && on != (Tabs[i] == tab)) continue;
                    var item = NavItemName(Tabs[i], on);
                    var visible = on == (Tabs[i] == tab);
                    Container(c, NavUi, item, visible ? 0 : HiddenShift, y, 184, 48, navH);
                    Img(c, item, on ? "tab_on.png" : "tab_off.png", 0, 0, 184, 48, 48);
                    Img(c, item, "icon_" + Tabs[i] + ".png", 18, 14, 20, 20, 48, on ? "0.07 0.13 0.04 0.85" : "0.85 0.81 0.92 0.7");
                    Txt(c, item, TabLabels[i], 13, FontBold, TextAnchor.MiddleLeft, on ? ColOnGreen : ColSoft, 50, 0, 130, 48, 48);
                    Btn(c, item, "cropcircles.ui.tab " + Tabs[i], 0, 0, 184, 48, 48);
                }
            }

            Container(c, FrameUi, ContentUi, 228, 102, ContentW, ContentH, PanelH);
            foreach (var t in Tabs)
            {
                if (!inPlace && t != tab) continue;
                page = PageName(t);
                Container(c, ContentUi, page, t == tab ? 0 : HiddenShift, 0, ContentW, ContentH, ContentH);
                switch (t)
                {
                    case "shop": DrawShop(c, player); break;
                    case "rules": DrawRules(c); break;
                    case "grow": DrawGrow(c); break;
                    case "wipe": DrawWipe(c); break;
                    case "cmds": DrawCommands(c); break;
                    case "kits": DrawKits(c, player); break;
                    default: DrawHome(c, player); break;
                }
            }
            page = ContentUi;
            CuiHelper.AddUi(player, c);
        }

        // Just the Kits page, after a claim (the tabs and the other pages stay as they are).
        private void RedrawKitsPage(BasePlayer player)
        {
            var c = new CuiElementContainer();
            var was = page; page = PageName("kits");
            Container(c, ContentUi, page, 0, 0, ContentW, ContentH, ContentH);
            DrawKits(c, player);
            page = was;
            UiSend(player, RootUi, PageName("kits"), c);
        }

        // Moves existing elements in or out of view with Rust's in-place UI update ("update": true).
        private void ShowTab(BasePlayer player, string from, string to)
        {
            if (from == to) return;
            var moves = new List<object>
            {
                Move(PageName(from), ContentUi, HiddenShift, 0, ContentW, ContentH, ContentH),
                Move(PageName(to), ContentUi, 0, 0, ContentW, ContentH, ContentH),
                Move(NavItemName(from, true), NavUi, HiddenShift, Array.IndexOf(Tabs, from) * 54f, 184, 48, Tabs.Length * 54f),
                Move(NavItemName(from, false), NavUi, 0, Array.IndexOf(Tabs, from) * 54f, 184, 48, Tabs.Length * 54f),
                Move(NavItemName(to, false), NavUi, HiddenShift, Array.IndexOf(Tabs, to) * 54f, 184, 48, Tabs.Length * 54f),
                Move(NavItemName(to, true), NavUi, 0, Array.IndexOf(Tabs, to) * 54f, 184, 48, Tabs.Length * 54f)
            };
            CuiHelper.AddUi(player, JsonConvert.SerializeObject(moves));
            if (to == "shop") { RedrawBalance(player); RedrawSell(player); }
        }

        private object Move(string name, string parent, float x, float y, float w, float h, float ph) => new Dictionary<string, object>
        {
            ["name"] = name,
            ["parent"] = parent,
            ["update"] = true,
            ["components"] = new List<object>
            {
                new Dictionary<string, object>
                {
                    ["type"] = "RectTransform",
                    ["anchormin"] = "0 0",
                    ["anchormax"] = "0 0",
                    ["offsetmin"] = $"{F(x)} {F(ph - y - h)}",
                    ["offsetmax"] = $"{F(x + w)} {F(ph - y)}"
                }
            }
        };

        // Every panel picture, drawn 1 pixel big and invisible off the edge of the screen, so the player's game
        // downloads and keeps them all before the panel is ever opened.
        private readonly HashSet<ulong> preloaded = new HashSet<ulong>();

        private const string PreloadIconsUi = "CropCircles.PreloadIcons";

        // The clone icon pictures, drawn 1 pixel big off-screen, so the player's game has them before any clone arrives.
        private void PreloadIcons(BasePlayer player)
        {
            if (player == null || !player.IsConnected || iconCrc.Count == 0) return;
            CuiHelper.DestroyUi(player, PreloadIconsUi);
            var c = new CuiElementContainer();
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = "-4 -4", OffsetMax = "-2 -2" } }, "Under", PreloadIconsUi);
            foreach (var crc in iconCrc.Values.Distinct())
                c.Add(new CuiElement
                {
                    Parent = PreloadIconsUi,
                    Components = { new CuiRawImageComponent { Png = crc.ToString(), Color = "1 1 1 0.01" }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" } }
                });
            CuiHelper.AddUi(player, c);
        }

        // Every picture the plugin uses (and the clone icons), drawn 1 pixel big and invisible off the screen when the player
        // joins. They stay there until the player leaves, so the player's game keeps them all loaded and every panel shows
        // its pictures straight away. force: draw them again (new pictures came in, or the player has just woken up).
        private void PreloadImages(BasePlayer player, bool force = false)
        {
            if (player == null || !player.IsConnected) return;
            PreloadIcons(player);
            if (!config.PreloadImages || (preloaded.Contains(player.userID) && !force)) return;
            preloaded.Add(player.userID);
            CuiHelper.DestroyUi(player, PreloadUi);
            var c = new CuiElementContainer();
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = "-4 -4", OffsetMax = "-2 -2" } }, "Under", PreloadUi);
            foreach (var file in AllImageFiles().Distinct())
                c.Add(new CuiElement
                {
                    Parent = PreloadUi,
                    Components = { Raw(file, "1 1 1 0.01"), new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" } }
                });
            CuiHelper.AddUi(player, c);
        }

        // The page currently being built; every Draw* method adds its elements here.
        private string page = ContentUi;

        private void Heading(CuiElementContainer c, string text) =>
            Txt(c, page, text, 26, FontMarker, TextAnchor.MiddleLeft, ColText, 0, 0, 500, 40, ContentH);

        private void DrawHome(CuiElementContainer c, BasePlayer player)
        {
            Img(c, page, "hero_grow.png", 0, 0, 784, 150, ContentH);
            Txt(c, page, $"Welcome, <color=#9BE33A>{Short(player.displayName, 20)}</color>", 26, FontMarker, TextAnchor.MiddleLeft, ColText, 30, 26, 520, 40, ContentH);
            Txt(c, page, "Grow it, breed it, guard it. The best genetics on\nthe island are yours to find.", 15, FontRegular, TextAnchor.UpperLeft, ColSoft, 30, 72, 360, 50, ContentH);

            var stats = new[] { new[] { "GATHER RATE", config.GatherRate, ColNeon }, new[] { "CROP YIELD", config.CropYield, ColText }, new[] { "TEAM LIMIT", config.TeamLimit, ColText }, new[] { "WIPE", "Monthly", ColText } };
            for (var i = 0; i < stats.Length; i++)
            {
                var x = i * 200f;
                Img(c, page, "stat.png", x, 166, 184, 84, ContentH);
                Txt(c, page, stats[i][0], 10, FontBold, TextAnchor.UpperLeft, ColMuted, x + 20, 182, 150, 16, ContentH);
                Txt(c, page, stats[i][1], 24, FontBold, TextAnchor.UpperLeft, stats[i][2], x + 20, 200, 150, 34, ContentH);
            }

            Img(c, page, "steps.png", 0, 266, 784, 160, ContentH);
            Txt(c, page, "GET GROWING", 10, FontBold, TextAnchor.UpperLeft, ColMuted, 24, 284, 300, 16, ContentH);
            var steps = new[]
            {
                "Buy strain clones on Silk Road at a dealer PC, or pick wild hemp and collect seeds.",
                "Plant in planter boxes indoors, keep them watered and lit, then crossbreed.",
                "When your strain plants ripen, their buds show the strain's colour."
            };
            for (var i = 0; i < steps.Length; i++)
            {
                Txt(c, page, (i + 1).ToString(), 15, FontBold, TextAnchor.MiddleLeft, ColNeon, 24, 308 + i * 34, 20, 26, ContentH);
                Txt(c, page, steps[i], 15, FontRegular, TextAnchor.MiddleLeft, ColText, 52, 308 + i * 34, 700, 26, ContentH);
            }
        }

        private void DrawShop(CuiElementContainer c, BasePlayer player)
        {
            Heading(c, "Clone shop");
            DrawShopNote(c, player, page);
            Img(c, page, "balance.png", 584, 6, 200, 32, ContentH);
            Txt(c, page, "BALANCE", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 598, 6, 80, 32, ContentH);
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"680 {F(ContentH - 38)}", OffsetMax = $"772 {F(ContentH - 6)}" } }, page, BalanceUi);
            Txt(c, BalanceUi, $"{GetBalance(player)} {CurrencyName()}", 14, FontBold, TextAnchor.MiddleRight, ColNeon, 0, 0, 92, 32, 32);

            var shopStrains = config.Strains.Where(st => st != null).OrderByDescending(PackPrice).ToList(); // most expensive first
            for (var i = 0; i < shopStrains.Count && i < 6; i++)
            {
                var s = shopStrains[i];
                var x = (i % 3) * 266f;
                var y = 58f + (i / 3) * 162f;
                Img(c, page, "shop_card.png", x, y, 252, 150, ContentH);
                Img(c, page, s.Image, x + 16, y + 12, 72, 72, ContentH);
                Txt(c, page, s.Name, 16, FontBold, TextAnchor.UpperLeft, ColText, x + 100, y + 14, 145, 22, ContentH);
                Txt(c, page, s.Type.ToUpperInvariant(), 10, FontBold, TextAnchor.UpperLeft, ColMuted, x + 100, y + 38, 140, 16, ContentH);
                Txt(c, page, string.Join(" ", s.Genes.ToCharArray()), 14, FontMono, TextAnchor.UpperLeft, ColNeon, x + 100, y + 56, 140, 20, ContentH);
                Txt(c, page, s.Description, 12, FontRegular, TextAnchor.UpperLeft, ColMuted, x + 16, y + 90, 222, 18, ContentH);
                Txt(c, page, $"{PackPrice(s)} {CurrencyName()}  <size=10><color=#9BE33A>×{config.PackSize} CLONES</color></size>", 15, FontBold, TextAnchor.MiddleLeft, ColText, x + 16, y + 108, 140, 32, ContentH);
                Img(c, page, "buy.png", x + 148, y + 108, 88, 32, ContentH);
                Txt(c, page, "BUY", 12, FontBold, TextAnchor.MiddleCenter, ColOnGreen, x + 148, y + 108, 88, 32, ContentH);
                Btn(c, page, "cropcircles.shop.buy " + s.Key, x + 148, y + 108, 88, 32, ContentH);
            }

            // Sell buds bar: one deal at a time (1 g pays most per gram) or everything at once
            Img(c, page, "sell_bar.png", 0, 382, 784, 54, ContentH);
            Img(c, page, "buds_og_kush.png", 12, 385, 48, 48, ContentH);
            Txt(c, page, "SELL BUDS", 11, FontBold, TextAnchor.UpperLeft, ColMuted, 70, 392, 280, 16, ContentH);
            if (config.LaptopEnabled && config.SellOnlyAtLaptop)
            {
                Txt(c, page, "Take your buds to a <color=#9BE33A>dealer PC</color> to sell them", 14, FontBold, TextAnchor.MiddleLeft, ColText, 70, 408, 690, 22, ContentH);
                return;
            }
            DrawSellLine(c, player, page);
            DrawSellButtons(c, player, page);
        }

        // ---------------- Dealer PC ----------------
        // Using a Twitch Rivals desk (a Computer Station) opens this instead of Rust's camera screen: your buds by
        // strain, what they're worth, and the sell buttons. With "only at a dealer PC" on, it's the one place to sell.
        private const string LaptopUi = "CropCircles.Laptop";
        private const string LaptopFrameUi = "CropCircles.Laptop.Frame";
        private const string LaptopContentUi = "CropCircles.Laptop.Content";
        private const string LaptopStockUi = "CropCircles.Laptop.Stock";
        private readonly Dictionary<ulong, BaseEntity> laptopDesk = new Dictionary<ulong, BaseEntity>();

        private bool LaptopOpen(BasePlayer player) => player != null && laptopDesk.ContainsKey(player.userID);
        private bool MenuOpen(BasePlayer player) => player != null && (openTab.ContainsKey(player.userID) || LaptopOpen(player));
        private string SellParent(BasePlayer player) => LaptopOpen(player) ? LaptopContentUi : PageName("shop");
        // Somewhere to draw sell updates: the shop page, or the Dealer.net app while it's on screen.
        private bool SellScreen(BasePlayer player) => LaptopOpen(player) ? AppShown(player) : openTab.ContainsKey(player.userID);

        // Dealer PC desks don't need power: they're kept switched on (the game's "has power" flag), checked every 10 s
        // in case wiring changes it back.
        private Timer deskPowerTimer;
        private void PowerDesk(BaseEntity desk)
        {
            if (!config.LaptopNoPower || desk == null || desk.IsDestroyed || !IsLaptopDesk(desk)) return;
            // An electrical desk works out its power from its input, so a flag alone gets reset: feed it power as if
            // it were wired up (what Rust does when a wire brings power in).
            // (Always fed, even when it already looks powered: an older version only set the flag, which the save keeps.)
            // The desk itself, and any electrical part attached to it, gets power.
            var parts = new List<BaseEntity> { desk };
            if (desk.children != null) parts.AddRange(desk.children.Where(ch => ch != null && !ch.IsDestroyed));
            foreach (var part in parts)
            {
                var io = part as IOEntity;
                if (io != null) io.UpdateFromInput(Mathf.Max(1, io.ConsumptionAmount()), 0);
                if (!part.HasFlag(BaseEntity.Flags.Reserved8)) { part.flags |= BaseEntity.Flags.Reserved8; part.SendNetworkUpdate(); }
            }
        }
        // What a desk is made of, for the server console (when an admin sits at one): helps if it still says no power.
        private void DeskReport(BaseEntity desk)
        {
            if (desk == null) return;
            var types = new List<string>(); for (var t = desk.GetType(); t != null && t != typeof(BaseEntity); t = t.BaseType) types.Add(t.Name);
            var io = desk as IOEntity;
            var kids = desk.children == null ? "none" : string.Join(", ", desk.children.Where(ch => ch != null).Select(ch => ch.GetType().Name + (ch is IOEntity ? $" (electrical, powered {((IOEntity)ch).IsPowered()})" : "")));
            Puts($"Dealer PC desk: {desk.ShortPrefabName} is {string.Join(" < ", types)}; flags {desk.flags}; " +
                 (io != null ? $"electrical, powered {io.IsPowered()}, needs {io.ConsumptionAmount()}" : "not electrical") + $"; attached: {kids}");
        }

        private void PowerAllDesks() { foreach (var d in BaseNetworkable.serverEntities.OfType<ComputerStation>().ToList()) PowerDesk(d); }
        private void OnEntitySpawned(ComputerStation desk) { NextTick(() => PowerDesk(desk)); }

        // the Crop Circles vending machine skin (Workshop item 3862543593, made from images/vending_skin.png): on every vending
        // machine, the monuments' (Outpost, Bandit Camp and the rest) and players', when it spawns and on the ones already out
        // when the plugin loads; a player's machine that they gave their own skin keeps it
        // Rust's game only draws a deployable's skin when the entity first reaches it, so changing skinID on one that's already
        // out isn't seen until the player leaves the area or reconnects. Re-sending the entity (stop networking it, then start
        // again) makes every nearby game draw it afresh with the new skin. Entities with child entities are only updated,
        // not re-sent, so nothing attached to them is lost.
        private void Reskin(BaseEntity e, ulong skin)
        {
            e.skinID = skin;
            if (!e.limitNetworking && (e.children == null || e.children.Count == 0)) { e.limitNetworking = true; e.limitNetworking = false; }
            e.SendNetworkUpdateImmediate();
        }

        // the default skins go on the items too (when they're crafted, looted, bought or picked up), so a placed one is skinned
        // from the start; an item a player gave their own skin keeps it
        private ulong DefaultItemSkin(string shortname)
        {
            switch (shortname)
            {
                case "vending.machine": return config.VendingSkin;
                case "box.wooden.large": return config.BoxSkin;
                case "box.wooden": return config.SmallBoxSkin;
                case "furnace": return config.FurnaceSkin;
                case "sleepingbag": return config.SleepingBagSkin;
                case "door.hinged.toptier": return config.DoorSkin;
                case "door.double.hinged.toptier": return config.DoubleDoorSkin;
                case "wall.frame.garagedoor": return config.GarageDoorSkin;
                case "door.hinged.metal": return config.MetalDoorSkin;
                case "door.double.hinged.metal": return config.MetalDoubleDoorSkin;
                case "door.hinged.wood": return config.WoodDoorSkin;
                case "door.double.hinged.wood": return config.WoodDoubleDoorSkin;
                case "hoodie": return config.OutfitHoodieSkin;              // the Crop Circles outfit (images/outfit_*_skin.png)
                case "pants": return config.OutfitPantsSkin;
                case "metal.facemask": return config.OutfitFacemaskSkin;
                case "metal.plate.torso": return config.OutfitChestplateSkin;
                case "shoes.boots": return config.OutfitBootsSkin;
                case "roadsign.kilt": return config.OutfitKiltSkin;
                case "roadsign.gloves": return config.OutfitGlovesSkin;
                case "roadsign.jacket": return config.OutfitJacketSkin;
                case "coffeecan.helmet": return config.OutfitHelmetSkin;
                default: return 0;
            }
        }
        // Some default skin IDs were once on the wrong item (the outfit pieces' among themselves, and the two wooden doors'): an
        // item or door that carries one of this plugin's skins that isn't its own is treated as unskinned, so it gets the right
        // one (doors on load, items when they move, on load and when the player joins). Players' own skins are never touched.
        private static readonly HashSet<ulong> OurSkinIds = new HashSet<ulong> { 3862595293, 3862597355, 3862597707, 3862598134,
            3862598650, 3862599031, 3862599476, 3862617808, 3862618566, 3862614352, 3862614705 };
        private static bool WrongOwnSkin(ulong skin, ulong right) => skin != 0 && skin != right && OurSkinIds.Contains(skin);
        private void SkinDefaultItem(Item item)
        {
            if (item?.info == null) return;
            var skin = DefaultItemSkin(item.info.shortname);
            if (skin == 0 || (item.skin != 0 && !WrongOwnSkin(item.skin, skin))) return;
            if (item.skin == 0 && sbStock != null && sbStock.Contains(item.uid.Value)) return;   // its owner picked Rust's own look in the skin box
            item.skin = skin; item.MarkDirty();
            var owner = item.GetOwnerPlayer();                  // worn clothing: the player's look is redrawn for everyone
            if (owner != null && item.parent == owner.inventory.containerWear) NextTick(() => { if (owner != null && !owner.IsDestroyed) owner.SendNetworkUpdate(); });
        }
        // what players already carry and wear when the plugin loads (or they join) gets the default skins too; own skins stay
        private void SkinPlayerItems(BasePlayer player)
        {
            if (player?.inventory == null) return;
            foreach (var c in new[] { player.inventory.containerMain, player.inventory.containerBelt, player.inventory.containerWear })
                if (c?.itemList != null) foreach (var it in c.itemList.ToList()) SkinDefaultItem(it);
        }

        private void OnEntitySpawned(VendingMachine vm) { NextTick(() => SkinVending(vm)); }
        private void SkinVending(VendingMachine vm)
        {
            if (config.VendingSkin == 0 || vm == null || vm.IsDestroyed || vm.skinID == config.VendingSkin) return;
            if (!(vm is NPCVendingMachine) && vm.skinID != 0) return;   // a player's own skin choice stays
            Reskin(vm, config.VendingSkin);
        }
        private void SkinAllVending() { foreach (var vm in BaseNetworkable.serverEntities.OfType<VendingMachine>().ToList()) SkinVending(vm); }

        // the Crop Circles large wood box skin (Workshop item 3862548694, made from images/box_skin.png): on every large wood box
        // when it's placed, and on the ones already out when the plugin loads; a box a player gave their own skin keeps it
        private void OnEntitySpawned(BoxStorage box) { NextTick(() => SkinBox(box)); }
        private void SkinBox(BoxStorage box)
        {
            if (box == null || box.IsDestroyed || box.skinID != 0) return;
            ulong skin = box.ShortPrefabName == "box.wooden.large" ? config.BoxSkin : box.ShortPrefabName == "woodbox_deployed" ? config.SmallBoxSkin : 0;   // the large and the small wood box
            if (skin == 0) return;
            Reskin(box, skin);
        }
        private void SkinAllBoxes() { if (config.BoxSkin != 0 || config.SmallBoxSkin != 0) foreach (var b in BaseNetworkable.serverEntities.OfType<BoxStorage>().ToList()) SkinBox(b); }

        // the Crop Circles furnace skin (images/furnace_skin.png, once published to the Workshop): on every small furnace when
        // it's placed, and on the ones already out when the plugin loads; a furnace a player gave their own skin keeps it
        private void OnEntitySpawned(BaseOven oven) { NextTick(() => SkinFurnace(oven)); }
        private void SkinFurnace(BaseOven oven)
        {
            if (config.FurnaceSkin == 0 || oven == null || oven.IsDestroyed || oven.ShortPrefabName != "furnace" || oven.skinID != 0) return;
            Reskin(oven, config.FurnaceSkin);
        }
        private void SkinAllFurnaces() { if (config.FurnaceSkin != 0) foreach (var o in BaseNetworkable.serverEntities.OfType<BaseOven>().ToList()) SkinFurnace(o); }

        // the Crop Circles sleeping bag skin (images/sleepingbag_skin.png, once published): on every sleeping bag when it's
        // placed, and on the ones already out when the plugin loads; a bag a player gave their own skin keeps it (beach towels
        // and beds are left alone)
        private void OnEntitySpawned(SleepingBag bag) { NextTick(() => SkinSleepingBag(bag)); }
        private void SkinSleepingBag(SleepingBag bag)
        {
            if (config.SleepingBagSkin == 0 || bag == null || bag.IsDestroyed || bag.ShortPrefabName != "sleepingbag_leather_deployed" || bag.skinID != 0) return;
            Reskin(bag, config.SleepingBagSkin);
        }
        private void SkinAllSleepingBags() { if (config.SleepingBagSkin != 0) foreach (var b in BaseNetworkable.serverEntities.OfType<SleepingBag>().ToList()) SkinSleepingBag(b); }

        // the Crop Circles armored door skins (Workshop items 3862602215 and 3862603478, made from images/door_skin.png and
        // door_double_skin.png): on every armored door and armored double door when it's placed, and on the ones already out
        // when the plugin loads; a door a player gave their own skin keeps it
        private void OnEntitySpawned(Door door) { NextTick(() => SkinDoor(door)); }
        private void SkinDoor(Door door)
        {
            if (door == null || door.IsDestroyed) return;
            var skin = door.ShortPrefabName == "door.hinged.toptier" ? config.DoorSkin : door.ShortPrefabName == "door.double.hinged.toptier" ? config.DoubleDoorSkin : door.ShortPrefabName == "wall.frame.garagedoor" ? config.GarageDoorSkin : door.ShortPrefabName == "door.hinged.metal" ? config.MetalDoorSkin : door.ShortPrefabName == "door.double.hinged.metal" ? config.MetalDoubleDoorSkin : door.ShortPrefabName == "door.hinged.wood" ? config.WoodDoorSkin : door.ShortPrefabName == "door.double.hinged.wood" ? config.WoodDoubleDoorSkin : 0UL;
            if (skin != 0 && (door.skinID == 0 || WrongOwnSkin(door.skinID, skin))) Reskin(door, skin);
        }
        private void SkinAllDoors() { if (config.DoorSkin != 0 || config.DoubleDoorSkin != 0 || config.GarageDoorSkin != 0 || config.MetalDoorSkin != 0 || config.MetalDoubleDoorSkin != 0 || config.WoodDoorSkin != 0 || config.WoodDoubleDoorSkin != 0) foreach (var d in BaseNetworkable.serverEntities.OfType<Door>().ToList()) SkinDoor(d); }

        // The Twitch Rivals desk item shows as "Dealers PC" in inventories (config: "Dealer PC: desk item name"). Rust shows
        // an item's custom name in place of its own, so it's set when the item lands in any container. The placed desk's own
        // look-at text comes from the game and can't be changed.
        private bool IsDeskItem(Item item)
        {
            var info = item?.info; if (info == null) return false;
            var shortName = (info.shortname ?? "").Replace(".", "").Replace("_", "").Replace("-", "");
            var english = info.displayName != null ? info.displayName.english ?? "" : "";
            return (config.LaptopPrefabs != null && config.LaptopPrefabs.Any(p => !string.IsNullOrEmpty(p) && shortName.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0))
                || english.IndexOf("Twitch Rivals", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool NameDeskItem(Item item)
        {
            if (!config.LaptopEnabled || string.IsNullOrEmpty(config.DeskItemName) || !IsDeskItem(item)) return false;
            if (item.name != config.DeskItemName) { item.name = config.DeskItemName; item.MarkDirty(); }
            return true;
        }

        private bool IsLaptopDesk(BaseEntity ent)
        {
            if (!config.LaptopEnabled || !(ent is ComputerStation) || ent.PrefabName == null) return false;
            if (config.LaptopPrefabs == null || !config.LaptopPrefabs.Any(p => !string.IsNullOrEmpty(p) && ent.PrefabName.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)) return false;
            if (config.LaptopAnyDesk || ent.OwnerID == 0) return true;
            var owner = ent.OwnerID.ToString();
            return permission.UserHasPermission(owner, PermAdmin) || ServerUsers.Is(ent.OwnerID, ServerUsers.UserGroup.Owner) || ServerUsers.Is(ent.OwnerID, ServerUsers.UserGroup.Moderator);
        }

        // Sitting at the desk opens the dealer PC; getting up closes it.
        private void OnEntityMounted(BaseMountable entity, BasePlayer player)
        {
            if (player == null || entity == null) return;
            if (!IsLaptopDesk(entity)) return;
            // straight away, so Rust's own computer screen never shows (the next tick only if the seat isn't set yet)
            if (player.GetMounted() == entity) { OpenLaptop(player, entity); return; }
            NextTick(() => { if (player != null && player.IsConnected && player.GetMounted() == entity) OpenLaptop(player, entity); });
        }

        private void OnEntityDismounted(BaseMountable entity, BasePlayer player)
        {
            if (player == null) return;
            BaseEntity desk;
            if (laptopDesk.TryGetValue(player.userID, out desk) && desk == entity) CloseLaptop(player);
        }

        // Selling needs you sat at the desk, so the console command can't be used from anywhere.
        private bool AtLaptop(BasePlayer player)
        {
            BaseEntity desk;
            if (!laptopDesk.TryGetValue(player.userID, out desk)) return false;
            if (desk == null || desk.IsDestroyed) return desk == null && player.IsAdmin; // admin preview (/ccpc) has no desk
            return player.GetMounted() == desk || Vector3.Distance(player.transform.position, desk.transform.position) <= config.LaptopRange;
        }

        private void OpenLaptop(BasePlayer player, BaseEntity desk)
        {
            CuiHelper.DestroyUi(player, RootUi);
            openTab.Remove(player.userID);
            CuiHelper.DestroyUi(player, LaptopUi);
            PcForget(player);   // drawn from scratch
            laptopDesk[player.userID] = desk;
            PowerDesk(desk);   // switched on as you sit down
            if (player.IsAdmin && config.LaptopNoPower) DeskReport(desk);
            ResetPc(player.userID);   // every visit starts fresh: log in, then an empty desktop
            startShown.Remove(player.userID);

            // The whole screen becomes a computer monitor like Rust's own Computer Station screen (pc_screen.png is
            // stretched to fill it, covering Rust's screen), showing a desktop with a taskbar and the Dealer.net app open.
            var c = new CuiElementContainer();
            c.Add(new CuiElement
            {
                Parent = "Overlay", Name = LaptopUi,
                Components = { Raw("pc_screen.png", "1 1 1 1"), new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "0 0", OffsetMax = "0 0" }, new CuiNeedsCursorComponent() }
            });
            var budIcon = config.Strains.Where(st => st != null && !string.IsNullOrEmpty(st.BudIcon)).Select(st => st.BudIcon).FirstOrDefault() ?? "buds_og_kush.png";

            if (config.PcLogin)
            {   // it starts up, then shows the log-in screen; the desktop comes back after LOG IN
                pcLocked.Add(player.userID);
                DrawPcBoot(c);
                CuiHelper.AddUi(player, c);
                PcBootRun(player);
            }
            else
            {
                DrawDesktopIcons(c);
                CuiHelper.AddUi(player, c);
                DrawPcApp(player);
            }
            // shown at once (not built off screen first): its pictures are served by this server and kept loaded, and the
            // start-up screen has to cover Rust's own computer screen the moment you sit down
        }

        // ---- start-up and log-in: each time you sit down the PC starts up (a dark screen, the logo and a loading bar),
        // then shows the log-in screen (the time, your name and LOG IN). After LOG IN the desktop starts
        // fresh (nothing stays open once you get up). Until then no app windows are drawn (apps count as not open), and Shut down gets you up.
        private const string PcLoginUi = "CropCircles.Laptop.Login";
        private readonly HashSet<ulong> pcLocked = new HashSet<ulong>();
        private readonly Dictionary<ulong, Timer> pcBootTimers = new Dictionary<ulong, Timer>();
        private static CuiRectTransformComponent PcGlass() => new CuiRectTransformComponent { AnchorMin = $"{Glass0} {GlassBottom}", AnchorMax = $"{Glass1} {GlassTop}" };
        // placed from the middle of the monitor's glass, y going down (the same numbers as the canvas, whose glass middle is 640, 361.5)
        private static CuiRectTransformComponent PcMid(float x, float y, float w, float h) => new CuiRectTransformComponent
        { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = $"{F(x)} {F(-(y + h))}", OffsetMax = $"{F(x + w)} {F(-y)}" };
        private void PcMidText(CuiElementContainer c, string parent, string text, int size, string font, string color, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiTextComponent { Text = text, FontSize = size, Font = font, Align = TextAnchor.MiddleCenter, Color = color }, PcMid(x, y, w, h) } });
        private void PcMidPic(CuiElementContainer c, string parent, string file, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { Raw(file), PcMid(x, y, w, h) } });
        private void PcMidBtn(CuiElementContainer c, string parent, string cmd, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = cmd, Color = "0 0 0 0" }, PcMid(x, y, w, h) } });

        private void DrawPcBoot(CuiElementContainer c)
        {
            c.Add(new CuiElement { Parent = LaptopUi, Name = PcLoginUi, Components = { Raw("pc_boot.png"), PcGlass() } });
            PcMidPic(c, PcLoginUi, "logo.png", -55, -110, 110, 110);
            PcMidText(c, PcLoginUi, config.PcBootTitle, 28, FontBold, ColText, -300, 14, 600, 36);
            PcMidText(c, PcLoginUi, "Starting up...", 13, FontRegular, ColMuted, -300, 88, 600, 20);
        }
        // the loading bar, 0 to 4 quarters full (only the bar is sent each step)
        private void DrawPcBootBar(BasePlayer player, int step)
        {
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Parent = PcLoginUi, Name = PcLoginUi + ".Bar", Components = { new CuiImageComponent { Color = Hex("#2A2433") }, PcMid(-130, 68, 260, 6) } });
            if (step > 0) c.Add(new CuiElement { Parent = PcLoginUi + ".Bar", Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { Color = Hex("#9BE33A") }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = $"{F(step / 4f)} 1" } } });
            UiSend(player, PcLoginUi, PcLoginUi + ".Bar", c);
        }
        private void PcBootRun(BasePlayer player)
        {
            Timer old; if (pcBootTimers.TryGetValue(player.userID, out old)) old?.Destroy();
            UiForget(player, PcLoginUi);
            DrawPcBootBar(player, 0);
            var step = 0;
            pcBootTimers[player.userID] = timer.Repeat(Mathf.Max(0.5f, config.PcBootSeconds) / 5f, 5, () =>
            {
                if (player == null || !player.IsConnected || !LaptopOpen(player) || !pcLocked.Contains(player.userID)) return;
                if (++step <= 4) { DrawPcBootBar(player, step); return; }
                pcBootTimers.Remove(player.userID);
                DrawPcLogin(player);
            });
        }
        // the log-in screen, on the wallpaper (no taskbar): the time and date, the picture, your name and LOG IN
        private void DrawPcLogin(BasePlayer player)
        {
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Parent = LaptopUi, Name = PcLoginUi, Components = { Raw("pc_login.png"), PcGlass() } });   // the wallpaper without the taskbar
            var now = DateTime.Now;
            // centred on the screen, top to bottom
            PcMidText(c, PcLoginUi, now.ToString("HH:mm", CultureInfo.InvariantCulture), 72, FontBold, ColText, -300, -201, 600, 86);
            PcMidText(c, PcLoginUi, now.ToString("dddd d MMMM", CultureInfo.InvariantCulture), 16, FontRegular, ColMuted, -300, -115, 600, 24);
            PcMidPic(c, PcLoginUi, "pc_avatar.png", -60, -31, 120, 120);
            PcMidText(c, PcLoginUi, Clean(player.displayName, 24), 24, FontBold, ColText, -300, 101, 600, 32);
            PcMidText(c, PcLoginUi, config.PcLoginSubtitle, 13, FontRegular, ColMuted, -300, 133, 600, 20);
            PcMidPic(c, PcLoginUi, "au_buy.png", -85, 167, 170, 34);
            PcMidText(c, PcLoginUi, "LOG IN", 15, FontBold, ColOnGreen, -85, 167, 170, 34);
            PcMidBtn(c, PcLoginUi, "cropcircles.pc.login", -85, 167, 170, 34);
            CuiHelper.DestroyUi(player, PcLoginUi);
            CuiHelper.AddUi(player, c);
        }

        // LOG IN: "Hello, name" for a moment, then the desktop
        [ConsoleCommand("cropcircles.pc.login")]
        private void CmdPcLogin(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !LaptopOpen(player) || !pcLocked.Contains(player.userID) || pcHello.Contains(player.userID)) return;
            pcHello.Add(player.userID);
            Timer t; if (pcBootTimers.TryGetValue(player.userID, out t)) t?.Destroy();
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Parent = LaptopUi, Name = PcLoginUi, Components = { Raw("pc_login.png"), PcGlass() } });   // the wallpaper without the taskbar
            // one text block filling the screen, centred both ways (so it's dead centre at any screen size)
            c.Add(new CuiElement { Parent = PcLoginUi, Name = CuiHelper.GetGuid(), Components = {
                new CuiTextComponent { Text = $"{config.PcHello}, <color=#9BE33A>{Clean(player.displayName, 24)}</color>\n<size=13><color=#A99FB8>Getting your desktop ready...</color></size>", FontSize = 40, Font = FontBold, Align = TextAnchor.MiddleCenter, Color = ColText },
                new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" } } });
            CuiHelper.DestroyUi(player, PcLoginUi);
            CuiHelper.AddUi(player, c);
            pcBootTimers[player.userID] = timer.Once(1.5f, () =>
            {
                pcBootTimers.Remove(player.userID); pcHello.Remove(player.userID);
                if (player == null || !player.IsConnected || !LaptopOpen(player) || !pcLocked.Remove(player.userID)) return;
                CuiHelper.DestroyUi(player, PcLoginUi);
                var d = new CuiElementContainer(); DrawDesktopIcons(d); CuiHelper.AddUi(player, d);
                DrawPcApp(player);
            });
        }
        private readonly HashSet<ulong> pcHello = new HashSet<ulong>();

        // ---- the PC works like a desktop: double-click an app's icon to open it. Several apps can be open at once,
        // each in its own window (they open centred); clicking a window behind brings it to the front.
        // A window has minimise (-) and close (X). The taskbar shows every running app: click to bring it up, or to
        // minimise the one in front. The start button has Shut down (gets you up).
        private enum PcApp { Closed, Open, Minimised }

        // The desktop's icons (top left) and the clock (bottom right), on LaptopUi
        private void DrawDesktopIcons(CuiElementContainer c)
        {
            // desktop icons, top left
            float IconsH = PcApps.Length * 78f;
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = $"{Glass0} {GlassTop}", AnchorMax = $"{Glass0} {GlassTop}", OffsetMin = $"14 {F(-14 - IconsH)}", OffsetMax = "94 -14" } }, LaptopUi, LaptopUi + ".Icons");
            for (var i = 0; i < PcApps.Length; i++)   // double-click an icon to open its app
            {
                var y = i * 78f;
                AppIconEl(c, LaptopUi + ".Icons", PcApps[i], Rect(20, y + 4, 40, 40, IconsH));
                Txt(c, LaptopUi + ".Icons", AppTitle(PcApps[i]), 11, FontBold, TextAnchor.UpperCenter, ColText, 0, y + 48, 80, 30, IconsH);
                Btn(c, LaptopUi + ".Icons", "cropcircles.pc.icon " + PcApps[i], 0, y, 80, 66, IconsH);
            }

            // taskbar: start button and the open app in the middle, clock on the right
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = $"{Glass1} {GlassBottom}", AnchorMax = $"{Glass1} {GlassBottom}", OffsetMin = "-120 0", OffsetMax = "-14 36" } }, LaptopUi, LaptopUi + ".Clock");
            var now = DateTime.Now;
            Txt(c, LaptopUi + ".Clock", $"{now:HH:mm}\n<size=10><color=#A99FB8>{now:dd/MM/yyyy}</color></size>", 12, FontBold, TextAnchor.MiddleRight, ColText, 0, 0, 106, 36, 36);
        }

        // Kept in data/CropCircles_PcState.json: only Toke's scam marking now (windows and pages reset every visit).
        private class PcState { public Dictionary<string, PcApp> Apps = new Dictionary<string, PcApp>(); public List<string> Z = new List<string>(); public TokeView Toke; public string Chan; public bool Scams; }
        private void SavePcState()
        {
            var all = new Dictionary<ulong, PcState>();
            foreach (var id in pcApps.Keys.Concat(tokeView.Keys).Concat(pcChan.Keys).Concat(tokeMarkScams).Distinct())
            {
                Dictionary<string, PcApp> apps; List<string> z; TokeView tv; string ch;
                all[id] = new PcState
                {
                    Apps = pcApps.TryGetValue(id, out apps) ? new Dictionary<string, PcApp>(apps) : new Dictionary<string, PcApp>(),
                    Z = pcZ.TryGetValue(id, out z) ? z.ToList() : new List<string>(),
                    Toke = tokeView.TryGetValue(id, out tv) ? tv : null,
                    Chan = pcChan.TryGetValue(id, out ch) ? ch : null,
                    Scams = tokeMarkScams.Contains(id)
                };
            }
            Interface.Oxide.DataFileSystem.WriteObject(Name + "_PcState", all);
        }
        private void LoadPcState()
        {
            Dictionary<ulong, PcState> all = null;
            try { all = Interface.Oxide.DataFileSystem.ReadObject<Dictionary<ulong, PcState>>(Name + "_PcState"); } catch { }
            if (all == null) return;
            foreach (var kv in all)
            {
                var st = kv.Value; if (st == null) continue;
                if (st.Scams) tokeMarkScams.Add(kv.Key);   // (windows and pages aren't kept: every visit starts fresh)
            }
        }
        private readonly Dictionary<ulong, Dictionary<string, PcApp>> pcApps = new Dictionary<ulong, Dictionary<string, PcApp>>();
        private readonly Dictionary<ulong, List<string>> pcZ = new Dictionary<ulong, List<string>>();   // back to front
        private const string PcStartUi = "CropCircles.Laptop.Start";

        // The apps on the desktop, in icon order.
        private static readonly string[] PcApps = { "wallet", "chat", "tube", "dealer" };
        // "dealer" is Toke Browser (a Tor Browser parody), which opens the Dealer.net website.
        private string AppTitle(string id) => id == "wallet" ? "ScrapCoin" : id == "tube" ? "GrowTube" : id == "chat" ? "Pisscord" : "Toke Browser";
        private string AppIcon(string id) => id == "wallet" ? "app_wallet.png" : id == "tube" ? "app_tube.png" : id == "chat" ? "app_chat.png" : "app_toke.png";
        private string DealerFavicon() => "site_silkroad.png";   // Silk Road's camel
        // An app's icon (ScrapCoin's gold scrap is in its picture).
        private void AppIconEl(CuiElementContainer c, string parent, string id, CuiRectTransformComponent rect) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { Raw(AppIcon(id), "1 1 1 1"), rect } });

        private PcApp AppState(BasePlayer p, string id)
        {
            Dictionary<string, PcApp> d; PcApp s;
            return pcApps.TryGetValue(p.userID, out d) && d.TryGetValue(id, out s) ? s : PcApp.Closed;
        }
        private List<string> PcZ(BasePlayer p) { List<string> z; if (!pcZ.TryGetValue(p.userID, out z)) pcZ[p.userID] = z = new List<string>(); return z; }
        private void SetApp(BasePlayer p, string id, PcApp s)
        {
            Dictionary<string, PcApp> d; if (!pcApps.TryGetValue(p.userID, out d)) pcApps[p.userID] = d = new Dictionary<string, PcApp>();
            PcApp before; d.TryGetValue(id, out before);
            if (id == "dealer" && s == PcApp.Open && before == PcApp.Closed) tokeView.Remove(p.userID);   // Toke Browser opens on its home page
            d[id] = s;
            var z = PcZ(p); z.Remove(id);
            if (s == PcApp.Open) z.Add(id);          // opened or brought up: in front
            else if (s == PcApp.Minimised) z.Insert(0, id);
        }
        // The window in front (the one you're using), or "" when none is open.
        private string CurrentApp(BasePlayer p) { var z = PcZ(p); for (var i = z.Count - 1; i >= 0; i--) if (AppState(p, z[i]) == PcApp.Open) return z[i]; return ""; }
        // An app's window is open on screen (not minimised), so its buttons work and it gets redrawn.
        private bool AppOpen(BasePlayer p, string id) => LaptopOpen(p) && !pcLocked.Contains(p.userID) && AppState(p, id) == PcApp.Open;   // (not before LOG IN)
        // Dealer.net on screen (the selling page), which is where sell updates are drawn
        private bool AppShown(BasePlayer player) => AppOpen(player, "dealer") && TokeOf(player).Page == "dealer";

        private const string Glass0 = "0.05234", Glass1 = "0.94766", GlassTop = "0.95417", GlassBottom = "0.04167", DesktopBottom = "0.09167";
        private const string PcTaskbarUi = "CropCircles.Laptop.Taskbar";
        private static string PcSlot(string id) => LaptopFrameUi + "." + id;          // the window's place on screen (keeps its stacking)
        private static string PcFrame(string id) => LaptopFrameUi + "." + id + ".W";  // the window itself (redrawn on its own)
        private static string PcContent(string id) => LaptopContentUi + "." + id;   // (the Dealer.net page itself is LaptopContentUi, inside Toke Browser)

        // Draws the whole desktop's windows and the taskbar from the player's app states.
        // Brings the desktop up to date. Only what changed is drawn again: the taskbar if it looks different, a window that
        // is new or has to come to the front, and a window whose contents look different (drawn in place). The others stay.
        private readonly Dictionary<ulong, List<string>> pcShown = new Dictionary<ulong, List<string>>();   // windows on screen, back to front
        private readonly Dictionary<ulong, HashSet<string>> pcFocus = new Dictionary<ulong, HashSet<string>>();   // windows with the click-to-front cover
        private void PcForget(BasePlayer player)   // the whole PC screen is gone (or about to be drawn from scratch)
        {
            if (player == null) return;
            List<string> shown; if (pcShown.TryGetValue(player.userID, out shown)) foreach (var id in shown) UiForget(player, PcFrame(id), true);
            pcShown.Remove(player.userID); pcFocus.Remove(player.userID);
            UiForget(player, "pc", true);
        }
        // a window behind the front one has a clear cover: the first click on it just brings it to the front
        private void PcFocusCover(BasePlayer player, string id, bool on, CuiElementContainer into = null)
        {
            HashSet<string> set; if (!pcFocus.TryGetValue(player.userID, out set)) pcFocus[player.userID] = set = new HashSet<string>();
            var name = PcSlot(id) + ".Focus";
            if (!on) { if (set.Remove(id)) CuiHelper.DestroyUi(player, name); return; }
            if (into == null) CuiHelper.DestroyUi(player, name);
            set.Add(id);
            var c = into ?? new CuiElementContainer();
            c.Add(new CuiButton { Button = { Command = "cropcircles.pc.app focus " + id, Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1" }, Text = { Text = "" } }, PcSlot(id), name);
            if (into == null) CuiHelper.AddUi(player, c);
        }
        private void DrawPcApp(BasePlayer player)
        {
            if (pcLocked.Contains(player.userID)) return;   // still on the log-in screen
            var c = new CuiElementContainer();
            var front = CurrentApp(player);
            // taskbar: the start button, then every running app (green line = in front, grey = open behind or minimised)
            var running = PcApps.Where(id => AppState(player, id) != PcApp.Closed).ToList();
            var half = 111 + running.Count * 22;   // logo, search bar, then the running apps
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = $"0.5 {GlassBottom}", AnchorMax = $"0.5 {GlassBottom}", OffsetMin = $"{-half} 0", OffsetMax = $"{half} 36" } }, LaptopUi, PcTaskbarUi);
            Img(c, PcTaskbarUi, "pc_logo_small.png", 12, 6, 24, 24, 36);   // a small copy: Rust shrinks big pictures jaggedly
            Btn(c, PcTaskbarUi, "cropcircles.pc.menu", 6, 0, 36, 36, 36);   // the logo opens the app menu
            // the search bar: click it and type, Enter searches (the pop-up above shows the results)
            var typing = pcMenuEdit.Contains(player.userID); string tq; pcMenuQ.TryGetValue(player.userID, out tq); tq = tq ?? "";
            Img(c, PcTaskbarUi, typing ? "pc_search_on.png" : "pc_search.png", 48, 4, 160, 28, 36);
            if (typing)
                c.Add(new CuiElement
                {
                    Parent = PcTaskbarUi, Name = CuiHelper.GetGuid(),
                    Components =
                    {
                        new CuiInputFieldComponent { Command = "cropcircles.pc.menuq", Text = tq, FontSize = 12, Font = FontRegular, Align = TextAnchor.MiddleLeft, Color = Hex("#F3EFFA"), CharsLimit = 30, Autofocus = true },
                        new CuiNeedsKeyboardComponent(),
                        Rect(78, 4, 124, 28, 36)
                    }
                });
            else
            {
                Txt(c, PcTaskbarUi, tq.Length > 0 ? tq : "Search", 12, FontRegular, TextAnchor.MiddleLeft, tq.Length > 0 ? ColText : ColMuted, 78, 4, 124, 28, 36);
                Btn(c, PcTaskbarUi, "cropcircles.pc.menu search", 48, 4, 160, 28, 36);
            }
            for (var i = 0; i < running.Count; i++)
            {
                var id = running[i]; var x = 216 + i * 44;
                AppIconEl(c, PcTaskbarUi, id, Rect(x + 6, 5, 26, 26, 36));
                Btn(c, PcTaskbarUi, "cropcircles.pc.app taskbar " + id, x, 0, 38, 36, 36);
                var on = id == front;
                c.Add(new CuiPanel { Image = { Color = on ? "0.608 0.890 0.227 1" : "0.66 0.62 0.72 1" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = on ? $"{x + 12} 2" : $"{x + 15} 2", OffsetMax = on ? $"{x + 26} 4" : $"{x + 23} 4" } }, PcTaskbarUi);
            }
            UiSend(player, "pc", PcTaskbarUi, c);
            // the open windows, back to front. Windows already up keep their place while they're in the wanted order from
            // the back (a window that comes to the front is the only one drawn again); anything after that is drawn new.
            var want = PcZ(player).Where(id => AppState(player, id) == PcApp.Open).ToList();
            List<string> shown; if (!pcShown.TryGetValue(player.userID, out shown)) shown = new List<string>();
            int keep = 0, pos = 0;
            while (keep < want.Count) { var at = shown.IndexOf(want[keep], pos); if (at < 0) break; pos = at + 1; keep++; }
            foreach (var id in shown)
                if (want.IndexOf(id) < 0 || want.IndexOf(id) >= keep)
                {
                    CuiHelper.DestroyUi(player, PcSlot(id)); UiForget(player, PcFrame(id), true);
                    HashSet<string> fs; if (pcFocus.TryGetValue(player.userID, out fs)) fs.Remove(id);
                }
            var fresh = new CuiElementContainer();
            for (var i = 0; i < want.Count; i++)
            {
                var id = want[i];
                if (i < keep)
                {   // stays where it is: drawn again in place only if it looks different; its cover follows the focus
                    DrawPcWindow(player, id);
                    HashSet<string> fs; var has = pcFocus.TryGetValue(player.userID, out fs) && fs.Contains(id);
                    if (has != (id != front)) PcFocusCover(player, id, id != front);
                    continue;
                }
                const float dx = 0f, dy = 0f;   // every window opens centred
                fresh.Add(new CuiElement { Parent = LaptopUi, Name = PcSlot(id), Components = { new CuiRectTransformComponent { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = $"{F(-406 + dx)} {F(-231.5f + dy)}", OffsetMax = $"{F(406 + dx)} {F(264.5f + dy)}" } } });
                var w = new CuiElementContainer(); DrawWindow(w, player, id, id == front);
                UiChanged(player, "pc", PcFrame(id), UiSig(w));
                if (id == "dealer") dealerDrawn[player.userID] = Time.realtimeSinceStartup;
                fresh.AddRange(w);
                if (id != front) PcFocusCover(player, id, true, fresh);
            }
            if (fresh.Count > 0) CuiHelper.AddUi(player, fresh);
            pcShown[player.userID] = want;
            if (startShown.Contains(player.userID)) DrawPcMenu(player);   // the search pop-up follows the logo and search bar (and stays on top)
        }

        // Redraws one app's window in its place (its stacking stays the same).
        private readonly Dictionary<ulong, float> dealerDrawn = new Dictionary<ulong, float>();   // when Toke Browser was last drawn
        private void DrawPcWindow(BasePlayer player, string id)
        {
            if (!AppOpen(player, id)) return;
            var c = new CuiElementContainer();
            DrawWindow(c, player, id, id == CurrentApp(player));
            if (!UiChanged(player, "pc", PcFrame(id), UiSig(c))) return;   // looks the same as what's up: nothing sent
            if (id == "dealer") dealerDrawn[player.userID] = Time.realtimeSinceStartup;
            UiForget(player, PcFrame(id));   // the parts inside it are new too
            CuiHelper.DestroyUi(player, PcFrame(id));
            CuiHelper.AddUi(player, c);
            HashSet<string> fs; if (pcFocus.TryGetValue(player.userID, out fs) && fs.Contains(id)) PcFocusCover(player, id, true);   // back on top of it
        }

        private void DrawWindow(CuiElementContainer c, BasePlayer player, string app, bool front)
        {
            var frame = PcFrame(app);
            c.Add(new CuiElement { Parent = PcSlot(app), Name = frame, Components = { new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" } } });
            Img(c, frame, "pc_window.png", 0, 0, 812, 496, 496);
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = "14 14", OffsetMax = $"{F(14 + ContentW)} {F(14 + ContentH)}" } }, frame, PcContent(app));
            // title bar: icon, name, minimise and close
            var bar = frame + ".Bar";
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = "0 -32", OffsetMax = "0 0" } }, frame, bar);
            AppIconEl(c, bar, app, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = "12 7", OffsetMax = "30 25" });
            c.Add(new CuiElement { Parent = bar, Name = CuiHelper.GetGuid(), Components = { new CuiTextComponent { Text = AppTitle(app), FontSize = 12, Font = FontBold, Align = TextAnchor.MiddleLeft, Color = ColText }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "0 1", OffsetMin = "38 0", OffsetMax = "338 0" } } });
            var cmds = new[] { "min", "close" };
            for (var i = 0; i < 2; i++)
                c.Add(new CuiButton { Button = { Command = $"cropcircles.pc.app {cmds[i]} {app}", Color = "0 0 0 0" }, RectTransform = { AnchorMin = "1 0", AnchorMax = "1 1", OffsetMin = $"{-92 + i * 46} 0", OffsetMax = $"{-46 + i * 46} 0" }, Text = { Text = "" } }, bar);

            var was = page;
            page = PcContent(app);
            if (app == "wallet") DrawWalletApp(c, player);
            else if (app == "tube") DrawTubeApp(c, player);
            else if (app == "chat") DrawChatApp(c, player);
            else
            {
                // Toke Browser (a Tor Browser parody): toolbar (back, forward, reload, home, address), then the page:
                // the Toke home page, a search, or the Dealer.net website
                var tv = TokeOf(player);
                var tokeRoot = page;
                var scamHere = MarkScams(player) && IsScamSite(tv.Page);
                AImg(c, page, "toke_bar.png", 'L', 0, 0, 784, 40);   // the toolbar: a rounded theme box
                TTint(c, "tube_prev.png", tv.Back.Count > 0 ? TText : TLine, 'L', 14, 14, 12, 12);
                TTint(c, "tube_next.png", tv.Fwd.Count > 0 ? TText : TLine, 'L', 40, 14, 12, 12);
                TTint(c, "tube_reload.png", TText, 'L', 64, 12, 16, 16);
                TTint(c, "tube_home.png", TText, 'L', 90, 12, 16, 16);
                TokeBtn(c, "back", 'L', 6, 6, 28, 28); TokeBtn(c, "fwd", 'L', 32, 6, 28, 28);
                c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.pc.app reload dealer", Color = "0 0 0 0" }, RectA('L', 58, 6, 28, 28) } });
                TokeBtn(c, "go home", 'L', 84, 6, 28, 28);
                AImg(c, page, scamHere ? "addr_bar_scam.png" : "addr_bar.png", 'L', 118, 5, 570, 30);
                if (scamHere) TT(c, "Potential scam", 12, true, TextAnchor.MiddleRight, "#FF5A5A", 'L', 540, 6, 136, 28);
                AImg(c, page, tv.Page == "dealer" ? DealerFavicon() : tv.Page == "guns" ? "site_armory.png" : tv.Page == "robbin" ? "site_robbin.png" : tv.Page == "hitman" ? "site_hitman.png" : tv.Page == "stakes" ? "site_stakes.png" : SeizedIndex(tv.Page) >= 0 ? $"seized_{SeizedIndex(tv.Page)}.png" : "app_toke.png", 'L', 132, 12, 16, 16);
                // the address bar can be typed in: an address goes there, anything else is searched
                var addr = tv.Page == "dealer" ? "silkroad.onion" : tv.Page == "guns" ? "armory.onion" : tv.Page == "robbin" ? "robbinhood.onion" : tv.Page == "hitman" ? "timetokill.onion" : tv.Page == "stakes" ? "highstakes.onion" : tv.Page == "search" ? $"duckduckdank.onion/?q={tv.Query}" : SeizedIndex(tv.Page) >= 0 ? SeizedSites[SeizedIndex(tv.Page)][1] : "about:toke";
                if (tv.Edit == "addr")   // clicked: an empty box with the cursor in it (Enter goes, clicking away puts the address back)
                    c.Add(new CuiElement
                    {
                        Parent = page, Name = CuiHelper.GetGuid(),
                        Components =
                        {
                            new CuiInputFieldComponent { Command = "cropcircles.pc.toke addr", FontSize = 12, Font = FontRegular, Align = TextAnchor.MiddleLeft, Color = Hex(TText), CharsLimit = 80, Autofocus = true },
                            new CuiNeedsKeyboardComponent(),
                            RectA('L', 154, 6, scamHere ? 384 : 520, 28)
                        }
                    });
                else
                {
                    TT(c, addr, 12, false, TextAnchor.MiddleLeft, TText, 'L', 154, 6, scamHere ? 384 : 520, 28);
                    TokeBtn(c, "edit addr", 'L', 150, 6, scamHere ? 388 : 530, 28);
                }
                if (tv.Menu) TPill(c, TChip, 'R', 6, 6, 30, 28);
                TTint(c, "tube_more.png", TText, 'R', 14, 13, 14, 14);
                TokeBtn(c, "menu", 'R', 6, 6, 30, 28);
                if (tv.Page == "dealer")
                {
                    // the Dealer.net website (the sell bar stays at the bottom; the strain list scrolls if it's long)
                    c.Add(new CuiElement { Parent = page, Name = LaptopContentUi, Components = { new CuiImageComponent { Color = "0 0 0 0" }, RectA('S', 0, 41, 0, 395) } });
                    page = LaptopContentUi;
                    DrawDealerSite(c, player);
                }
                else
                {
                    var area = tv.Page == "stakes" ? HsAreaUi : CuiHelper.GetGuid();   // High Stakes redraws its moving parts in here
                    c.Add(new CuiElement { Parent = page, Name = area, Components = { new CuiImageComponent { Color = "0 0 0 0" }, RectA('S', 0, 41, 0, 395) } });
                    page = area;
                    if (tv.Page == "search") DrawTokeSearch(c, tv, MarkScams(player));
                    else if (tv.Page == "guns" && config.GunsEnabled) DrawGunSite(c, player);
                    else if (tv.Page == "robbin" && config.RobbinEnabled) DrawRobbinSite(c, player);
                    else if (tv.Page == "hitman" && config.HitmanEnabled) DrawHitmanSite(c, player);
                    else if (tv.Page == "stakes" && config.HsEnabled) DrawStakesSite(c, player);
                    else if (SeizedIndex(tv.Page) >= 0) DrawSeized(c, SeizedIndex(tv.Page));
                    else DrawTokeHome(c, player);
                }
                if (tv.Menu) { page = tokeRoot; DrawTokeMenu(c, player); }
            }
            page = was;   // (a window behind the front one gets its click-to-front cover from PcFocusCover)
        }

        // The Dealer.net website (inside Toke Browser): the strains you carry and the sell bar.
        private void DrawDealerSite(CuiElementContainer c, BasePlayer player)
        {
            MarketHead(c, "site_silkroad.png", "Silk Road", "anonymous marketplace");
            ATxt(c, page, "Buy clone packs and sell your buds to buyers", 13, FontRegular, TextAnchor.MiddleRight, ColMuted, 'R', 214, 6, 390, 32);
            ScBalanceBox(c, player);
            DrawLaptopStock(c, player);
            string note; sellNotes.TryGetValue(player.userID, out note);
            PcToast(c, page, note);
        }

        // ---------------- Toke Browser ----------------
        // A Tor Browser parody. Opens on its home page (logo, search, favourites); Dealer.net is a favourite. Back / forward / home move between the pages; search always finds Dealer.net.
        private class TokeView { public string Page = "home", Query = ""; public List<string> Back = new List<string>(), Fwd = new List<string>(); public bool Menu; public string Tab = "all"; public string Edit = ""; }
        // Toke's settings (the ⋮ menu): "Mark potential scams" puts a red outline on scam sites (Robbinhood).
        private readonly HashSet<ulong> tokeMarkScams = new HashSet<ulong>();
        private bool MarkScams(BasePlayer p) => tokeMarkScams.Contains(p.userID);
        private static bool IsScamSite(string page) => page == "robbin";
        private readonly Dictionary<ulong, TokeView> tokeView = new Dictionary<ulong, TokeView>();
        private TokeView TokeOf(BasePlayer p) { TokeView v; if (!tokeView.TryGetValue(p.userID, out v)) tokeView[p.userID] = v = new TokeView(); return v; }
        private void TokeBtn(CuiElementContainer c, string cmd, char side, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.pc.toke " + cmd, Color = "0 0 0 0" }, RectA(side, x, y, w, h) } });

        private void DrawTokeHome(CuiElementContainer c, BasePlayer player)
        {
            AImg(c, page, "app_toke.png", 'C', 0, 20, 64, 64);
            ATxt(c, page, "Toke. Privately.", 26, FontMarker, TextAnchor.MiddleCenter, Hex(TText), 'C', 0, 88, 500, 36);
            TT(c, "You're connected to the Toke network.", 12, false, TextAnchor.MiddleCenter, TMuted, 'C', 0, 124, 500, 18);
            TokeSearchBox(c, 'C', 0, 156, 420, TokeOf(player).Edit == "home");
            TT(c, "Search with DuckDuckDank", 10, false, TextAnchor.MiddleCenter, TMuted, 'C', 0, 194, 420, 16);
            var favs = new List<string[]> { new[] { "dealer", DealerFavicon(), "silkroad.onion" } };
            if (config.GunsEnabled) favs.Add(new[] { "guns", "site_armory.png", "armory.onion" });
            if (config.RobbinEnabled) favs.Add(new[] { "robbin", "site_robbin.png", "robbinhood.onion" });
            if (config.HitmanEnabled) favs.Add(new[] { "hitman", "site_hitman.png", "timetokill.onion" });
            if (config.HsEnabled) favs.Add(new[] { "stakes", "site_stakes.png", "highstakes.onion" });
            TT(c, "Favourites", 13, true, TextAnchor.MiddleLeft, TText, 'C', 0, 226, Mathf.Max(420f, favs.Count * 132f - 12f), 20);   // lined up with the row
            for (var i = 0; i < favs.Count; i++)
            {
                var x = -66f * (favs.Count - 1) + i * 132f;   // centred row, 132 apart
                AImg(c, page, MarkScams(player) && IsScamSite(favs[i][0]) ? "fav_box_scam.png" : "fav_box.png", 'C', x, 252, 120, 84);
                AImg(c, page, favs[i][1], 'C', x, 264, 32, 32);
                TT(c, favs[i][2], 12, true, TextAnchor.MiddleCenter, TText, 'C', x, 304, 120, 18);
                TokeBtn(c, "go " + favs[i][0], 'C', x, 252, 120, 84);
            }
        }

        // DuckDuckDank: the Toke sites that match what you typed, best match first. Each word of the search (even one
        // letter) counts when it starts one of a site's keywords (or the other way round, for words of 3+ letters).
        private static readonly Dictionary<string, string[]> SiteWords = new Dictionary<string, string[]>
        {
            { "dealer", new[] { "silk", "road", "silkroad", "weed", "bud", "buds", "clone", "clones", "seed", "seeds", "strain", "kush", "grow", "sell", "drug", "drugs", "market", "dealer" } },
            { "guns", new[] { "armory", "armoury", "gun", "guns", "weapon", "weapons", "rifle", "pistol", "ak", "smg", "shotgun", "ammo", "bullet", "mp5", "lr", "bolt", "thompson", "revolver" } },
            { "robbin", new[] { "robbinhood", "robinhood", "robin", "robbin", "coin", "coins", "crypto", "convert", "sc", "scrapcoin", "bitcoin", "trade", "cash", "money", "scrap" } },
            { "hitman", new[] { "time", "kill", "timetokill", "hit", "hitman", "bounty", "contract", "contracts", "assassin", "murder" } },
            { "stakes", new[] { "high", "stakes", "highstakes", "crash", "gamble", "gambling", "bet", "bets", "betting", "casino", "multiplier", "luck", "win" } },
        };
        // Seized sites (name, address, description, search words, title): long-gone darknet markets and made-up ones, with made-up onion addresses (the real format, pointing nowhere;
        // from gen/seized_sites.py). They turn up in searches; opening one shows the FIB's seizure page.
        private static readonly string[][] SeizedSites =
        {
            new[] { "AlphaBay", "bxrzghbu7biv3rhvrjgq7l6gp7azfcanjtiarh2bbmmz5n36ic44l55n.onion", "The biggest market on the network. Weed, guns and stolen logins, all paid in ScrapCoin.", "market drugs weed guns alpha bay", "Anonymous marketplace" },
            new[] { "Hansa Market", "an7xsbj426mcqnvcqjjcwgz4dmpoepjsofoy3l5qgwvtiizoc77hh77v.onion", "Fast-growing market with escrow on every order. Thousands of vendors.", "market drugs weed hansa escrow", "Anonymous marketplace" },
            new[] { "Dream Market", "hqqrrfs2yarjhgkiiqwxk7ggdi4j3ievqewijigg4gl2caouucwqjrqc.onion", "Long-running market for buds, clones and seeds. Trusted vendors only.", "market drugs weed buds clones seeds dream", "Anonymous marketplace" },
            new[] { "Wall Street Market", "yzukvnvw5i3iuwsrr436zdcoyaqakrmswoy5wgofjy3klipt7nt4wjzs.onion", "Premium vendors, multisig escrow, no questions asked.", "market drugs weed wall street", "Premium marketplace" },
            new[] { "Agora", "da5h5gp4uwplkcrhz45kx5exquq22v23gze4ov2ccohtv6xfdvfzuozg.onion", "Weed, gear and guides. Been around since forever.", "market drugs weed agora gear", "Classic marketplace" },
            new[] { "Evolution", "5taguceu5fz32p53xezjdvafjkcauwq7ye6yxempzfjiuspfghoxwv47.onion", "Market and forum in one. Low fees, fast payouts.", "market drugs weed evolution forum", "Market and forum" },
            new[] { "Sheep Marketplace", "6dlcjmveyao4exkumkbfrbrczbb2txmtbi3ipevq3wmkniyhvpuffs6b.onion", "Simple, cheap, no vendor bond. Buy anything.", "market drugs weed sheep", "Cheap marketplace" },
            new[] { "Black Market Reloaded", "7lvb4jv3nlprxbvgb7yslyiecafz7rghvpfj4lwszjuerl3mx2kgbfvb.onion", "Old-school market for guns and gear.", "market guns weapons gear black reloaded", "Guns and gear" },
            new[] { "Silk Road 2.0", "fmf4ekxwv34amk4dkufu5u72g3knovb3t72reifiw5palbx3th6jp553.onion", "Same camel, new owners. Definitely not a honeypot.", "market drugs weed silk road silkroad camel", "The original is back" },
            new[] { "Empire Market", "uljbu7ln56o7f7dk27h4ztqtz3pi3web5fihnd7zesrmsmxtsdvxk6gi.onion", "Clean layout, huge catalogue, auto-shop vendors.", "market drugs weed empire", "Anonymous marketplace" },
            new[] { "Hydra Market", "6xsnkihyaehovf5lgkvdkipm5c7bgvx25ksb3y2a22tfdkxbw2uil25p.onion", "Dead drops all over the island. Pick up your order in the bushes.", "market drugs weed hydra drops", "Dead-drop market" },
            new[] { "Genesis Market", "6bk5jhbtnvg5rrybc6plofmhj5ghcuytzv2v2vwzj6hi3ys2qztoveal.onion", "Stolen logins and bot fingerprints, sold by the thousand.", "market logins accounts genesis bots", "Account shop" },
            new[] { "DarkMarket", "csxwa2pa2e3ta5n73g2cgu4wdiujjgvecirkkw77mbl3g73cn66prlsz.onion", "The biggest market after AlphaBay. Weed, pills and coin.", "market drugs weed dark coin", "Anonymous marketplace" },
            new[] { "Nucleus Market", "mgpafcm5ggslvsow33k3hotombkg3uqi6vtban47tmqfighyy3mefgow.onion", "Stable, cheap and always online. Probably.", "market drugs weed nucleus", "Anonymous marketplace" },
            new[] { "Abraxas", "ax45tphzq4667bbuyw2afmz6sjlulywkziypkrxioad27xpg7shd7jlc.onion", "Weed and wax from top-rated growers.", "market drugs weed abraxas wax grow growers", "Grower marketplace" },
            new[] { "Pandora", "xrk7oevrxrxqat67uehfoarr35hnmr7eci6xgd7n62gcnkw6ii46oggx.onion", "Open market for anything legal and very much not.", "market drugs weed pandora", "Open marketplace" },
            new[] { "Outlaw Market", "runq4ljnioqyzd2nstj6tcqcjwhpczpnjyexuwx55f5umtgj2yz6hyhb.onion", "Guns, ammo and armour, shipped to your base.", "market guns weapons ammo armour outlaw", "Weapons marketplace" },
            new[] { "Valhalla", "7fpkl2qwsgbb4c5p4muofmjahdebtea5ijbmu7nflc5zrcf3vgsywj2n.onion", "Nordic market with strict vendor rules.", "market drugs weed valhalla", "Nordic marketplace" },
            new[] { "Berlusconi Market", "iwhpmjylpg32ajje2invh3gvg7vln4hvgabfqxv3mr5qtbgqao54gnok.onion", "Clones, buds and guns, straight from Italy.", "market drugs weed guns clones berlusconi", "Italian marketplace" },
            new[] { "Cannazon", "wmfn4ay57eibt4ws3ujixhj5ftkkdqigvzqzt5xsrc47p2xkrdbpukpw.onion", "The Amazon of buds. Next-day dead drops.", "market weed buds cannabis cannazon kush", "Weed only" },
            new[] { "Monopoly Market", "ryvettjr5k7f62tasgywxzpbrz2ifxxxgd3bsel5e3kjcl72wnc233bh.onion", "No wallets, no deposits: pay the vendor directly in SC.", "market drugs weed monopoly coin sc", "Walletless marketplace" },
            new[] { "Incognito Market", "thnfqj3qaztdwcb4clpk4kgkggwmh6h72pcxviy4kb7qha6xizrcztzt.onion", "Weed, pills and a free coin mixer.", "market drugs weed incognito coin mixer", "Anonymous marketplace" },
            new[] { "Grams", "k6hxpgbkwhyfn7srewwxkcaiok7m5rghhg2az7giqilybko2yv32zmyd.onion", "The search engine for the dark web. Find any listing.", "search engine grams find", "Search engine" },
            new[] { "Helix", "3epur4qpqoipwtlz5denn5tlwf46uywdbfyfkzguf5nzyyr64jw76fb4.onion", "Send your ScrapCoin in, clean coin comes out.", "coin crypto mixer helix sc bitcoin", "Coin mixer" },
            new[] { "Bitcoin Fog", "j6pm7oxhfsgeqytpr2sroo6vwd3z2b5rtnqnogwfjsln73yq4htfzncf.onion", "The oldest coin mixer on the network.", "coin crypto mixer fog bitcoin sc", "Coin mixer" },
            new[] { "Joker's Stash", "cdzbf6dd2j42q5vjy2uhip2rqvoning3hjnmxi2glqceyasp2g6sq3h3.onion", "Card dumps and fresh logins, by the bundle.", "cards logins dumps joker stash accounts", "Card shop" },
            new[] { "The Hidden Wiki", "ocletowcketcopmtwcjaqymyw6wvpcvbboaeybt4g5nskpwm7m2lgfwr.onion", "A directory of every site on the Toke network. Links updated daily.", "wiki hidden directory links list", "Link directory" },
            new[] { "Deer.io", "76rytberd22hvule2df2iex62vdzbhfjfuz2fln7uc5dlyz46dan5msx.onion", "Open your own market in five minutes.", "shop market deer builder", "Shop builder" },
            new[] { "Tochka", "oa5pojvck3dsbcguimsfsxf4c2jezygds7gn5e6nlwtmsxwo2kc7un4q.onion", "Small market, big reputation. Invite only.", "market drugs weed tochka point", "Anonymous marketplace" },
            new[] { "White House Market", "kiugv65ti33dqt4o64yt77nib7kj4x67pam5emdjr7d6w3xb2fgxpdwe.onion", "No JavaScript, PGP everything, weed by the brick.", "market drugs weed white house privacy pgp", "Privacy-first marketplace" },
            new[] { "Versus Market", "gbglq3napoczw2f4rw3kw4izlelbkewanhlz63diii67w4sqp6jxltcu.onion", "Built by vendors, for vendors.", "market drugs weed versus vendors", "Anonymous marketplace" },
            new[] { "Cannabis Road", "fma2ub2f7ghllcid56ugglnprdp7uemesjzx6t3svkgv77te6djorsbn.onion", "Buds, hash and edibles. Nothing else.", "market weed buds cannabis hash edibles road", "Weed only" },
            new[] { "Apollon Market", "m3fzfuac2usxmo2iffdbynl6qekynlrnusgxg46xroedasyamcciznez.onion", "Low fees, fast escrow, faster exits.", "market drugs weed apollon escrow", "Anonymous marketplace" },
            new[] { "Dark0de", "jqonwxmd6o3udxg7yndszlcdevkvce76idfzhobclzyvjky4aaf5whmu.onion", "Exploits, logins and base raid scripts.", "forum hacking hacker exploits logins dark0de", "Hacker forum" },
            new[] { "ToRReZ", "nbssmlw6kvvkav37hmhf5sywtb34vebsgiusnxxymclsnakfdobtwu3e.onion", "Huge market with a vendor for everything.", "market drugs weed torrez", "Anonymous marketplace" },
            new[] { "Bohemia", "ed5pd4wmqcnlgcoqj2dcffmfqlxdyqfqxgct6ch6qdazy25goj3rn7h2.onion", "The newest big market. Moving fast.", "market drugs weed bohemia", "Anonymous marketplace" },
            new[] { "Kush Kingdom", "zcakxwwgcs5vp4xev3g2daesvezgcusuwp4ms37ouvquv2zvfyhxsakp.onion", "Top-shelf OG Kush, Blue Dream and Purple Haze by the box.", "weed kush buds strains kingdom og blue dream purple haze", "Weed only" },
            new[] { "Bud Bazaar", "azpymwsgkextshozhngpevmrpjjmoyolji2aj65w6wzdzrlo4fsgeaan.onion", "Bags to boxes. Bulk discounts on every strain.", "weed buds bazaar bulk bag box", "Weed market" },
            new[] { "Green Thumb Seeds", "jlvkhc47rtegodw6g5z4p3oknnswq2rwjxli2v5xlype57iaedq4kxrm.onion", "Rare seeds and clone packs. Ships to any base.", "seeds seed clones clone grow green thumb", "Seed bank" },
            new[] { "Clone Depot", "rmuyolbxbh6kj44z2yygk3rmkxxro6w6ww7ijyxasuu7gdlowomsnjrd.onion", "100-packs of every strain. Rooted and ready.", "clones clone pack grow depot strains", "Clone shop" },
            new[] { "Planter Pros", "y767t2qe7otgvoiekswh7rx5z3kc5ogmznerigfzmdqwnk42zht7hzza.onion", "Planters, sprinklers and grow lights. Bulk only.", "grow gear planter planters sprinkler lights", "Grow gear" },
            new[] { "Hydro Hut", "5pttz2qqevcjeonffs5fr7jlrooleltzigwbqbazzcbxlqeqp5iep7ik.onion", "Water barrels, purifiers and fertiliser by the tonne.", "grow gear water fertiliser hydro", "Grow gear" },
            new[] { "Sticky Fingers", "ueyimqx2ybxzr7evglrqbnrnylaq476pabgct55xtgr7niblphydrf4u.onion", "The stickiest buds on the island. Ask for the Sour Diesel.", "weed buds sticky sour diesel", "Weed market" },
            new[] { "Northern Lights Express", "r7erhdh4jeywf35sgu4x5uip3jmzccffslg4kfocsgze2lkutlyowcit.onion", "Northern Lights to your door in under ten minutes.", "weed buds northern lights delivery express", "Weed delivery" },
            new[] { "White Widow Wholesale", "ww2j4tnlgx6fq7o6ygugi55wclefelhmazbc7zck7qos7pyqqdb3vhhd.onion", "White Widow by the half box. Vendors only.", "weed buds white widow wholesale", "Weed wholesale" },
            new[] { "Haze Harbour", "mlrkidvj2zya3gqtcn5ob4asji55b54rwq5kdt4wiujbk4zcb6fqv5tp.onion", "Purple Haze shipped by boat to the harbour.", "weed buds purple haze harbour boat", "Weed market" },
            new[] { "Dank Depot", "jbqo76jsbodzi5juqy6t4hsofahjv5hv4wv3kcvumoxe62c5phtdiklz.onion", "Every strain, every size, every day.", "weed buds dank depot strains", "Weed market" },
            new[] { "Ganja Grotto", "yjxyz5c3lpoyg7bepnz427iwmvnlhsrkrrspmukdgouc4xgsqr5b5akb.onion", "Cave-grown buds. Very dark, very green.", "weed buds ganja grotto cave", "Weed market" },
            new[] { "The Dispensary", "5i635sta6zer3hnkdzb2yagdru4sffa6sgzaugzzjkc5746amtdtdfp6.onion", "Medical-grade buds. No prescription needed.", "weed buds dispensary medical", "Weed shop" },
            new[] { "Rolling Papers Co", "giyevc5xad27ls423wq3nb4dcbiptjuxjajqwqicj4vmh2xcoah3nfe2.onion", "Papers, grinders and pipes for the true connoisseur.", "gear papers grinder pipe rolling smoking", "Smoking gear" },
            new[] { "Iron Sights", "i6ixljexrqxwash4bbz6agtavwqdjzymu5dgdoxek2df756j6bi666kc.onion", "AKs, LRs and bolties. Fully kitted.", "guns weapons ak lr bolt rifle iron sights", "Gun shop" },
            new[] { "Trigger Happy", "lyhyasffs3z6m4mjuemkgeo6eiiktvsqctnphsa5rqovtm2uonybqpp2.onion", "Pistols and SMGs for the budget raider.", "guns weapons pistol smg trigger", "Gun shop" },
            new[] { "Ammo Dump", "zlllf4g2bscl4fk4z7k76krbzonod42f3tmu7ysfmskaxxle3pdyzu5l.onion", "5.56, pistol ammo and shotgun shells by the crate.", "ammo ammunition bullets shells dump guns", "Ammo shop" },
            new[] { "Boomstick Bros", "apy4d5w35qrintz6lgio4lkpfbuq3tg6sp52miyjoljn4xpntpfhfklt.onion", "Double barrels and pump shotguns. Room clearers.", "guns weapons shotgun pump double boomstick", "Shotgun shop" },
            new[] { "Rocket Rodeo", "giy7qsybxwkg6rmt42uh5ayxhn6jkptiujdbhdprq2wm5xs65ieq3yzq.onion", "Rockets, C4 and satchels. Bring a wallet.", "raid rockets c4 satchels explosives boom", "Raid supplies" },
            new[] { "Satchel Shack", "ypity37w6uo23id4s5s74obmwq6kuxgccyjaedpvbdnhsjyhjqncxffj.onion", "Homemade satchels and beancans. Results may vary.", "raid satchels beancans explosives", "Raid supplies" },
            new[] { "Armour Outlet", "sr7dml3djl5yef2mlzsjwibfoo3f6u4ngkqhuvrxxaa7gfcuozv2l7o5.onion", "Metal facemasks and chestplates. Hazmat on sale.", "armour armor facemask chestplate hazmat", "Armour shop" },
            new[] { "Raid Crew For Hire", "wumby7prfkywfgdukeswqadqhrz6wybyzt5dyuimobnyuxotlgyyt236.onion", "We raid any base for a cut of the loot.", "raid service crew hire base", "Raid service" },
            new[] { "Base Builders", "rtpbh4xyf42sq2va46kllspzf4qny3iyj4h6d64hkbjiejgf53eklspr.onion", "Bunkers, compounds and honeycomb on demand.", "base building builders bunker compound honeycomb", "Building service" },
            new[] { "Door Camper Collective", "3wkca7e5awzyy2ip3fhe6oq5iqxwvnimnew6cqwgx2elllpi4zz3awri.onion", "We sit outside their door so you don't have to.", "door camper camping service", "Camping service" },
            new[] { "Roof Campers Inc", "h447rx5nmomt22yq3p3isyazybb5p3nti5g4jnsddlttr3fomfhti5e4.onion", "Roof camping as a service. Bring snacks.", "roof camper camping service", "Camping service" },
            new[] { "Scrap Wash", "532gozejufggqotp4wvqlf4psjywa545ijurj5ooihh3pmtlkg6iy57x.onion", "Dirty scrap in, clean scrap out. Small fee.", "scrap launder laundering wash", "Scrap laundering" },
            new[] { "Coin Tumbler", "fgbxyphvi7ncfpgf3lpd546nbycmlmdfmdus47a52uklu2ysg6u3vxug.onion", "Tumbles your SC until nobody knows whose it was.", "coin crypto mixer tumbler sc", "Coin mixer" },
            new[] { "ScrapCoin Doubler", "5zontgt2ksbssriichkwsrevpukstjmrdcqpmznfonz3ugzlwmbcsakn.onion", "Send 10 SC, get 20 back. Guaranteed. Totally real.", "coin crypto doubler sc scam double", "Coin doubler" },
            new[] { "Satoshi Swap", "3n25fgpfneopcl6wncocf7iztzovuzygxfcj73xsl3higxzw6roy475q.onion", "Swap SC for scrap at the best rates on Toke.", "coin crypto exchange swap sc scrap", "Coin exchange" },
            new[] { "Cold Wallet Co", "3xwpq6h6nqdj4fqjh7y5xqgokaem6kkyldkilzss4ya3f7gltwv776wb.onion", "Store your SC offline. Lose the key, lose the coin.", "coin crypto wallet cold sc", "Coin wallet" },
            new[] { "Pump And Dump Club", "jnnxkvnoezh2fpfhrqnpu6swnjnvnsounztmjfi6uwevqyomjbs7yhgk.onion", "We tell you what to buy. You buy it. We sell it.", "coin crypto signals pump dump sc", "Coin signals" },
            new[] { "Lucky Lootbox", "6wkmaq6lk5qzdaweoqeaw36whtntfyi3iva7rbojfhu5psoqipswriaz.onion", "Spin the box, win a rocket launcher. Or a rock.", "gambling gamble lootbox casino spin", "Gambling" },
            new[] { "Bandit Casino", "egqpfhlfzrpwgupvxjbqf4l5cwpqmac2zwfz35ulza3vgwi4yyu7657f.onion", "The wheel, the blackjack table and the slots. Bandit Camp rules.", "gambling gamble casino bandit wheel blackjack slots", "Gambling" },
            new[] { "Scrap Slots", "is5echw5km7awah5hikwgd6uun6quyi4jwxxq7ilbv6cmzwmtrixahcn.onion", "Pull the lever, lose your scrap. The house always wins.", "gambling gamble slots scrap casino", "Gambling" },
            new[] { "Bet The Base", "e3rxgxuv4kez6go4n5slku4y3shxyfpedzpba2mabedxry2n2shz4g2e.onion", "Wager your whole base on a coin flip.", "gambling gamble bet base coin flip", "Gambling" },
            new[] { "Fake ID Factory", "rxk2jjlj5lepilrzu4yasbasmyr5l7wbp7jclhyd7po4jgglrv7ftsmd.onion", "New name, new face, new sleeping bag.", "fake id ids identity", "Fake IDs" },
            new[] { "Account Locker", "lqkeiyxuuiy7pjcvyglj4nfnsmjynd5gefwywrkdhwvc4nw2enn4dp4x.onion", "Aged accounts with 10,000 hours. Instant delivery.", "accounts logins shop aged", "Account shop" },
            new[] { "Aimbot Alley", "qee3x5vz3zcfip4z6bdnshr2bjyt4ftovuuziid4qhtfmywlpcpp5cvc.onion", "Aim assist, wallhacks and recoil scripts. Undetected*.", "cheats aimbot hacks scripts wallhack recoil", "Cheat shop" },
            new[] { "Script Kiddies", "3ihzxexkf3vqevbqjm65krzgayketfd3cdcbaxssriqixpt4zvt2rv4n.onion", "Ask for a script, get a virus. Free of charge.", "forum hacking hacker scripts kiddies", "Hacker forum" },
            new[] { "Zero Day Zone", "4ylors6qw6ieew7meftqjelsq3wmnc77rsej673pneghgh5e4yrctvep.onion", "Fresh exploits every wipe. Admins hate us.", "exploits hacking zero day zone", "Exploit market" },
            new[] { "Leak Lounge", "e2kuk7s3pa5t7ohi7xpxk5xhghvowqo7h7i5uybf2nz7z3yt4ol63uhp.onion", "Base codes, stash locations and admin passwords.", "leaks forum codes stash passwords lounge", "Leak forum" },
            new[] { "Code Lock Crackers", "yoikwj2g5uoy7lsnktzynadztiemkma3cvmmisijx5loymibs3c6b7v7.onion", "We crack any four-digit code lock. Eventually.", "code lock crack crackers lockpick service", "Lockpicking service" },
            new[] { "Stash Finders", "ool3peuwn3sbzogylbabp54k5d7rgpphkflmztblyem2rujqpgefpzh3.onion", "Hidden stashes found and emptied for 50/50.", "stash finders service loot", "Stash service" },
            new[] { "Heli Hunters", "4uhjr4u4vhefam24sxulnwgahph7xsvc5mufwudruohdrpc3ya5gs4xd.onion", "We take down the Patrol Helicopter so you can loot it.", "heli helicopter hunters mercenaries", "Mercenaries" },
            new[] { "Bradley Busters", "xuvhrsoj76uqzq5rdqo5wsqvdmrqgu2nzjvsxwqnondik5arxajjeu5z.onion", "Launch Site cleared, Bradley crates yours.", "bradley launch site mercenaries busters", "Mercenaries" },
            new[] { "Oil Rig Ops", "v3rbkggvxhokqq3msqi2g6f5wul2qnvd2i26qinuyqybvzo65sa5zhju.onion", "Large Oil Rig run, locked crate guaranteed.", "oil rig mercenaries crate ops", "Mercenaries" },
            new[] { "Cargo Ship Pirates", "vxanjbpyitnmyg777s6fwuij4csyervegatjzd6bz6zoxcytvtwbbn7q.onion", "We board Cargo and bring you the crates.", "cargo ship pirates mercenaries crates", "Mercenaries" },
            new[] { "Outpost Outlaws", "7rcdsdw3bc6h4biraoiagzvn4n5ll5pkisaj5wz7pacei2mubfqxnsjs.onion", "Banned from Outpost. Still selling.", "outpost outlaws mercenaries", "Mercenaries" },
            new[] { "Bounty Board", "pce4ddb4f2txdocwsvv34srhodslngqfjsnl6abhc3nletvv3zzloeq6.onion", "Post a bounty on anyone. A cheaper Time To Kill.", "bounty contract contracts kill hit", "Contracts" },
            new[] { "Silent Contracts", "b6f5l2dcgkze7e3pncmk4dmc5umwxpqv4bxuokc5ptkry2k2pirhqf5f.onion", "Professional, discreet and very expensive.", "contract contracts kill hit hitman silent", "Contracts" },
            new[] { "Dial-a-Hit", "vfknx7jtgzkzycc33pouwt3x5fn5kq6klpoqd46mgpmv3lmxzvjdixmo.onion", "One call and they're back on the beach.", "contract contracts kill hit hitman dial", "Contracts" },
            new[] { "Besa Mafia", "33vmk4x2ibvbwlay252aiibhiwfdersipaugnccpdlvqtev6hlddijtj.onion", "International hitmen for hire. Payment up front.", "contract contracts kill hit hitman mafia besa", "Contracts" },
            new[] { "Toke Times", "upndcl7sookcgtk2z6gypd4ouhfrgy3h3t4wfl6itij2f6l5o5ucg4sf.onion", "News from the Toke network: raids, seizures and drama.", "news times toke", "News" },
            new[] { "The Daily Puff", "s7ruxzhmeksookip3oph76wtzs7aaxqzw2h25bgykp2yaxuobc7xppub.onion", "The island's favourite tabloid. Mostly gossip.", "news daily puff gossip", "News" },
            new[] { "Wipe Watch", "qoepmwpqukpfnpvsa4afqjvjre54a3pdjgljelpacivmwdr23qvynryd.onion", "Countdown to the next wipe and who's winning this one.", "news wipe watch countdown", "News" },
            new[] { "Dread", "hglrsrvjtbuoxnee2smnnz2dsazypcwaddg3nodahnr3mdcejsdyft4r.onion", "The front page of the Toke network.", "forum dread reddit community", "Forum" },
            new[] { "The Grow Room", "plwry522mqu7lihnyt2sbxafp43ecyw5gc72xphdvlvqlwxlzg4noar5.onion", "Tips, yields and genes. Post your plants.", "forum grow growers genes yields room", "Grower forum" },
            new[] { "Vendor Hub", "d4xhyrhcoflp5dwh5xbryprf7c4c2ha2igoq3c5njiv3chjyjmc2cwxl.onion", "Where vendors meet, complain and scam each other.", "forum vendors vendor hub", "Vendor forum" },
            new[] { "Escrow Express", "ky75w3a2mou5pt76b3huf7vdlo2gh2pamrjqhutcny2lhf2uxd5o2f34.onion", "Trade anything with anyone. We hold the coin.", "escrow service coin trade express", "Escrow service" },
            new[] { "Exit Scam Exchange", "jqblmhdzadia65yffoi7dnwjcsdm644st2jtxt4acdqqyvsqgirou22s.onion", "Deposits open. Withdrawals coming soon.", "coin crypto exchange exit scam sc", "Coin exchange" },
            new[] { "Onion Mail", "3j7z72m4526zxbvrynk7e2sp6atp7onpth5gnn4irxm5k22wqes2hzon.onion", "Anonymous email. Nobody reads it, not even you.", "email mail onion", "Email" },
            new[] { "Secure Drop Box", "3fjv5jurrcvuk7aawpd77z4ugd2fxz5dtezi5kyioahzouj2iqczjfrt.onion", "Drop files, drop names, drop out.", "files drop box secure", "File drop" },
            new[] { "Toke Chat", "zddphm2bcmpdzkjoqtcokfpbmla32ievt5hm7nini6waja2ef67rov4y.onion", "Anonymous chat rooms for every trade.", "chat rooms toke", "Chat" },
            new[] { "The Onion Herald", "kaa2xsc3mrtcin642loq64nx27fpkqy4difltyfj3yy6ytey3truvifa.onion", "All the news that's fit to hide.", "news herald onion", "News" },
            new[] { "Dark Pages", "w4crrjbnvotmvxiqpreqzisfbdo2xbyherispvpkvlhvcyefoymgqhrc.onion", "The phone book of the Toke network.", "directory links pages list", "Link directory" },
            new[] { "Torch", "wxtv6gubujlyk6vqc5muy5a67oba5rsnteyuvd6hy6uijtvtezywahp6.onion", "The oldest search engine on the network. Slow but honest.", "search engine torch find", "Search engine" },
            new[] { "Ahmia", "som22zag35kni57orqrbjq533dbaoeogruitambmp2ixdf4esgdlv7mx.onion", "Search that skips the scams. Mostly.", "search engine ahmia find", "Search engine" },
        };
        private static int SeizedIndex(string page) { int i; return page != null && page.StartsWith("seized:") && int.TryParse(page.Substring(7), out i) && i >= 0 && i < SeizedSites.Length ? i : -1; }
        private static string[] WordsFor(string id) { var i = SeizedIndex(id); return i >= 0 ? SeizedSites[i][3].Split(' ') : SiteWords[id]; }

        private List<string[]> TokeSites()
        {
            var rate = config.RobbinRate.ToString("0.#", CultureInfo.InvariantCulture);
            var all = new List<string[]> { new[] { "dealer", DealerFavicon(), "silkroad.onion", "Silk Road: clones and buyers", "Buy clone packs and sell your buds to buyers." } };
            if (config.GunsEnabled) all.Add(new[] { "guns", "site_armory.png", "armory.onion", "Armory: guns and ammo", "Pay in ScrapCoin. It goes straight to your inventory." });
            if (config.RobbinEnabled) all.Add(new[] { "robbin", "site_robbin.png", "robbinhood.onion", "Robbinhood: convert ScrapCoin to scrap", $"Commission-free crypto. We pay {rate}x for your SC." });
            if (config.HitmanEnabled) all.Add(new[] { "hitman", "site_hitman.png", "timetokill.onion", "Time To Kill: contracts on players", "Put a price on someone's head. Paid in ScrapCoin." });
            if (config.HsEnabled) all.Add(new[] { "stakes", "site_stakes.png", "highstakes.onion", "High Stakes: crash", "Bet ScrapCoin and cash out before it crashes." });
            for (var i = 0; i < SeizedSites.Length; i++)
                all.Add(new[] { "seized:" + i, $"seized_{i}.png", SeizedSites[i][1], SeizedSites[i][0] + ": " + SeizedSites[i][4], SeizedSites[i][2] });
            return all;
        }
        private static string Cap(string t) => string.IsNullOrEmpty(t) ? t : char.ToUpperInvariant(t[0]) + t.Substring(1);
        private List<string[]> TokeFind(string query)
        {
            var words = Regex.Split((query ?? "").ToLowerInvariant(), "[^a-z0-9]+").Where(w => w.Length >= 1).ToList();   // one letter is enough
            return TokeSites()
                .Select((site, i) => new { site, i, score = words.Count(w => WordsFor(site[0]).Any(k => k.StartsWith(w) || (w.Length >= 3 && w.StartsWith(k)))) })
                .Where(x => x.score > 0).OrderByDescending(x => x.score).ThenBy(x => x.i).Select(x => x.site).ToList();
        }

        // a search box (DuckDuckDank): Enter or the button searches what's typed
        // The box only takes the keyboard once it's clicked (and lets go on Enter or clicking away), so the game's own
        // keys, like getting up from the desk, keep working on every screen.
        private void TokeSearchBox(CuiElementContainer c, char side, float x, float y, float w, bool editing)
        {
            TPill(c, TLine, side, x, y, w, 36);
            TPill(c, "#14111A", side, x, y + 1, w - 2, 34);
            TTint(c, "app_search.png", TMuted, side, x - w / 2 + 22, y + 10, 16, 16);
            if (editing)
                c.Add(new CuiElement
                {
                    Parent = page, Name = CuiHelper.GetGuid(),
                    Components =
                    {
                        new CuiInputFieldComponent { Command = "cropcircles.pc.toke find", FontSize = 13, Font = FontRegular, Align = TextAnchor.MiddleLeft, Color = Hex(TText), CharsLimit = 40, Autofocus = true },
                        new CuiNeedsKeyboardComponent(),
                        RectA(side, x - 34, y + 1, w - 140, 34)
                    }
                });
            else TokeBtn(c, "edit home", side, x - 34, y + 1, w - 140, 34);
            TPill(c, TGreen, side, x + w / 2 - 46, y + 4, 84, 28);   // 4 from the edge all round
            TT(c, "Search", 12, true, TextAnchor.MiddleCenter, "#12200A", side, x + w / 2 - 46, y + 4, 84, 28);
            TokeBtn(c, "search", side, x + w / 2 - 46, y + 4, 84, 28);
        }

        // The FIB's seizure page, shown by every seized site.
        private void DrawSeized(CuiElementContainer c, int i)
        {
            // in the browser theme: a rounded dark card, the sites' marker font, red for the bad news
            AImg(c, page, "fib_card.png", 'L', 0, 0, 784, 395);   // the same size as the other sites' pages
            AImg(c, page, "fib_seal.png", 'L', 44, 64, 200, 200);
            ATxt(c, page, "This hidden service", 30, FontMarker, TextAnchor.MiddleLeft, Hex(TText), 'L', 280, 60, 480, 38);
            ATxt(c, page, "has been seized", 30, FontMarker, TextAnchor.MiddleLeft, Hex("#FF5A5A"), 'L', 280, 98, 480, 38);
            ATxt(c, page, $"The Federal Investigation Bureau (FIB) has seized {SeizedSites[i][0]} as part of a coordinated law enforcement action against markets on the Toke network.", 14, FontRegular, TextAnchor.UpperLeft, Hex(TText), 'L', 280, 150, 470, 60);
            ATxt(c, page, "Operation Sticky Fingers. Every order, wallet and message on this server is now in our hands.", 12, FontRegular, TextAnchor.UpperLeft, Hex(TMuted), 'L', 280, 216, 470, 36);
            APanel(c, page, TLine, 'L', 1, 300, 782, 1);
            TT(c, "Crop Circles Server Police  ·  Toke Network Task Force  ·  FIB Cyber Division", 12, true, TextAnchor.MiddleCenter, TGreen, 'L', 0, 318, 784, 24);
            TT(c, SeizedSites[i][1], 11, false, TextAnchor.MiddleCenter, TMuted, 'L', 0, 348, 784, 18);
        }

        // Images, Videos and News on DuckDuckDank: a mix picked from the search words (the same search always shows the
        // same things). Images: GrowTube covers and bud pictures; Videos: GrowTube videos (they open in GrowTube); News:
        // made-up headlines from the network's news sites (all seized, so they open the FIB's page).
        private static readonly string[][] TokeNews =
        {
            new[] { "Toke Times", "FIB takes down AlphaBay in dawn raid", "Agents seized the market's servers and every wallet on them. Vendors are moving to Silk Road." },
            new[] { "Toke Times", "ScrapCoin spikes 3x, then crashes", "Traders who bought at the top are now selling at the bottom. Nobody saw it coming, except everyone." },
            new[] { "The Daily Puff", "Local grower's OG Kush wins best bud", "Judges praised its yield, its smell and its owner's very strong base." },
            new[] { "The Daily Puff", "Man raided three times in one night", "\"I put the code lock on the wrong door,\" he told reporters from the beach." },
            new[] { "Wipe Watch", "Wipe day countdown: who's winning?", "Three clans hold the big monuments. Everyone else holds a grudge." },
            new[] { "Wipe Watch", "Biggest base on the server is just a stone hut", "It's 400 stone huts glued together. Raiders say it took 90 rockets." },
            new[] { "The Onion Herald", "Robbinhood users ask where their coin went", "Customers say Robbinhood promised 2x for their SC. Their balances say otherwise." },
            new[] { "The Onion Herald", "Time To Kill: contracts up 300% this wipe", "\"Business is booming,\" says an anonymous spokesperson, from behind a door camper." },
            new[] { "Toke Times", "Bud prices drop as Box orders flood Silk Road", "Buyers are paying less per gram, and growers are planting more planters." },
            new[] { "The Daily Puff", "Scientist on Cargo Ship found growing weed", "The plants were thriving. The scientist was not." },
            new[] { "Wipe Watch", "Oil Rig crate goes missing for the fifth time", "Suspects include every single person on the server." },
            new[] { "The Onion Herald", "Toke Browser adds scam warnings", "Users can now mark potential scams in red. Robbinhood says this is unfair." },
            new[] { "Toke Times", "Armory sells out of rockets before raid night", "Buyers on the Wanted board are paying over the odds for launchers." },
            new[] { "The Daily Puff", "Duck spotted using DuckDuckDank", "The duck searched for \"bread\" and found nothing. Experts say the duck should try weed." },
            new[] { "Wipe Watch", "Patrol helicopter shot down with a bow", "\"It took 412 arrows,\" said the archer. \"Worth it.\"" },
            new[] { "The Onion Herald", "Silk Road 2.0 seized, again", "The FIB says it has seized Silk Road 2.0 for the second time this week." },
        };
        // Made-up results about the seized sites (photos, videos and news), from these templates.
        private static readonly string[] FakePhoto = { "{0} homepage", "{0} vendor page", "{0} logo", "{0} login screen", "{0} listing" };
        private static readonly string[] PhotoKinds = { "home", "vendor", "logo", "login", "listing" };   // photo_<kind>_<0-2>.png
        private static readonly string[] FakeVideo = { "Is {0} legit? (honest review)", "{0} walkthrough for beginners", "{0} got seized?!", "Exit scam story: {0}", "{0} vs Silk Road: which is better?", "I tried {0} for a whole wipe" };
        private static readonly string[] FakeNews = { "FIB seizes {0}", "{0} admins arrested in dawn raid", "{0} goes offline, users panic", "Is {0} coming back?", "{0} vendors move to Silk Road", "Inside the fall of {0}" };
        private static readonly string[] NewsSites = { "Toke Times", "The Daily Puff", "Wipe Watch", "The Onion Herald" };
        // two picks merged: pattern says which list each slot takes from
        private static List<KeyValuePair<bool, int>> TokeMix(List<int> a, List<int> b, string pattern, int total)
        {
            var o = new List<KeyValuePair<bool, int>>(); int ia = 0, ib = 0;
            for (var k = 0; k < total; k++)
            {
                var fromA = pattern[k % pattern.Length] == 'a';
                if (fromA && ia < a.Count) o.Add(new KeyValuePair<bool, int>(true, a[ia++]));
                else if (ib < b.Count) o.Add(new KeyValuePair<bool, int>(false, b[ib++]));
            }
            return o;
        }

        private static List<int> TokeShuffle(string query, string tab, int n)
        {
            var seed = 7;
            foreach (var ch in (query ?? "").ToLowerInvariant() + tab) seed = (seed * 31 + ch) % 65521;
            var order = Enumerable.Range(0, n).ToList();
            for (var i = n - 1; i > 0; i--) { seed = (seed * 75 + 74) % 65537; var j = seed % (i + 1); var t = order[i]; order[i] = order[j]; order[j] = t; }
            return order;
        }
        private void DrawTokeTab(CuiElementContainer c, TokeView v)
        {
            var outer = page; var list = CuiHelper.GetGuid();
            var h = v.Tab == "images" ? 5 * 124f : v.Tab == "videos" ? 12 * 86f : 16 * 74f;
            c.Add(new CuiElement
            {
                Parent = page, Name = list,
                Components =
                {
                    new CuiImageComponent { Color = "0 0 0 0" },
                    new CuiScrollViewComponent
                    {
                        Vertical = true, Horizontal = false, MovementType = UnityEngine.UI.ScrollRect.MovementType.Clamped, Inertia = true, DecelerationRate = 0.2f, ScrollSensitivity = 24f,
                        ContentTransform = new CuiRectTransform { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = $"0 {F(-Mathf.Max(303f, h + 8f))}", OffsetMax = "0 0" },
                        VerticalScrollbar = new CuiScrollbar { Size = 6f, AutoHide = true, HandleColor = Hex("#4A4458"), HighlightColor = Hex("#5C5570"), PressedColor = Hex("#6E6684"), TrackColor = Hex("#1A1621") }
                    },
                    RectA('L', 0, 88, 784, 307)
                }
            });
            page = list;
            var ns = SeizedSites.Length;
            if (v.Tab == "images")
            {
                // the seized sites' pictures (dark web only), 4 across
                var strains = config.Strains.Where(st => st != null && !string.IsNullOrEmpty(st.BudIcon)).ToList();
                var mix = TokeMix(new List<int>(), TokeShuffle(v.Query, "images2", ns).Take(20).ToList(), "b", 20);
                for (var k = 0; k < mix.Count; k++)
                {
                    var x = 68f + (k % 4) * 170f; var y = 8f + (k / 4) * 124f; var i = mix[k].Value;
                    if (!mix[k].Key)
                    {
                        // a screenshot for the caption (homepage, vendor page, login, listing; "logo" is the big icon),
                        // with the site's icon in its corner
                        var kind = (i + k) % FakePhoto.Length;
                        if (kind == 2) { AImg(c, page, "photo_logo.png", 'L', x, y, 160, 90); AImg(c, page, $"seized_{i}.png", 'L', x + 56, y + 21, 48, 48); }
                        else
                        {
                            AImg(c, page, $"photo_{PhotoKinds[kind]}_{i % 3}.png", 'L', x, y, 160, 90);
                            AImg(c, page, $"seized_{i}.png", 'L', x + 6, y + 6, 16, 16);
                        }
                        TT(c, string.Format(FakePhoto[(i + k) % FakePhoto.Length], SeizedSites[i][0]), 11, false, TextAnchor.UpperLeft, TText, 'L', x, y + 94, 160, 28);
                        TokeBtn(c, "go seized:" + i, 'L', x, y, 160, 120);
                    }
                    else if (i < TubeVideos.Length)
                    {
                        AImg(c, page, TubeVideos[i].Cover, 'L', x, y, 160, 90);
                        TT(c, TubeVideos[i].Title, 11, false, TextAnchor.UpperLeft, TText, 'L', x, y + 94, 160, 28);
                        TokeBtn(c, "tube " + i, 'L', x, y, 160, 120);
                    }
                    else
                    {
                        var st = strains[i - TubeVideos.Length];
                        APanel(c, page, TChip, 'L', x, y, 160, 90);
                        AImg(c, page, st.BudIcon, 'L', x + 50, y + 15, 60, 60);
                        TT(c, $"{st.Name} buds", 11, false, TextAnchor.UpperLeft, TText, 'L', x, y + 94, 160, 28);
                        TokeBtn(c, "go dealer", 'L', x, y, 160, 120);
                    }
                }
            }
            else if (v.Tab == "videos")
            {
                // made-up videos about the seized sites (dark web only)
                var mix = TokeMix(new List<int>(), TokeShuffle(v.Query, "videos2", ns).Take(12).ToList(), "b", 12);
                for (var k = 0; k < mix.Count; k++)
                {
                    var y = 8f + k * 86f; var i = mix[k].Value;
                    if (mix[k].Key)
                    {
                        var vd = TubeVideos[i];
                        AImg(c, page, vd.Cover, 'L', 68, y, 128, 72);
                        TT(c, vd.Len, 10, true, TextAnchor.MiddleRight, TText, 'L', 68, y + 54, 122, 16);
                        TT(c, vd.Title, 15, false, TextAnchor.MiddleLeft, "#8AA8FF", 'L', 208, y + 2, 560, 22);
                        TT(c, $"GrowTube · @CropCirclesTV · {TubeNum(TubeViews(i))} views · {vd.Ago}", 11, false, TextAnchor.MiddleLeft, TMuted, 'L', 208, y + 26, 560, 16);
                        TT(c, vd.Desc, 12, false, TextAnchor.UpperLeft, TText, 'L', 208, y + 44, 560, 30);
                        TokeBtn(c, "tube " + i, 'L', 68, y, 700, 76);
                    }
                    else
                    {
                        var len = $"{3 + (i * 7 + k) % 17}:{(i * 13 + k * 7) % 60:00}";
                        var vk = (i + k) % FakeVideo.Length;   // the thumbnail for that kind of video, the site's icon on it
                        AImg(c, page, $"vid_{vk}.png", 'L', 68, y, 128, 72);
                        if (vk == 4) AImg(c, page, $"seized_{i}.png", 'L', 80, y + 18, 34, 34);   // "vs Silk Road": the site on the left
                        else AImg(c, page, $"seized_{i}.png", 'L', 172, y + 6, 18, 18);
                        TT(c, len, 10, true, TextAnchor.MiddleRight, TText, 'L', 68, y + 54, 122, 16);
                        TT(c, string.Format(FakeVideo[(i + k) % FakeVideo.Length], SeizedSites[i][0]), 15, false, TextAnchor.MiddleLeft, "#8AA8FF", 'L', 208, y + 2, 560, 22);
                        TT(c, $"{SeizedSites[i][0]} · {(i * 37 + k * 11) % 900 + 12}K views · {(i + k) % 6 + 1} days ago", 11, false, TextAnchor.MiddleLeft, TMuted, 'L', 208, y + 26, 560, 16);
                        TT(c, SeizedSites[i][2], 12, false, TextAnchor.UpperLeft, TText, 'L', 208, y + 44, 560, 30);
                        TokeBtn(c, "go seized:" + i, 'L', 68, y, 700, 76);
                    }
                }
            }
            else
            {
                // headlines from the network's news sites, and made-up stories about the seized sites
                var mix = TokeMix(TokeShuffle(v.Query, "news", TokeNews.Length).Take(8).ToList(), TokeShuffle(v.Query, "news2", ns).Take(8).ToList(), "ab", 16);
                for (var k = 0; k < mix.Count; k++)
                {
                    var y = 8f + k * 74f; var i = mix[k].Value;
                    string src, title, text; int site;
                    if (mix[k].Key) { var n = TokeNews[i]; src = n[0]; title = n[1]; text = n[2]; site = Array.FindIndex(SeizedSites, ss => ss[0] == n[0]); }
                    else
                    {
                        src = NewsSites[(i + k) % NewsSites.Length]; site = i;
                        title = string.Format(FakeNews[(i + k) % FakeNews.Length], SeizedSites[i][0]); text = SeizedSites[i][2] + " Or it was, until the FIB showed up.";
                    }
                    var from = Array.FindIndex(SeizedSites, ss => ss[0] == src);
                    TPill(c, TChip, 'L', 68, y + 1, 28, 28);
                    AImg(c, page, from >= 0 ? $"seized_{from}.png" : "site_seized.png", 'L', 74, y + 7, 16, 16);
                    TT(c, $"{src} · {1 + (i * 7 + k) % 23}h ago", 12, true, TextAnchor.MiddleLeft, TText, 'L', 104, y, 400, 16);
                    TT(c, from >= 0 ? "http://" + SeizedSites[from][1].Substring(0, 30) + "…" : "", 11, false, TextAnchor.MiddleLeft, TMuted, 'L', 104, y + 15, 400, 16);
                    TT(c, title, 17, false, TextAnchor.MiddleLeft, "#8AA8FF", 'L', 68, y + 32, 700, 22);
                    TT(c, text, 12, false, TextAnchor.MiddleLeft, TText, 'L', 68, y + 54, 700, 18);
                    if (site >= 0) TokeBtn(c, "go seized:" + site, 'L', 68, y, 700, 72);
                }
            }
            page = outer;
        }

        // Sub-page links under each result (like DuckDuckGo's sitelinks): label and Toke command.
        private List<string[]> SiteLinks(string id)
        {
            var si = SeizedIndex(id);
            if (si >= 0) return new[] { "Login", "Register", "Vendors", "Forum", "Support" }.Select(l => new[] { l, "go " + id }).ToList();
            switch (id)
            {
                case "dealer": return new List<string[]> { new[] { "All listings", "site dealer all" }, new[] { "Wanted (buy orders)", "site dealer wanted" }, new[] { "Clones for sale", "site dealer clones" } };
                case "guns":
                {
                    var l = new List<string[]> { new[] { "All", "site guns all" }, new[] { "Wanted (buy orders)", "site guns wanted" } };
                    l.AddRange(GunList().Select(o => o.Kind ?? "").Where(k => k.Length > 0 && !k.Contains(" ")).Distinct().Take(3).Select(k => new[] { k, "site guns " + k }));
                    return l;
                }
                case "robbin": return new[] { "Convert SC", "Rates", "FAQ", "Support" }.Select(l => new[] { l, "go robbin" }).ToList();
                case "stakes": return new[] { "Play crash", "How it works", "Last rounds" }.Select(l => new[] { l, "go stakes" }).ToList();
                default: return new[] { "Open contracts", "Place a contract", "Rules" }.Select(l => new[] { l, "go hitman" }).ToList();
            }
        }

        // DuckDuckDank's results page, laid out like DuckDuckGo's: logo, search box and tagline; tabs; results on the
        // below (round favicon, name and address, title, snippet).
        private void DrawTokeSearch(CuiElementContainer c, TokeView v, bool markScams)
        {
            AImg(c, page, "ddd_logo.png", 'L', 16, 8, 40, 40);
            TPill(c, TLine, 'L', 68, 8, 452, 40);
            TPill(c, TChip, 'L', 69, 9, 450, 38);
            if (v.Edit == "q")   // clicked: an empty box with the cursor in it
                c.Add(new CuiElement
                {
                    Parent = page, Name = CuiHelper.GetGuid(),
                    Components =
                    {
                        new CuiInputFieldComponent { Command = "cropcircles.pc.toke find", FontSize = 14, Font = FontRegular, Align = TextAnchor.MiddleLeft, Color = Hex(TText), CharsLimit = 40, Autofocus = true },
                        new CuiNeedsKeyboardComponent(),
                        RectA('L', 86, 9, 390, 38)
                    }
                });
            else
            {
                TT(c, v.Query ?? "", 14, false, TextAnchor.MiddleLeft, TText, 'L', 86, 9, 390, 38);
                TokeBtn(c, "edit q", 'L', 70, 9, 406, 38);
            }
            TTint(c, "app_search.png", TText, 'L', 488, 19, 18, 18);
            TokeBtn(c, "search", 'L', 478, 10, 38, 36);
            TT(c, "Private. Protected. Pretty high.", 12, true, TextAnchor.MiddleRight, TMuted, 'R', 12, 14, 240, 28);
            // tabs
            var tabs = new[] { "All", "Images", "Videos", "News" };
            var tx = 68f;
            for (var i = 0; i < tabs.Length; i++)
            {
                var id = tabs[i].ToLowerInvariant(); var on = v.Tab == id; var w = tabs[i].Length * 7f + 16f;
                TT(c, tabs[i], 13, on, TextAnchor.MiddleCenter, on ? TText : TMuted, 'L', tx, 54, w, 24);
                if (on) APanel(c, page, TText, 'L', tx + 4, 78, w - 8, 2);
                TokeBtn(c, "tab " + id, 'L', tx, 54, w, 26);
                tx += w + 8f;
            }
            TT(c, markScams ? "Safe search: on" : "Safe search: off", 12, true, TextAnchor.MiddleRight, markScams ? TGreen : TMuted, 'R', 12, 54, 116, 24);   // on while Mark potential scams is
            APanel(c, page, TLine, 'S', 0, 81, 0, 1);
            if (v.Tab != "all") { DrawTokeTab(c, v); return; }
            var sites = TokeFind(v.Query);
            var top0 = 4f;
            if (sites.Count == 0)
            {
                // nothing found: suggest a few other sites (the real ones first, then some picked from the search words)
                var all = TokeSites();
                var real = all.Where(x => SeizedIndex(x[0]) < 0).ToList();
                var others = all.Where(x => SeizedIndex(x[0]) >= 0).ToList();
                sites = real.Take(2).Concat(TokeShuffle(v.Query, "suggest", others.Count).Take(3).Select(i => others[i])).ToList();
                top0 = 60f;
            }
            // the results column scrolls when there are lots
            var outer = page; var list = CuiHelper.GetGuid();
            c.Add(new CuiElement
            {
                Parent = page, Name = list,
                Components =
                {
                    new CuiImageComponent { Color = "0 0 0 0" },
                    new CuiScrollViewComponent
                    {
                        Vertical = true, Horizontal = false, MovementType = UnityEngine.UI.ScrollRect.MovementType.Clamped, Inertia = true, DecelerationRate = 0.2f, ScrollSensitivity = 24f,
                        ContentTransform = new CuiRectTransform { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = $"0 {F(-Mathf.Max(303f, top0 + sites.Count * 112f))}", OffsetMax = "0 0" },
                        VerticalScrollbar = new CuiScrollbar { Size = 6f, AutoHide = true, HandleColor = Hex("#4A4458"), HighlightColor = Hex("#5C5570"), PressedColor = Hex("#6E6684"), TrackColor = Hex("#1A1621") }
                    },
                    RectA('L', 0, 88, 784, 307)
                }
            });
            page = list;
            if (top0 > 4f)
            {
                TT(c, $"No results for \"{v.Query}\".", 15, true, TextAnchor.MiddleLeft, TText, 'L', 68, 4, 600, 22);
                TT(c, "Nothing on the Toke network matches that. Try these instead:", 12, false, TextAnchor.MiddleLeft, TMuted, 'L', 68, 28, 600, 18);
            }
            for (var i = 0; i < sites.Count; i++)
            {
                var y = top0 + i * 112f; var r = sites[i]; var x = 68f;   // in line with the search bar, with room between results
                if (markScams && IsScamSite(r[0]))
                {
                    AImg(c, page, "scam_result.png", 'L', x - 8, y - 4, 456, 98);
                    TT(c, "Potential scam", 11, true, TextAnchor.MiddleRight, "#FF5A5A", 'L', 300, y, 110, 30);
                }
                TPill(c, TChip, 'L', x, y + 1, 28, 28);
                AImg(c, page, r[1], 'L', x + 6, y + 7, 16, 16);
                TT(c, r[3].Split(':')[0], 12, true, TextAnchor.MiddleLeft, TText, 'L', x + 36, y, 260, 16);
                TT(c, ("http://" + r[2]).Length > 46 ? ("http://" + r[2]).Substring(0, 44) + "…" : "http://" + r[2], 11, false, TextAnchor.MiddleLeft, TMuted, 'L', x + 36, y + 15, 360, 16);
                TT(c, Cap(r[3].Contains(":") ? r[3].Substring(r[3].IndexOf(':') + 2) : r[3]), 17, false, TextAnchor.MiddleLeft, "#8AA8FF", 'L', x, y + 32, 430, 22);
                TT(c, r[4], 12, false, TextAnchor.MiddleLeft, TText, 'L', x, y + 54, 430, 18);
                TokeBtn(c, "go " + r[0], 'L', x, y, 440, 72);
                // its sub-page links
                var lx = x; var links = SiteLinks(r[0]);
                for (var li = 0; li < links.Count; li++)
                {
                    var lw = links[li][0].Length * 5.6f + 2f;
                    TT(c, links[li][0], 12, false, TextAnchor.MiddleLeft, "#8AA8FF", 'L', lx, y + 72, lw + 6, 18);
                    TokeBtn(c, links[li][1], 'L', lx, y + 72, lw, 18);
                    lx += lw;
                    if (li < links.Count - 1) TT(c, "·", 12, true, TextAnchor.MiddleCenter, TMuted, 'L', lx + 4, y + 72, 8, 18);   // between links only
                    lx += 16f;
                }
            }
            page = outer;
        }

        // Armory (a site in Toke Browser): guns and ammo for scrap, straight into your inventory, and buyers' Wanted
        // orders for guns you carry. Laid out like Silk Road: header with your balance, categories, the listings.
        private const string GunListUi = "CropCircles.Laptop.Guns";
        private readonly Dictionary<ulong, string> gunNote = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, float> gunLast = new Dictionary<ulong, float>();
        private readonly Dictionary<ulong, string> gunCat = new Dictionary<ulong, string>();
        // Armory's buy orders: buyers want an item (as many as it's sold in) and pay part of its price; you fill one
        // from your inventory. They expire, and new ones turn up every minute or so.
        private class ArOrder { public int Id; public string Buyer; public string Item; public string Name; public int Amount; public int Price; public float Until; }
        private readonly List<ArOrder> arOrders = new List<ArOrder>();
        private int arNextId = 1;
        private static readonly string[] ArBuyers = { "IronMike", "TriggerHappy", "ScrapBaron", "BoltBoy", "MagDump", "NightOwl", "Rusty", "Sarge", "Deadeye", "Ghost" };
        private static readonly string[] ArVendors = { "Gunsmith", "BlackSmith", "LockStock", "BarrelBros", "OutpostOllie", "MilSurplus" };
        private string ArVendor(GunOffer o) => ArVendors[Mathf.Max(0, GunList().IndexOf(o)) % ArVendors.Length];
        private void ArTopUp()
        {
            var now = Time.realtimeSinceStartup;
            arOrders.RemoveAll(o => o.Until < now);
            var offers = GunList().Where(o => ItemManager.FindItemDefinition(o.Item) != null).ToList();
            if (offers.Count == 0) return;
            while (arOrders.Count < Mathf.Max(0, config.ArOrders))
            {
                var o = offers[UnityEngine.Random.Range(0, offers.Count)];
                arOrders.Add(new ArOrder
                {
                    Id = arNextId++, Buyer = ArBuyers[UnityEngine.Random.Range(0, ArBuyers.Length)], Item = o.Item, Name = o.Name ?? o.Item, Amount = Mathf.Max(1, o.Amount),
                    Price = Mathf.Max(1, Mathf.RoundToInt(o.Price * Mathf.Max(0f, config.ArPay) * UnityEngine.Random.Range(0.9f, 1.1f))), Until = now + UnityEngine.Random.Range(20f, 60f) * 60f
                });
            }
        }

        private List<GunOffer> GunList() => (config.GunOffers ?? new List<GunOffer>()).Where(o => o != null && !string.IsNullOrEmpty(o.Item)).ToList();
        private void DrawGunSite(CuiElementContainer c, BasePlayer player)
        {
            MarketHead(c, "site_armory.png", "Armory", "weapons marketplace");
            ATxt(c, page, "Pay in ScrapCoin. It goes straight to your inventory.", 13, FontRegular, TextAnchor.MiddleRight, ColMuted, 'R', 214, 6, 390, 32);
            ScBalanceBox(c, player);
            var offers = GunList();
            string cat; if (!gunCat.TryGetValue(player.userID, out cat)) cat = "";
            var kinds = offers.Select(o => o.Kind ?? "").Where(k => k.Length > 0).Distinct().ToList();
            if (cat != "" && cat != "wanted" && !kinds.Contains(cat)) cat = "";
            // "Shop by category": All and each type, with how many; click to filter
            var area = CuiHelper.GetGuid();
            c.Add(new CuiElement { Parent = page, Name = area, Components = { new CuiImageComponent { Color = "0 0 0 0" }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "0 0", OffsetMax = "0 -50" } } });
            var was = page; page = area;
            MarketSide(c, "Shop by category");
            ArTopUp();
            var cats = new List<string> { "", "wanted" }; cats.AddRange(kinds);   // All (the default), Wanted, then the types
            for (var i = 0; i < cats.Count && i < 11; i++)
            {
                var y = 32f + i * 22f; var on = cats[i] == cat;
                var n = cats[i] == "wanted" ? arOrders.Count : cats[i] == "" ? offers.Count + arOrders.Count : offers.Count(o => o.Kind == cats[i]);
                if (on) APanel(c, page, TGreen, 'L', 8, y + 4, 3, 12);
                TT(c, cats[i] == "wanted" ? "Wanted (buy orders)" : cats[i] == "" ? "All" : cats[i], 12, on, TextAnchor.MiddleLeft, on ? TGreen : TText, 'L', 18, y, 120, 20);
                TT(c, n.ToString(), 12, false, TextAnchor.MiddleRight, TMuted, 'L', 120, y, 38, 20);
                c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.guns cat " + i, Color = "0 0 0 0" }, RectA('L', 6, y, 158, 22) } });
            }
            // the listings, like Silk Road: what you can do first, buying above selling (guns you can afford, dearest
            // first, then the orders you can fill, best paid first); at the bottom, greyed out, what you can't afford
            // and the orders you can't fill
            var bal = CoinsOf(player); var cur = "SC";   // Toke sites only take ScrapCoin
            var cards = new List<KeyValuePair<float, Action<float, float>>>();
            var buys = new List<KeyValuePair<string, Action<CuiElementContainer>>>();   // BUY buttons, so the countdown can redraw just them
            srSellBtns[player.userID] = buys;
            if (AnyOrderWait(player) > 0 && !sellTickTimers.ContainsKey(player.userID)) NextTick(() => { if (player != null && !sellTickTimers.ContainsKey(player.userID)) StartSellCountdown(player); });
            Action<float, float, ItemDefinition, string, string, string, string, string, bool> card = (x, y, def, title, sub, price, btn, cmd, ok) =>
            {
                AImg(c, page, "sr_card.png", 'L', x, y, 194, 112);
                if (def != null) c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { ItemId = def.itemid }, RectA('L', x + 12, y + 10, 40, 40) } });
                TT(c, title, 13, true, TextAnchor.UpperLeft, TText, 'L', x + 60, y + 10, 126, 34);
                TT(c, sub, 11, false, TextAnchor.MiddleLeft, TMuted, 'L', x + 60, y + 44, 126, 16);
                APanel(c, page, TLine, 'L', x + 12, y + 66, 170, 1);
                TT(c, price, 14, true, TextAnchor.MiddleLeft, ok ? TGreen : TMuted, 'L', x + 12, y + 74, 96, 28);
                if (btn != "BUY")
                {
                    AImg(c, page, ok ? "buy.png" : "buy_off.png", 'L', x + 110, y + 74, 72, 28);
                    TT(c, btn, 13, true, TextAnchor.MiddleCenter, ok ? "#12200A" : TMuted, 'L', x + 110, y + 74, 72, 28);
                    c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = cmd, Color = "0 0 0 0" }, RectA('L', x + 110, y + 74, 72, 28) } });
                    return;
                }
                // BUY: greyed with the seconds left after you buy that listing (its own 10 s timer)
                var grid = page; var name = SrSellBtnUi + ".g" + buys.Count; var okey = "gun:" + cmd.Split(' ').Last();
                Action<CuiElementContainer> draw = cc =>
                {
                    var wait = OrderWait(player, okey); var now = ok && wait <= 0;
                    cc.Add(new CuiElement { Parent = grid, Name = name, Components = { new CuiImageComponent { Color = "0 0 0 0" }, RectA('L', x + 110, y + 74, 72, 28) } });
                    var was2 = page; page = name;
                    AImg(cc, page, now ? "buy.png" : "buy_off.png", 'L', 0, 0, 72, 28);
                    TT(cc, wait > 0 ? $"WAIT {wait}s" : "BUY", wait > 0 ? 11 : 13, true, TextAnchor.MiddleCenter, now ? "#12200A" : TMuted, 'L', 0, 0, 72, 28);
                    cc.Add(new CuiElement { Parent = name, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = cmd, Color = "0 0 0 0" }, RectA('L', 0, 0, 72, 28) } });
                    page = was2;
                };
                buys.Add(new KeyValuePair<string, Action<CuiElementContainer>>(name, draw));
                draw(c);
            };
            if (cat != "wanted")
                for (var i = 0; i < offers.Count; i++)
                {
                    var o = offers[i]; if (cat != "" && o.Kind != cat) continue;
                    var sc = ToSCBuy(o.Price); var ok = bal >= sc; var idx = i; var def = ItemManager.FindItemDefinition(o.Item);
                    cards.Add(new KeyValuePair<float, Action<float, float>>(ok ? 1e5f - sc : 3e6f + sc, (x, y) =>
                        card(x, y, def, o.Name ?? o.Item, $"sold by {ArVendor(o)}", $"{sc} {cur}", "BUY", "cropcircles.guns buy " + idx, ok)));
                }
            if (cat == "" || cat == "wanted")
                foreach (var o in arOrders)
                {
                    var def = ItemManager.FindItemDefinition(o.Item); var oo = o;
                    var ok = def != null && player.inventory.GetAmount(def.itemid) >= o.Amount;
                    var sc = ToSCBuy(o.Price);
                    cards.Add(new KeyValuePair<float, Action<float, float>>(ok ? 2e6f + 1e5f - sc : 4e6f + sc, (x, y) =>
                        card(x, y, def, $"WANTED: {oo.Name}", $"by {oo.Buyer}", $"{sc} {cur}", "SELL", "cropcircles.guns fill " + oo.Id, ok)));
                }
            var sorted = cards.OrderBy(k => k.Key).ToList();
            page = MarketGrid(c, Mathf.Max(1, sorted.Count));
            if (sorted.Count == 0) TT(c, cat == "wanted" ? "No buyers right now. Check back soon." : "Nothing for sale right now.", 14, false, TextAnchor.MiddleCenter, TMuted, 'L', 0, 0, 594, 112);
            for (var k = 0; k < sorted.Count; k++) sorted[k].Value((k % 3) * 205f, (k / 3) * 120f);
            page = was;
            string note;
            if (gunNote.TryGetValue(player.userID, out note)) PcToast(c, page, note);
        }

        // Robbinhood (a site in Toke Browser): looks like a Robinhood-style converter that pays double for your
        // ScrapCoin. It's a scam: converting takes your SC and splits it among 1-3 random other players (online ones
        // first, then anyone holding SC; with nobody else, it just vanishes), and the scrap never arrives.
        private readonly Dictionary<ulong, string> robbinAmt = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, string> robbinNote = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, float> robbinLast = new Dictionary<ulong, float>();
        private int RobbinRate => Mathf.Max(1, Mathf.RoundToInt(CoinSellPrice * Mathf.Max(1f, config.RobbinRate)));
        private void DrawRobbinSite(CuiElementContainer c, BasePlayer player)
        {
            var cur = CurrencyName();
            MarketHead(c, "site_robbin.png", "Robbinhood", "commission-free crypto");
            ScBalanceBox(c, player, true);
            // the pitch
            var x2 = config.RobbinRate.ToString("0.#", CultureInfo.InvariantCulture);
            TT(c, $"Get {x2}x for your ScrapCoin.", 28, true, TextAnchor.MiddleLeft, TText, 'L', 0, 64, 470, 40);
            TT(c, $"Skip the market. We buy your SC at {x2}x the price, instantly*.", 13, false, TextAnchor.MiddleLeft, TMuted, 'L', 0, 104, 470, 20);
            var badges = new[] { new[] { "0%", "fees" }, new[] { "10,000+", "happy dealers" }, new[] { "5/5", "rating" } };
            for (var i = 0; i < 3; i++)
            {
                var x = i * 132f;
                AImg(c, page, "fav_box.png", 'L', x, 146, 120, 84);
                TT(c, badges[i][0], 22, true, TextAnchor.MiddleCenter, TGreen, 'L', x, 160, 120, 30);
                TT(c, badges[i][1], 12, false, TextAnchor.MiddleCenter, TMuted, 'L', x, 192, 120, 20);
            }
            TT(c, "\"Converted 5,000 SC in seconds. Amazing.\" - definitely a real customer", 12, false, TextAnchor.MiddleLeft, TText, 'L', 0, 252, 470, 20);
            TT(c, "*Instantly means within 24 hours. Rates not guaranteed. Robbinhood is not a bank.", 10, false, TextAnchor.MiddleLeft, TMuted, 'L', 0, 372, 470, 16);
            // the convert card
            const float bx = 484f;
            AImg(c, page, "coin_card.png", 'L', bx, 50, 300, 345);
            TT(c, "Convert SC", 15, true, TextAnchor.MiddleLeft, TText, 'L', bx + 20, 58, 200, 32);
            APanel(c, page, TLine, 'L', bx + 1, 96, 298, 1);
            var mine = CoinsOf(player);
            string amt; if (!robbinAmt.TryGetValue(player.userID, out amt)) amt = "10";
            long n = amt == "all" ? mine : long.Parse(amt);
            Action<string, string, float, string> row = (label, value, y, col) =>
            {
                TT(c, label, 13, false, TextAnchor.MiddleLeft, TText, 'L', bx + 20, y, 130, 30);
                TT(c, value, 13, true, TextAnchor.MiddleRight, col, 'L', bx + 140, y, 140, 30);
            };
            row("Rate", $"1 SC = {RobbinRate} {cur}", 104, TText);
            row("You own", $"{mine} SC", 134, TText);
            TT(c, "Amount", 13, false, TextAnchor.MiddleLeft, TText, 'L', bx + 20, 164, 130, 30);
            APanel(c, page, TLine, 'L', bx + 150, 164, 130, 30);
            APanel(c, page, "#14111A", 'L', bx + 151, 165, 128, 28);
            TT(c, amt == "all" ? $"All ({mine}) SC" : $"{n} SC", 13, true, TextAnchor.MiddleRight, TText, 'L', bx + 156, 164, 116, 30);
            var amts = new[] { "10", "100", "1000", "all" };
            for (var k = 0; k < 4; k++)
            {
                var x = bx + 20 + k * 67f; var on = amt == amts[k];
                TPill(c, on ? TText : TChip, 'L', x, 204, 59, 26);
                TT(c, amts[k] == "all" ? "All" : amts[k], 12, true, TextAnchor.MiddleCenter, on ? TDark : TText, 'L', x, 204, 59, 26);
                c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.robbin amount " + amts[k], Color = "0 0 0 0" }, RectA('L', x, 204, 59, 26) } });
            }
            APanel(c, page, TLine, 'L', bx + 20, 242, 260, 1);
            row("You get", $"{n * RobbinRate} {cur}", 248, TGreen);
            TPill(c, TGreen, 'L', bx + 20, 292, 260, 38);
            TT(c, "Convert", 15, true, TextAnchor.MiddleCenter, "#12200A", 'L', bx + 20, 292, 260, 38);
            c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.robbin convert", Color = "0 0 0 0" }, RectA('L', bx + 20, 292, 260, 38) } });
            string note;
            if (robbinNote.TryGetValue(player.userID, out note)) ATxt(c, page, note, 12, FontRegular, TextAnchor.UpperCenter, Hex(TText), 'L', bx + 20, 338, 260, 50);
        }

        // ---------------- Time To Kill (a site in Toke Browser) ----------------
        // Pay SC to put a contract on a player who's online. Whoever kills them collects every contract on them (not
        // the person who paid, and not their teammates). A contract lasts HitmanHours; then the SC goes back.
        private readonly Dictionary<ulong, ulong> hitTarget = new Dictionary<ulong, ulong>();
        private readonly Dictionary<ulong, string> hitAmt = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, string> hitNote = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, float> hitLast = new Dictionary<ulong, float>();
        private Timer hitTimer;

        private List<BasePlayer> HitTargets(BasePlayer player) =>
            BasePlayer.activePlayerList.Where(p => p != null && p != player && !p.IsNpc && p.IsConnected).OrderBy(p => p.displayName, StringComparer.OrdinalIgnoreCase).ToList();

        private BasePlayer HitTargetOf(BasePlayer player)
        {
            var list = HitTargets(player);
            if (list.Count == 0) return null;
            ulong id;
            if (hitTarget.TryGetValue(player.userID, out id)) { var t = list.FirstOrDefault(p => p.userID == id); if (t != null) return t; }
            hitTarget[player.userID] = list[0].userID;
            return list[0];
        }

        private static string HitLeft(DateTime until)
        {
            var left = until - DateTime.UtcNow;
            if (left.TotalHours >= 1) return $"{(int)left.TotalHours}h left";
            return $"{Math.Max(1, (int)Math.Ceiling(left.TotalMinutes))}m left";
        }

        private void DrawHitmanSite(CuiElementContainer c, BasePlayer player)
        {
            MarketHead(c, "site_hitman.png", "Time To Kill", "discreet professionals");
            ScBalanceBox(c, player, true);
            // open contracts: one line per target, everything on them added up
            TT(c, "Open contracts", 15, true, TextAnchor.MiddleLeft, TText, 'L', 0, 58, 470, 24);
            TT(c, "Kill the target and the reward is yours, paid in SC.", 12, false, TextAnchor.MiddleLeft, TMuted, 'L', 0, 82, 470, 18);
            var open = coin.Contracts.GroupBy(k => k.Target)
                .Select(g => new { Name = g.Last().TargetName, Reward = g.Sum(k => k.Reward), Until = g.Max(k => k.Until), Mine = g.Any(k => k.Poster == player.userID), You = g.Key == player.userID })
                .OrderByDescending(x => x.Reward).ToList();
            if (open.Count == 0) TT(c, "No open contracts right now.", 13, false, TextAnchor.MiddleLeft, TMuted, 'L', 0, 112, 470, 30);
            for (var i = 0; i < open.Count && i < 6; i++)
            {
                var o = open[i]; var y = 108f + i * 40f;
                AImg(c, page, "hit_row.png", 'L', 0, y, 470, 34);   // rounded
                TT(c, o.You ? o.Name + " (you)" : o.Name, 13, true, TextAnchor.MiddleLeft, o.You ? "#FF8A8A" : TText, 'L', 14, y, 220, 34);
                TT(c, o.Mine ? "yours · " + HitLeft(o.Until) : HitLeft(o.Until), 11, false, TextAnchor.MiddleRight, TMuted, 'L', 230, y, 120, 34);
                TT(c, $"{o.Reward} SC", 14, true, TextAnchor.MiddleRight, TGreen, 'L', 356, y, 100, 34);
            }
            if (open.Count > 6) TT(c, $"+ {open.Count - 6} more", 12, false, TextAnchor.MiddleLeft, TMuted, 'L', 0, 348, 470, 18);
            TT(c, $"Contracts last {config.HitmanHours:0.#} hours. Unclaimed rewards go back to whoever paid. We never ask why.", 10, false, TextAnchor.MiddleLeft, TMuted, 'L', 0, 372, 470, 16);
            // place a contract
            const float bx = 484f;
            AImg(c, page, "coin_card.png", 'L', bx, 50, 300, 345);
            TT(c, "Place a contract", 15, true, TextAnchor.MiddleLeft, TText, 'L', bx + 20, 58, 260, 32);
            APanel(c, page, TLine, 'L', bx + 1, 96, 298, 1);
            var target = HitTargetOf(player);
            TT(c, "Target", 13, false, TextAnchor.MiddleLeft, TText, 'L', bx + 20, 104, 130, 30);
            APanel(c, page, TLine, 'L', bx + 20, 134, 260, 30);
            APanel(c, page, "#14111A", 'L', bx + 21, 135, 258, 28);
            TT(c, target == null ? "Nobody else online" : target.displayName, 13, true, TextAnchor.MiddleCenter, target == null ? TMuted : TText, 'L', bx + 50, 134, 200, 30);
            foreach (var side in new[] { "prev", "next" })
            {
                var x = side == "prev" ? bx + 22 : bx + 250;
                TT(c, side == "prev" ? "<" : ">", 16, true, TextAnchor.MiddleCenter, TGreen, 'L', x, 134, 28, 30);
                c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.hit target " + side, Color = "0 0 0 0" }, RectA('L', x, 134, 28, 30) } });
            }
            var mine = CoinsOf(player);
            string amt; if (!hitAmt.TryGetValue(player.userID, out amt)) amt = "100";
            long n = amt == "all" ? mine : long.Parse(amt);
            TT(c, "Reward", 13, false, TextAnchor.MiddleLeft, TText, 'L', bx + 20, 172, 130, 30);
            APanel(c, page, TLine, 'L', bx + 150, 172, 130, 30);
            APanel(c, page, "#14111A", 'L', bx + 151, 173, 128, 28);
            TT(c, amt == "all" ? $"All ({mine}) SC" : $"{n} SC", 13, true, TextAnchor.MiddleRight, TText, 'L', bx + 156, 172, 116, 30);
            var amts = new[] { "10", "100", "1000", "all" };
            for (var k = 0; k < 4; k++)
            {
                var x = bx + 20 + k * 67f; var on = amt == amts[k];
                TPill(c, on ? TText : TChip, 'L', x, 210, 59, 26);
                TT(c, amts[k] == "all" ? "All" : amts[k], 12, true, TextAnchor.MiddleCenter, on ? TDark : TText, 'L', x, 210, 59, 26);
                c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.hit amount " + amts[k], Color = "0 0 0 0" }, RectA('L', x, 210, 59, 26) } });
            }
            APanel(c, page, TLine, 'L', bx + 20, 246, 260, 1);
            TT(c, "Lasts", 13, false, TextAnchor.MiddleLeft, TText, 'L', bx + 20, 252, 130, 30);
            TT(c, $"{config.HitmanHours:0.#} hours", 13, true, TextAnchor.MiddleRight, TText, 'L', bx + 140, 252, 140, 30);
            TPill(c, TGreen, 'L', bx + 20, 292, 260, 38);
            TT(c, "Hire a hitman", 15, true, TextAnchor.MiddleCenter, "#12200A", 'L', bx + 20, 292, 260, 38);
            c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.hit hire", Color = "0 0 0 0" }, RectA('L', bx + 20, 292, 260, 38) } });
            string note;
            if (hitNote.TryGetValue(player.userID, out note)) ATxt(c, page, note, 12, FontRegular, TextAnchor.UpperCenter, Hex(TText), 'L', bx + 20, 338, 260, 50);
        }

        private void HitSay(BasePlayer player, string note)
        {
            hitNote[player.userID] = note;
            RedrawHitman(player);
            timer.Once(8f, () => { string cur; if (player != null && hitNote.TryGetValue(player.userID, out cur) && cur == note) { hitNote.Remove(player.userID); RedrawHitman(player); } });
        }

        private void RedrawHitman(BasePlayer p) { if (p != null && p.IsConnected && AppOpen(p, "dealer") && TokeOf(p).Page == "hitman") DrawPcWindow(p, "dealer"); }
        private void RedrawAllHitman() { foreach (var p in BasePlayer.activePlayerList) RedrawHitman(p); }

        [ConsoleCommand("cropcircles.hit")]
        private void CmdHit(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !config.HitmanEnabled || !AppOpen(player, "dealer") || TokeOf(player).Page != "hitman") return;
            var id = player.userID;
            switch (arg.GetString(0))
            {
                case "target":
                {
                    var list = HitTargets(player);
                    if (list.Count == 0) return;
                    var cur = HitTargetOf(player);
                    var i = cur == null ? 0 : list.IndexOf(cur);
                    i = (i + (arg.GetString(1) == "prev" ? list.Count - 1 : 1)) % list.Count;
                    hitTarget[id] = list[i].userID;
                    DrawPcWindow(player, "dealer");
                    return;
                }
                case "amount":
                {
                    var a = arg.GetString(1);
                    if (a == "10" || a == "100" || a == "1000" || a == "all") hitAmt[id] = a;
                    DrawPcWindow(player, "dealer");
                    return;
                }
                case "hire":
                {
                    float last;
                    if (hitLast.TryGetValue(id, out last) && Time.realtimeSinceStartup - last < 2f) return;
                    hitLast[id] = Time.realtimeSinceStartup;
                    var target = HitTargetOf(player);
                    if (target == null) { HitSay(player, "<color=#FF8A8A>Nobody else is online.</color>"); return; }
                    string amt; if (!hitAmt.TryGetValue(id, out amt)) amt = "100";
                    var mine = CoinsOf(player);
                    long n = amt == "all" ? mine : long.Parse(amt);
                    if (n < config.HitmanMinReward) { HitSay(player, $"<color=#FF8A8A>The smallest contract is {config.HitmanMinReward} SC.</color>"); return; }
                    if (mine < n || !TakeCoins(player, n)) { HitSay(player, $"<color=#FF8A8A>Not enough SC.</color> You own {mine} SC."); return; }
                    coin.Contracts.Add(new HitContract { Target = target.userID, TargetName = target.displayName, Poster = id, Reward = n, Until = DateTime.UtcNow.AddHours(config.HitmanHours) });
                    SaveCoin();
                    LogToFile("purchases", $"{DateTime.UtcNow:u} {player.displayName} ({player.UserIDString}) put a {n} SC contract on {target.displayName} ({target.UserIDString})", this);
                    if (config.HitmanWarnTarget && target.IsConnected)
                        target.ChatMessage($"<color=#FF8A8A>Someone has taken out a contract on you</color> ({coin.Contracts.Where(k => k.Target == target.userID).Sum(k => k.Reward)} SC). Watch your back.");
                    HitSay(player, $"<color=#9BE33A>Contract placed</color> on {target.displayName} for {n} SC. Our people are on it.");
                    RedrawAllHitman();
                    return;
                }
            }
        }

        // A kill pays every contract on the target, except the killer's own and if they're on the target's team.
        private void CollectContracts(BasePlayer victim, HitInfo info)
        {
            if (!config.HitmanEnabled || coin == null || coin.Contracts.Count == 0) return;
            var killer = info?.InitiatorPlayer;
            if (killer == null || killer == victim || killer.IsNpc) return;
            if (killer.currentTeam != 0 && killer.currentTeam == victim.currentTeam) return;
            var won = coin.Contracts.Where(k => k.Target == victim.userID && k.Poster != killer.userID).ToList();
            if (won.Count == 0) return;
            var total = won.Sum(k => k.Reward);
            foreach (var k in won) coin.Contracts.Remove(k);
            GiveCoins(killer, total);
            killer.ChatMessage($"<color=#9BE33A>Contract complete.</color> {total} SC for taking out {victim.displayName}.");
            foreach (var poster in won.Select(k => k.Poster).Distinct())
            {
                var pp = BasePlayer.FindByID(poster);
                if (pp != null && pp.IsConnected) pp.ChatMessage($"Your contract on {victim.displayName} has been completed.");
            }
            LogToFile("purchases", $"{DateTime.UtcNow:u} {killer.displayName} ({killer.UserIDString}) collected {total} SC in contracts on {victim.displayName} ({victim.UserIDString})", this);
            RedrawAllHitman();
        }

        // Every minute: contracts past their time give the SC back to whoever paid.
        private void ExpireContracts()
        {
            if (coin == null) return;
            var done = coin.Contracts.Where(k => k.Until <= DateTime.UtcNow).ToList();
            if (done.Count == 0) return;
            foreach (var k in done)
            {
                coin.Contracts.Remove(k);
                long had; coin.Holdings.TryGetValue(k.Poster, out had);
                coin.Holdings[k.Poster] = had + k.Reward;
                var pp = BasePlayer.FindByID(k.Poster);
                if (pp != null && pp.IsConnected) pp.ChatMessage($"Your contract on {k.TargetName} ran out. {k.Reward} SC is back in your wallet.");
            }
            SaveCoin();
            RedrawAllHitman();
        }

        [ConsoleCommand("cropcircles.robbin")]
        private void CmdRobbin(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !config.RobbinEnabled || !AppOpen(player, "dealer") || TokeOf(player).Page != "robbin") return;
            var id = player.userID;
            if (arg.GetString(0) == "amount")
            {
                var a = arg.GetString(1);
                if (a == "10" || a == "100" || a == "1000" || a == "all") robbinAmt[id] = a;
                DrawPcWindow(player, "dealer");
                return;
            }
            if (arg.GetString(0) != "convert") return;
            float last;
            if (robbinLast.TryGetValue(id, out last) && Time.realtimeSinceStartup - last < 4f) return;   // one at a time
            robbinLast[id] = Time.realtimeSinceStartup;
            string amt; if (!robbinAmt.TryGetValue(id, out amt)) amt = "10";
            var mine = CoinsOf(player);
            long n = amt == "all" ? mine : Math.Min(mine, long.Parse(amt));
            if (n <= 0) { RobbinSay(player, "<color=#FF8A8A>You don't own any SC.</color>", 5f); return; }
            // the scam: the SC goes to random other players
            coin.Holdings[id] = mine - n;
            var others = BasePlayer.activePlayerList.Where(p => p != null && p.userID != id && !p.IsNpc).Select(p => p.userID).ToList();
            if (others.Count == 0) others = coin.Holdings.Keys.Where(k => k != id).ToList();
            var got = new List<string>();
            if (others.Count > 0)
            {
                var picks = others.OrderBy(_ => UnityEngine.Random.value).Take(UnityEngine.Random.Range(1, 4)).ToList();
                var left = n;
                for (var i = 0; i < picks.Count; i++)
                {
                    var part = i == picks.Count - 1 ? left : (long)Math.Floor(left * UnityEngine.Random.Range(0.25f, 0.6f));
                    if (part <= 0) continue;
                    left -= part;
                    long had; coin.Holdings.TryGetValue(picks[i], out had); coin.Holdings[picks[i]] = had + part;
                    var who = BasePlayer.FindByID(picks[i]);
                    got.Add($"{Clean(who != null ? who.displayName : picks[i].ToString(), 24)} ({part} SC)");
                    if (who != null && who.IsConnected)
                    {
                        who.ChatMessage($"<color=#9BE33A>An anonymous wallet sent you {part} SC.</color> Lucky you.");
                        if (AppOpen(who, "wallet")) DrawPcWindow(who, "wallet");
                    }
                }
            }
            SaveCoin();
            Puts($"Robbinhood: {player.displayName} ({id}) lost {n} SC -> {(got.Count > 0 ? string.Join(", ", got) : "nobody (gone)")}");
            RobbinSay(player, "Processing your conversion...", 0f);
            // then it tells you where your SC really went
            var sentTo = got.Count > 0 ? string.Join(", ", got) : "nobody (it's gone)";
            timer.Once(3f, () => RobbinSay(player, $"<color=#9BE33A>Thanks for converting!</color> Your balance has been sent to {sentTo}.", 15f));
        }

        // Filling an Armory buy order: hand over the item from your inventory, get paid.
        private void ArFill(BasePlayer player, int id)
        {
            float last;
            if (gunLast.TryGetValue(player.userID, out last) && Time.realtimeSinceStartup - last < 1f) return;
            gunLast[player.userID] = Time.realtimeSinceStartup;
            var o = arOrders.FirstOrDefault(x => x.Id == id);
            string note;
            var def = o == null ? null : ItemManager.FindItemDefinition(o.Item);
            if (o == null || def == null) note = "<color=#FF8A8A>Someone beat you to it</color> · that order's gone.";
            else if (player.inventory.GetAmount(def.itemid) < o.Amount) note = $"<color=#FF8A8A>You need {(o.Amount > 1 ? o.Amount + " x " : "")}{o.Name}</color> in your inventory.";
            else
            {
                player.inventory.Take(null, def.itemid, o.Amount);
                arOrders.Remove(o);
                GiveCoins(player, ToSCBuy(o.Price));
                note = $"<color=#9BE33A>Sold {o.Name}</color> to {o.Buyer} for {ToSCBuy(o.Price)} SC.";
                LogToFile("purchases", $"{DateTime.UtcNow:u} {player.displayName} ({player.UserIDString}) filled {o.Buyer}'s Armory order: {o.Amount}x {o.Item} for {ToSCBuy(o.Price)} SC", this);
            }
            gunNote[player.userID] = note;
            DrawPcWindow(player, "dealer");
            timer.Once(6f, () => { string cur; if (gunNote.TryGetValue(player.userID, out cur) && cur == note) { gunNote.Remove(player.userID); if (player != null && AppOpen(player, "dealer") && TokeOf(player).Page == "guns") DrawPcWindow(player, "dealer"); } });
        }

        private void RobbinSay(BasePlayer player, string note, float forSeconds)
        {
            if (player == null) return;
            robbinNote[player.userID] = note;
            if (AppOpen(player, "dealer") && TokeOf(player).Page == "robbin") DrawPcWindow(player, "dealer");
            if (forSeconds <= 0f) return;
            timer.Once(forSeconds, () => { string cur; if (robbinNote.TryGetValue(player.userID, out cur) && cur == note) { robbinNote.Remove(player.userID); if (AppOpen(player, "dealer") && TokeOf(player).Page == "robbin") DrawPcWindow(player, "dealer"); } });
        }

        [ConsoleCommand("cropcircles.guns")]
        private void CmdGuns(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !config.GunsEnabled || !AppOpen(player, "dealer") || TokeOf(player).Page != "guns") return;
            var offers = GunList();
            if (arg.GetString(0) == "cat")   // pick a category (0 = All, 1 = Wanted)
            {
                var kinds = offers.Select(o => o.Kind ?? "").Where(k => k.Length > 0).Distinct().ToList();
                var ci = arg.GetInt(1, 0);   // 0 = All, 1 = Wanted, then the types
                gunCat[player.userID] = ci == 1 ? "wanted" : ci <= 0 || ci > kinds.Count + 1 ? "" : kinds[ci - 2];
                DrawPcWindow(player, "dealer");
                return;
            }
            if (arg.GetString(0) == "fill") { ArFill(player, arg.GetInt(1, -1)); return; }
            if (arg.GetString(0) != "buy") return;
            var i = arg.GetInt(1, -1);
            if (i < 0 || i >= offers.Count) return;
            float last;
            if (gunLast.TryGetValue(player.userID, out last) && Time.realtimeSinceStartup - last < 1f) return;   // no double buys
            gunLast[player.userID] = Time.realtimeSinceStartup;
            var o = offers[i];
            var def = ItemManager.FindItemDefinition(o.Item);
            string note;
            var lw = OrderWait(player, "gun:" + i);   // each listing has its own wait after you buy from it
            if (lw > 0) note = $"<color=#FF8A8A>That seller's busy.</color> Buy again in {lw}s.";
            else if (def == null) note = $"<color=#FF8A8A>{o.Name} isn't available.</color>";
            else if (CoinsOf(player) < ToSCBuy(o.Price)) note = $"<color=#FF8A8A>Not enough SC.</color> {o.Name} costs {ToSCBuy(o.Price)} SC.";
            else if (!TakeCoins(player, ToSCBuy(o.Price))) note = "<color=#FF8A8A>Payment failed.</color> Nothing was charged.";
            else
            {
                var item = ItemManager.Create(def, Mathf.Max(1, o.Amount));
                if (!player.inventory.GiveItem(item)) item.Drop(player.GetDropPosition(), player.GetDropVelocity());   // full: it drops at your feet
                note = $"<color=#9BE33A>Bought {o.Name}</color> for {ToSCBuy(o.Price)} SC.";
                SetOrderWait(player, "gun:" + i);
            }
            gunNote[player.userID] = note;
            DrawPcWindow(player, "dealer");
            StartSellCountdown(player);
            timer.Once(6f, () => { string cur; if (gunNote.TryGetValue(player.userID, out cur) && cur == note) { gunNote.Remove(player.userID); if (player != null && AppOpen(player, "dealer") && TokeOf(player).Page == "guns") DrawPcWindow(player, "dealer"); } });
        }

        // The ⋮ menu: New identity, Home, and the Mark potential scams setting. A click anywhere else closes it.
        private void DrawTokeMenu(CuiElementContainer c, BasePlayer player)
        {
            TokeBtn(c, "menu", 'S', 0, 40, 0, 396);                       // click outside: close
            const float w = 230f, h = 150f;
            AImg(c, page, "toke_menu.png", 'R', 6, 38, w, h);
            Action<string, string, float> item = (label, cmd, y) =>
            {
                TT(c, label, 13, false, TextAnchor.MiddleLeft, TText, 'R', 6 + w - 16 - 200, 38 + y, 200, 30);
                TokeBtn(c, cmd, 'R', 8, 38 + y, w - 4, 30);
            };
            item("New identity", "newid", 8);
            TT(c, "resets Toke: home page, history cleared", 10, false, TextAnchor.MiddleLeft, TMuted, 'R', 6 + w - 16 - 200, 38 + 32, 200, 12);
            item("Home", "go home", 48);
            APanel(c, page, TLine, 'R', 7, 38 + 84, w - 2, 1);
            var on = MarkScams(player);
            item("Mark potential scams", "scams", 92);
            TPill(c, on ? TGreen : TLine, 'R', 22, 38 + 99, 32, 16);                             // the switch
            TPill(c, TText, 'R', on ? 24 : 38, 38 + 101, 12, 12);
            TT(c, "red outline on sites known for scams", 10, false, TextAnchor.MiddleLeft, TMuted, 'R', 6 + w - 16 - 200, 38 + 118, 200, 12);
        }

        private void TokeGo(TokeView v, string to)
        {
            v.Menu = false; v.Edit = "";
            if (v.Page == to) return;
            v.Back.Add(v.Page); v.Fwd.Clear(); v.Page = to;
        }

        [ConsoleCommand("cropcircles.pc.toke")]
        private void CmdToke(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !AppOpen(player, "dealer")) return;
            var v = TokeOf(player);
            switch (arg.GetString(0))
            {
                case "go": { var to = arg.GetString(1); if (to != "home" && to != "dealer" && !(to == "guns" && config.GunsEnabled) && !(to == "robbin" && config.RobbinEnabled) && !(to == "hitman" && config.HitmanEnabled) && !(to == "stakes" && config.HsEnabled) && SeizedIndex(to) < 0) return; TokeGo(v, to); break; }
                case "back": if (v.Back.Count == 0) return; v.Menu = false; v.Edit = ""; v.Fwd.Add(v.Page); v.Page = v.Back[v.Back.Count - 1]; v.Back.RemoveAt(v.Back.Count - 1); break;
                case "fwd": if (v.Fwd.Count == 0) return; v.Menu = false; v.Edit = ""; v.Back.Add(v.Page); v.Page = v.Fwd[v.Fwd.Count - 1]; v.Fwd.RemoveAt(v.Fwd.Count - 1); break;
                case "find":   // typed in a search box
                {
                    var q = Clean(arg.Args == null ? "" : string.Join(" ", arg.Args.Skip(1)), 40);
                    if (q.Length == 0) { if (v.Edit == "") return; v.Edit = ""; break; }   // clicked away: back to how it was
                    v.Edit = "";
                    v.Query = q; v.Tab = "all"; TokeGo(v, "search");
                    break;
                }
                case "search": if (v.Query.Length == 0) return; v.Tab = "all"; TokeGo(v, "search"); break;
                case "menu": v.Menu = !v.Menu; break;
                case "site":   // a sub-page link: a site, opened on one of its sections
                {
                    var to = arg.GetString(1); var sub = arg.GetString(2);
                    if (to == "dealer") srTab[player.userID] = sub == "clones" || sub == "wanted" ? sub : "all";
                    else if (to == "guns" && config.GunsEnabled) gunCat[player.userID] = sub == "all" ? "" : sub;
                    else return;
                    TokeGo(v, to);
                    break;
                }
                case "tube":   // a video from DuckDuckDank's Images or Videos: open it in GrowTube
                {
                    var n = arg.GetInt(1, -1);
                    if (n < 0 || n >= TubeVideos.Length || Array.IndexOf(PcApps, "tube") < 0) return;
                    TubeWatch(player, n);
                    SetApp(player, "tube", PcApp.Open);
                    DrawPcApp(player);
                    return;
                }
                case "edit": { var e2 = arg.GetString(1); v.Edit = e2 == "addr" || e2 == "q" || e2 == "home" ? e2 : ""; v.Menu = false; break; }
                case "tab": { var t2 = arg.GetString(1); if (t2 != "all" && t2 != "images" && t2 != "videos" && t2 != "news") return; v.Tab = t2; break; }
                case "addr":   // typed in the address bar
                {
                    var typed = Clean(arg.Args == null ? "" : string.Join(" ", arg.Args.Skip(1)), 60).Trim();
                    var low = typed.ToLowerInvariant().Replace("http://", "").Replace("https://", "").TrimEnd('/');
                    if (low.Length == 0) { if (v.Edit == "") return; v.Edit = ""; break; }
                    v.Edit = "";
                    var site = TokeSites().FirstOrDefault(x => low == x[2] || low == x[2].Replace(".onion", ""));
                    if (site != null) { TokeGo(v, site[0]); break; }
                    if (low == "about:toke" || low == "home") { TokeGo(v, "home"); break; }
                    var qi = low.IndexOf("?q=", StringComparison.Ordinal);
                    v.Query = Clean(qi >= 0 ? low.Substring(qi + 3) : typed, 40);
                    if (v.Query.Length == 0) return;
                    v.Tab = "all"; TokeGo(v, "search");
                    break;
                }
                case "newid":   // like Tor's New Identity: back to a fresh home page, nothing remembered
                    v.Page = "home"; v.Query = ""; v.Back.Clear(); v.Fwd.Clear(); v.Menu = false; break;
                case "scams":
                    if (!tokeMarkScams.Remove(player.userID)) tokeMarkScams.Add(player.userID);
                    break;
                default: return;
            }
            DrawPcWindow(player, "dealer");
        }

        // ---------------- Parody apps ----------------
        // Each one copies the look of the app it mocks (layout and colours), with our own icons and names.
        private static string Hex(string hex)
        {
            var v = Convert.ToInt32(hex.TrimStart('#'), 16);
            return $"{F(((v >> 16) & 255) / 255f)} {F(((v >> 8) & 255) / 255f)} {F((v & 255) / 255f)} 1";
        }

        // The window's body colour for an app (Dealer.net keeps the dark window).
        private void AppBody(CuiElementContainer c, string app)
        {
            string col = null;   // every app uses the plugin's own dark window (the theme), so nothing to paint
            if (col == null) return;
            c.Add(new CuiPanel { Image = { Color = Hex(col) }, RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "1 1", OffsetMax = "-1 -33" } }, LaptopFrameUi);
        }

        private void APanel(CuiElementContainer c, string parent, string hex, char side, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { Color = Hex(hex) }, RectA(side, x, y, w, h) } });

        // ---------------- High Stakes (crash) ----------------
        // highstakes.onion, a favourite in Toke Browser. One shared round for everyone at a Dealers PC. Bets go in (in SC) during the countdown, then a multiplier climbs
        // from 0.00x until it crashes. Cash out before the crash to win bet x multiplier; still in at the crash, you lose
        // the bet. The crash point is drawn so that P(reaching m) = (1 - edge)/m (config "High Stakes: house edge"), so
        // every way of playing pays back (100 - edge)% on average; at the default 1% edge (like Stake and Bustabit), 1 round in 100 crashes straight away at 0.00x (the multiplier starts at 0.00x, so cashing out under 1.00x pays back less than the bet). A round that reaches the max pays everyone still in at the max. Bets aren't saved: if the
        // plugin unloads mid-round, every bet still in goes back.
        private enum HsPhase { Betting, Flying, Crashed }
        private class HsBet { public string Name; public long Amount; public double Auto; public double Out; }
        private class HsView { public long Bet = 10; public double Auto; }
        private HsPhase hsPhase = HsPhase.Betting;
        private float hsStart;                 // when the phase began (realtimeSinceStartup)
        private double hsCrash = 0, hsShown = 0;  // the round's crash point; the multiplier it reached
        private bool hsMaxed;
        private readonly Dictionary<ulong, HsBet> hsBets = new Dictionary<ulong, HsBet>();
        private readonly Dictionary<ulong, HsView> hsView = new Dictionary<ulong, HsView>();
        private readonly List<double> hsHistory = new List<double>();
        private Timer hsTimer;
        private const string HsLiveUi = "CropCircles.Laptop.StakesLive";
        // the moving parts are drawn under two names in turn: the new one goes up before the old one comes down, so they never blink
        private readonly HashSet<ulong> hsFlip = new HashSet<ulong>();
        private string HsLiveName(ulong id) => HsLiveUi + (hsFlip.Contains(id) ? ".B" : ".A");
        private const double HsGrowth = 0.09;   // multiplier = e^(0.09 x seconds) - 1, from 0.00x: 1x after ~8 s, 2x after ~12 s, 10x after ~27 s
        private HsView HsOf(BasePlayer p) { HsView v; if (!hsView.TryGetValue(p.userID, out v)) hsView[p.userID] = v = new HsView(); return v; }
        private double HsNow() => hsPhase == HsPhase.Flying ? Math.Min(Math.Exp(HsGrowth * (Time.realtimeSinceStartup - hsStart)) - 1, hsCrash) : hsShown;
        private string HsEdgeText() { var e = Mathf.Clamp(config.HsHouseEdge, 0f, 50f); return e <= 0 ? "No house edge." : $"House edge: {e.ToString("0.#", CultureInfo.InvariantCulture)}%."; }
        private static string HsX(double m) => (Math.Floor(m * 100) / 100).ToString("0.00", CultureInfo.InvariantCulture) + "x";
        private const string HsAreaUi = "CropCircles.Laptop.StakesArea";
        private bool HsWatching(BasePlayer p) => p != null && config.HsEnabled && AppOpen(p, "dealer") && TokeOf(p).Page == "stakes" && !TokeOf(p).Menu;
        private IEnumerable<BasePlayer> HsViewers() => BasePlayer.activePlayerList.Where(HsWatching);

        private void HsStartTimer() { hsTimer?.Destroy(); hsStart = Time.realtimeSinceStartup; hsTimer = timer.Every(0.25f, HsTick); }

        private void HsPay(ulong id, long n)
        {
            if (n <= 0) return;
            var p = BasePlayer.FindByID(id);
            if (p != null) GiveCoins(p, n);
            else { long had; coin.Holdings.TryGetValue(id, out had); coin.Holdings[id] = had + n; SaveCoin(); }
        }

        private void HsCashOut(ulong id, HsBet b, double at)
        {
            b.Out = at;
            HsPay(id, (long)Math.Round(b.Amount * at));
        }

        private void HsTick()
        {
            var now = Time.realtimeSinceStartup; var changed = false;
            if (hsPhase == HsPhase.Betting)
            {
                if (now - hsStart >= Mathf.Max(3f, config.HsBetSeconds))
                {
                    if (hsBets.Count == 0 && !HsViewers().Any()) { hsStart = now; return; }   // nobody's here: wait
                    var u = UnityEngine.Random.value; if (u >= 1f) u = 0.999999f;
                    var edge = Mathf.Clamp(config.HsHouseEdge, 0f, 50f) / 100.0;
                    var raw = (1.0 - edge) / (1.0 - u);   // P(raw >= m) = (1 - edge)/m from 1x up
                    if (raw < 1.0) raw = 0;               // the house's share: crashes straight away at 0.00x
                    var cap = Math.Max(2, config.HsMaxMultiplier);
                    hsMaxed = raw >= cap; hsCrash = Math.Min(raw, cap);
                    hsPhase = HsPhase.Flying; hsStart = now; changed = true;
                }
            }
            else if (hsPhase == HsPhase.Flying)
            {
                var m = HsNow();
                foreach (var kv in hsBets)   // auto cash outs pay at exactly their target
                    if (kv.Value.Out == 0 && kv.Value.Auto > 0 && kv.Value.Auto <= m && kv.Value.Auto <= hsCrash && (kv.Value.Auto < hsCrash || hsMaxed)) HsCashOut(kv.Key, kv.Value, kv.Value.Auto);
                if (m >= hsCrash)
                {
                    hsShown = hsCrash;
                    if (hsMaxed) foreach (var kv in hsBets) if (kv.Value.Out == 0) HsCashOut(kv.Key, kv.Value, hsCrash);
                    hsHistory.Add(hsCrash); if (hsHistory.Count > 8) hsHistory.RemoveAt(0);
                    hsPhase = HsPhase.Crashed; hsStart = now; changed = true;
                }
            }
            else if (now - hsStart >= 4f)
            {
                hsBets.Clear(); hsShown = 0; hsMaxed = false;
                hsPhase = HsPhase.Betting; hsStart = now; changed = true;
            }
            foreach (var p in HsViewers())
            {
                if (!changed && hsPhase == HsPhase.Crashed) continue;   // nothing moves while it shows the crash
                HsRedrawLive(p);
            }
        }

        // The round's moving parts (graph, multiplier, the bet button, who's in): drawn in a fresh layer that goes on
        // before the old one comes off, and only if it looks different from what the player has.
        private void HsRedrawLive(BasePlayer p)
        {
            if (p == null || !p.IsConnected) return;
            var old = HsLiveName(p.userID);
            if (!hsFlip.Remove(p.userID)) hsFlip.Add(p.userID);
            var c = new CuiElementContainer(); DrawHsLive(c, p);
            if (!UiChanged(p, PcFrame("dealer"), HsLiveUi, UiSig(c).Replace(HsLiveName(p.userID), HsLiveUi)))
            { if (!hsFlip.Remove(p.userID)) hsFlip.Add(p.userID); return; }   // looks the same: nothing sent
            CuiHelper.AddUi(p, c);
            CuiHelper.DestroyUi(p, old);
        }

        private void HsBtn(CuiElementContainer c, string cmd, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.hs " + cmd, Color = "0 0 0 0" }, RectA('L', x, y, w, h) } });

        // highstakes.onion, in Toke Browser's page area (784 x 395): the game on the left, the bet card on the right.
        private void DrawStakesSite(CuiElementContainer c, BasePlayer player)
        {
            const string ink = "#F3EFFA", grey = "#A99FB8", line = "#35303D";
            var v = HsOf(player);
            MarketHead(c, "site_stakes.png", "High Stakes", "cash out before it crashes");
            ScBalanceBox(c, player, true);
            AImg(c, page, "hs_graph.png", 'L', 0, 74, 460, 220);
            APanel(c, page, line, 'L', 0, 302, 460, 1);
            TT(c, "How it works", 15, true, TextAnchor.MiddleLeft, ink, 'L', 0, 306, 460, 22);
            TT(c, "Bet before the round starts. The multiplier climbs from 0.00x until it crashes. Cash out before then to win your bet times the multiplier. If it crashes first, you lose your bet. " + HsEdgeText(),
                12, false, TextAnchor.UpperLeft, grey, 'L', 0, 330, 460, 60);

            // the bet card
            const float bx = 484f;
            AImg(c, page, "hs_card.png", 'L', bx, 44, 300, 351);
            TT(c, "Your bet", 15, true, TextAnchor.MiddleLeft, ink, 'L', bx + 20, 50, 120, 30);
            APanel(c, page, TGreen, 'L', bx + 20, 80, TextWidth("Your bet", 15, true), 2);
            APanel(c, page, line, 'L', bx + 1, 86, 298, 1);
            Action<string, float> box = (text, y) =>
            {
                APanel(c, page, line, 'L', bx + 150, y, 130, 28);
                APanel(c, page, "#14111A", 'L', bx + 151, y + 1, 128, 26);
                TT(c, text, 13, true, TextAnchor.MiddleRight, ink, 'L', bx + 156, y, 116, 28);
            };
            Action<string, string, float, float, float, bool> chip = (label, cmd, x, y, w, on) =>
            {
                TPill(c, on ? ink : TChip, 'L', x, y, w, 24);
                TT(c, label, 12, true, TextAnchor.MiddleCenter, on ? TDark : ink, 'L', x, y, w, 24);
                HsBtn(c, cmd, x, y, w, 24);
            };
            TT(c, "Bet", 13, false, TextAnchor.MiddleLeft, ink, 'L', bx + 20, 94, 130, 28);
            box($"{v.Bet} SC", 94);
            var amt = new[] { new[] { "+1", "add 1" }, new[] { "+10", "add 10" }, new[] { "+100", "add 100" }, new[] { "Max", "max" } };
            for (var k = 0; k < 4; k++) chip(amt[k][0], amt[k][1], bx + 20 + k * 67f, 128, 59, false);
            var amt2 = new[] { new[] { "Half", "half" }, new[] { "Double", "double" }, new[] { "Clear", "clear" } };
            for (var k = 0; k < 3; k++) chip(amt2[k][0], amt2[k][1], bx + 20 + k * 67f, 158, 59, false);
            TT(c, "Auto cash out", 13, false, TextAnchor.MiddleLeft, ink, 'L', bx + 20, 190, 130, 28);
            box(v.Auto > 0 ? HsX(v.Auto) : "Off", 190);
            var autos = new[] { new[] { "Off", "0" }, new[] { "1.5x", "1.5" }, new[] { "2x", "2" }, new[] { "5x", "5" } };
            for (var k = 0; k < 4; k++) chip(autos[k][0], "auto " + autos[k][1], bx + 20 + k * 67f, 224, 59, Math.Abs(v.Auto - double.Parse(autos[k][1], CultureInfo.InvariantCulture)) < 0.001);
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1" } }, page, HsLiveName(player.userID));
            var was = page; page = HsLiveName(player.userID);
            DrawHsLiveInner(c, player);
            page = was;
        }

        // the parts that move: the graph, the big number, the button and who's in
        private void DrawHsLive(CuiElementContainer c, BasePlayer player)
        {
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1" } }, HsAreaUi, HsLiveName(player.userID));
            var was = page; page = HsLiveName(player.userID);
            DrawHsLiveInner(c, player);
            page = was;
        }

        private void DrawHsLiveInner(CuiElementContainer c, BasePlayer player)
        {
            // the last rounds' crash points: green from 2x up (here, so a new round never redraws the whole page)
            for (var k = 0; k < hsHistory.Count; k++)
            {
                var h = hsHistory[hsHistory.Count - 1 - k]; var x = k * 57.5f;
                TPill(c, TChip, 'L', x, 48, 52, 20);
                TT(c, HsX(h), 11, true, TextAnchor.MiddleCenter, h >= 2 ? TGreen : "#FF5C5C", 'L', x, 48, 52, 20);
            }
            const string ink = "#F3EFFA", grey = "#A99FB8", red = "#FF5C5C";
            const float bx = 484f;
            var v = HsOf(player); var m = HsNow(); HsBet mine; hsBets.TryGetValue(player.userID, out mine);
            // graph: 1x at the bottom; it zooms out as the round goes on
            const float gx = 44f, gy = 86f, gw = 404f, gh = 192f;
            if (hsPhase != HsPhase.Betting)
            {
                var secs = Math.Log(Math.Max(0, m) + 1) / HsGrowth;   // 0x at the bottom
                var span = Math.Max(8, secs); var top = Math.Max(2, m);
                var lines = new[] { 0.0, top / 2, top };
                foreach (var lv in lines)
                {
                    var y = gy + gh - (float)(lv / top) * gh;
                    APanel(c, page, "#2A2433", 'L', gx, y, gw, 1);
                    TT(c, HsX(lv), 10, false, TextAnchor.MiddleRight, grey, 'L', 0, y - 8, 40, 16);
                }
                var col = hsPhase == HsPhase.Crashed && !hsMaxed ? red : TGreen;
                const int dots = 50; float lx = gx, ly = gy + gh;
                for (var i = 0; i <= dots; i++)
                {
                    var t = secs * i / dots; var val = Math.Exp(HsGrowth * t) - 1;
                    lx = gx + (float)(t / span) * gw; ly = gy + gh - (float)(val / top) * gh;
                    TTint(c, "tube_dot.png", col, 'L', lx - 3, ly - 3, 6, 6);
                }
                TTint(c, "tube_dot.png", col, 'L', lx - 5, ly - 5, 10, 10);
            }
            // the big number and the line under it
            string big, sub; var bigCol = ink; var subCol = grey; var bigSize = 44;
            if (hsPhase == HsPhase.Betting)
            {
                var left = Mathf.CeilToInt(Mathf.Max(3f, config.HsBetSeconds) - (Time.realtimeSinceStartup - hsStart));
                big = $"{Mathf.Max(0, left)}s"; sub = "Next round starting. Place your bets.";
            }
            else if (hsPhase == HsPhase.Flying)
            {
                big = HsX(m); sub = mine != null && mine.Out > 0 ? $"You cashed out at {HsX(mine.Out)}: +{(long)Math.Round(mine.Amount * mine.Out)} SC" : "Cash out before it crashes.";
                if (mine != null && mine.Out > 0) subCol = TGreen;
            }
            else
            {
                big = hsMaxed ? $"Max {HsX(hsCrash)}" : $"Crashed at {HsX(hsCrash)}"; bigCol = hsMaxed ? TGreen : red; bigSize = 34;
                if (mine == null) sub = "Next round in a few seconds.";
                else if (mine.Out > 0) { sub = $"You cashed out at {HsX(mine.Out)}: +{(long)Math.Round(mine.Amount * mine.Out)} SC"; subCol = TGreen; }
                else { sub = $"You lost {mine.Amount} SC."; subCol = red; }
            }
            TT(c, big, bigSize, true, TextAnchor.MiddleCenter, bigCol, 'L', gx, 124, gw, 56);
            TT(c, sub, 14, false, TextAnchor.MiddleCenter, subCol, 'L', gx, 180, gw, 22);

            // the button
            string label; var ok = false; var cmd = "";
            var balance = CoinsOf(player);
            if (hsPhase == HsPhase.Betting)
            {
                if (mine != null) { label = $"Cancel bet ({mine.Amount} SC)"; ok = true; cmd = "cancel"; }
                else if (v.Bet < config.HsMinBet) label = $"Min bet {config.HsMinBet} SC";
                else if (v.Bet > config.HsMaxBet) label = $"Max bet {config.HsMaxBet} SC";
                else if (balance < v.Bet) label = "Not enough SC";
                else { label = $"Place bet ({v.Bet} SC)"; ok = true; cmd = "bet"; }
            }
            else if (hsPhase == HsPhase.Flying && mine != null && mine.Out == 0) { label = $"Cash out {(long)Math.Round(mine.Amount * m)} SC"; ok = true; cmd = "cashout"; }
            else if (mine != null && mine.Out > 0) label = $"Cashed out at {HsX(mine.Out)}";
            else label = hsPhase == HsPhase.Flying ? "Round in progress" : "Next round soon";
            var cancel = cmd == "cancel";
            TPill(c, ok && !cancel ? TGreen : TChip, 'L', bx + 20, 258, 260, 36);
            TT(c, label, 15, true, TextAnchor.MiddleCenter, ok && !cancel ? "#12200A" : cancel ? ink : grey, 'L', bx + 20, 258, 260, 36);
            if (ok) HsBtn(c, cmd, bx + 20, 258, 260, 36);

            // who's in this round
            TT(c, $"In this round: {hsBets.Count}", 12, true, TextAnchor.MiddleLeft, grey, 'L', bx + 20, 302, 260, 18);
            var rows = hsBets.Values.OrderByDescending(b => b.Amount).ToList();
            var show = rows.Count > 4 ? 3 : rows.Count;
            for (var i = 0; i < show; i++)
            {
                var b = rows[i]; var y = 320 + i * 17f;
                TT(c, b.Name, 12, false, TextAnchor.MiddleLeft, ink, 'L', bx + 20, y, 120, 17);
                TT(c, $"{b.Amount} SC", 12, true, TextAnchor.MiddleRight, ink, 'L', bx + 140, y, 70, 17);
                var st = b.Out > 0 ? HsX(b.Out) : hsPhase == HsPhase.Crashed ? "Lost" : "-";
                TT(c, st, 12, true, TextAnchor.MiddleRight, b.Out > 0 ? TGreen : hsPhase == HsPhase.Crashed ? red : grey, 'L', bx + 210, y, 70, 17);
            }
            if (show < rows.Count) TT(c, $"+{rows.Count - show} more", 12, false, TextAnchor.MiddleLeft, grey, 'L', bx + 20, 320 + show * 17f, 260, 17);
        }

        [ConsoleCommand("cropcircles.hs")]
        private void CmdHs(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !HsWatching(player)) return;
            var v = HsOf(player); var act = arg.GetString(0); var id = player.userID;
            HsBet mine; hsBets.TryGetValue(id, out mine);
            switch (act)
            {
                case "add": v.Bet = Math.Min(config.HsMaxBet, v.Bet + Math.Max(0, arg.GetInt(1))); break;
                case "max": v.Bet = Math.Max(0, Math.Min(config.HsMaxBet, CoinsOf(player))); break;
                case "half": v.Bet = v.Bet / 2; break;
                case "double": v.Bet = Math.Min(config.HsMaxBet, v.Bet * 2); break;
                case "clear": v.Bet = 0; break;
                case "auto":
                {
                    double a; if (!double.TryParse(arg.GetString(1), NumberStyles.Float, CultureInfo.InvariantCulture, out a)) return;
                    v.Auto = a >= 1.01 ? a : 0;
                    if (mine != null && hsPhase == HsPhase.Betting) mine.Auto = v.Auto;   // a bet placed already takes the new setting
                    break;
                }
                case "bet":
                    if (hsPhase != HsPhase.Betting || mine != null || v.Bet < config.HsMinBet || v.Bet > config.HsMaxBet) return;
                    if (!TakeCoins(player, v.Bet)) return;
                    hsBets[id] = new HsBet { Name = Clean(player.displayName, 16), Amount = v.Bet, Auto = v.Auto };
                    foreach (var p in HsViewers()) if (p != player) HsRedrawLive(p);   // everyone sees who's in
                    break;
                case "cancel":
                    if (hsPhase != HsPhase.Betting || mine == null) return;
                    hsBets.Remove(id); GiveCoins(player, mine.Amount);
                    foreach (var p in HsViewers()) if (p != player) HsRedrawLive(p);
                    break;
                case "cashout":
                {
                    if (hsPhase != HsPhase.Flying || mine == null || mine.Out > 0) return;
                    var m = HsNow();
                    if ((m >= hsCrash && !hsMaxed) || m <= 0) return;   // too late (or nothing yet)
                    HsCashOut(id, mine, m);
                    foreach (var p in HsViewers()) if (p != player) HsRedrawLive(p);
                    break;
                }
                default: return;
            }
            DrawPcWindow(player, "dealer");
        }

        // If the plugin unloads mid-round, everyone still in gets their bet back.
        private void HsRefundAll()
        {
            foreach (var kv in hsBets) if (kv.Value.Out == 0 && hsPhase != HsPhase.Crashed) HsPay(kv.Key, kv.Value.Amount);
            hsBets.Clear();
        }

        // ---------------- ScrapCoin ----------------
        // A coin whose price in scrap drifts up and down over the wipe, with one random 1-hour spike every day.
        // Players buy coins with scrap and sell them back (a small fee each way). Kept in data/CropCircles_ScrapCoin.json.
        private class CoinData
        {
            public double Price;
            public List<double> History = new List<double>();
            public Dictionary<ulong, long> Holdings = new Dictionary<ulong, long>();
            public DateTime NextSpike;
            public DateTime SpikeEnd;
            public double SpikeMult = 1;
            public List<HitContract> Contracts = new List<HitContract>();   // Time To Kill
        }
        private class HitContract { public ulong Target; public string TargetName; public ulong Poster; public long Reward; public DateTime Until; }
        private CoinData coin;
        private Timer coinTimer;
        private readonly Dictionary<ulong, string> coinNote = new Dictionary<ulong, string>();
        private const int CoinHistoryMax = 2016;   // a week of 5-minute moves (the chart shows 1 hour, 1 day or 1 week)

        // A new wipe starts a new coin: price back to normal, everyone's holdings cleared.
        private void OnNewSave(string filename)
        {
            coin = new CoinData();
            SaveCoin();
            kitClaims = new Dictionary<ulong, Dictionary<string, DateTime>>();   // a new wipe: every kit's ready again
            SaveKits();
            raidProt = new Dictionary<ulong, DateTime>();   // and no base is raid protected
            SaveProt();
            pcChat.Clear(); pcChatDirty = true; SavePisscord();   // and #general starts empty
            sbStock = new HashSet<ulong>(); SbSave();   // last wipe's items are gone
        }

        private void SaveCoin() { if (coin != null) Interface.Oxide.DataFileSystem.WriteObject(Name + "_ScrapCoin", coin); }
        private bool CoinSpiking => coin != null && DateTime.UtcNow < coin.SpikeEnd;

        private void CoinStart()
        {
            if (coin == null) coin = new CoinData();
            if (coin.Price <= 0) coin.Price = Math.Max(1, config.CoinBasePrice);
            if (coin.History.Count == 0) coin.History.Add(coin.Price);
            if (coin.NextSpike == default(DateTime) || coin.NextSpike < DateTime.UtcNow.AddDays(-1)) coin.NextSpike = DateTime.UtcNow.AddHours(UnityEngine.Random.Range(1f, 24f));
            coinTimer?.Destroy();
            coinTimer = timer.Every(Mathf.Max(0.5f, config.CoinTickMinutes) * 60f, CoinTick);
        }

        private static double Gauss() => Math.Sqrt(-2 * Math.Log(1 - UnityEngine.Random.value * 0.999999)) * Math.Cos(2 * Math.PI * UnityEngine.Random.value);

        private void CoinTick()
        {
            var now = DateTime.UtcNow;
            if (now >= coin.NextSpike)
            {
                // the spike: one hour, a random size, then the next one at a random time tomorrow
                coin.SpikeEnd = coin.NextSpike.AddHours(1);
                coin.SpikeMult = UnityEngine.Random.Range(Mathf.Max(1f, config.CoinSpikeMin), Mathf.Max(config.CoinSpikeMin, config.CoinSpikeMax));
                coin.NextSpike = coin.NextSpike.Date.AddDays(1).AddHours(UnityEngine.Random.Range(0f, 24f));
                if (coin.NextSpike < now) coin.NextSpike = now.AddHours(UnityEngine.Random.Range(12f, 36f));
            }
            var target = Math.Log(Math.Max(1, config.CoinBasePrice) * (CoinSpiking ? coin.SpikeMult : 1));
            var pull = CoinSpiking ? 0.45 : 0.06;    // jumps up fast in a spike, drifts back slowly after
            var lp = Math.Log(coin.Price) + pull * (target - Math.Log(coin.Price)) + Gauss() * config.CoinVolatility;
            coin.Price = Math.Max(1, Math.Min(Math.Exp(lp), config.CoinBasePrice * 20));
            coin.History.Add(coin.Price);
            if (coin.History.Count > CoinHistoryMax) coin.History.RemoveRange(0, coin.History.Count - CoinHistoryMax);
            SaveCoin();
            foreach (var p in BasePlayer.activePlayerList)
                if (AppOpen(p, "wallet")) DrawPcWindow(p, "wallet");
        }

        private int CoinBuyPrice => Mathf.CeilToInt((float)(coin.Price * (1 + config.CoinFee)));
        private int CoinSellPrice => Mathf.Max(0, Mathf.FloorToInt((float)(coin.Price * (1 - config.CoinFee))));
        private long CoinsOf(BasePlayer player) { long n; return coin.Holdings.TryGetValue(player.userID, out n) ? n : 0; }

        // The Toke Browser sites only take ScrapCoin. Their prices are set in scrap and shown in SC at the coin's live
        // price, so a listing keeps its worth as SC moves (fewer SC while it's spiking). A sale under 1 SC isn't listed.
        private int ToSC(int scrap) => coin == null || coin.Price <= 0 ? 0 : Mathf.RoundToInt((float)(scrap / coin.Price));
        private int ToSCBuy(int scrap) => Mathf.Max(1, ToSC(scrap));   // anything for sale costs at least 1 SC
        private bool TakeCoins(BasePlayer player, long n)
        {
            var mine = CoinsOf(player);
            if (n <= 0 || mine < n) return false;
            coin.Holdings[player.userID] = mine - n;
            SaveCoin();
            RedrawWallet(player);
            return true;
        }
        // Your SC changed: every open window that shows it (the ScrapCoin app and Toke Browser's sites) is redrawn, once.
        private readonly HashSet<ulong> coinRedraw = new HashSet<ulong>();
        private void RedrawWallet(BasePlayer player)
        {
            if (player == null || !LaptopOpen(player) || !coinRedraw.Add(player.userID)) return;
            timer.Once(0.1f, () =>   // a moment later, so a page the click already redrew isn't drawn a second time
            {
                coinRedraw.Remove(player.userID);
                if (player == null || !player.IsConnected) return;
                if (AppOpen(player, "wallet")) DrawPcWindow(player, "wallet");
                float drawn; dealerDrawn.TryGetValue(player.userID, out drawn);
                if (AppOpen(player, "dealer") && !TokeOf(player).Menu && TokeOf(player).Edit == "" && Time.realtimeSinceStartup - drawn > 0.15f) DrawPcWindow(player, "dealer");   // (not while typing, nor twice for one click)
            });
        }
        private void GiveCoins(BasePlayer player, long n)
        {
            if (n <= 0) return;
            coin.Holdings[player.userID] = CoinsOf(player) + n;
            SaveCoin();
            RedrawWallet(player);
        }
        // the SC balance box at the top right of a Toke site (wide: as wide as the 300-wide card under it)
        private void ScBalanceBox(CuiElementContainer c, BasePlayer player, bool wide = false)
        {
            var w = wide ? 300f : 200f;
            AImg(c, page, wide ? "balance_wide.png" : "balance.png", 'R', 0, 6, w, 32);
            ATxt(c, page, "BALANCE", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 'R', w - 94, 6, 80, 32);
            ATxt(c, page, $"{CoinsOf(player)} SC", 14, FontBold, TextAnchor.MiddleRight, ColNeon, 'R', 12, 6, w - 108, 32);
        }

        // ScrapCoin: laid out like a crypto page (Robinhood). Left: the name, the price and its change, a line chart
        // with LIVE / 1D / 1W, and what ScrapCoin is. Right: a Buy / Sell card with the amount, the estimate and the button.
        private class CoinView { public bool Sell; public string Amount = "10"; public string Range = "day"; }
        private readonly Dictionary<ulong, CoinView> coinView = new Dictionary<ulong, CoinView>();
        private CoinView CoinViewOf(BasePlayer p) { CoinView v; if (!coinView.TryGetValue(p.userID, out v)) coinView[p.userID] = v = new CoinView(); return v; }
        private void CBtn(CuiElementContainer c, string cmd, char side, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.coin " + cmd, Color = "0 0 0 0" }, RectA(side, x, y, w, h) } });

        private void DrawWalletApp(CuiElementContainer c, BasePlayer player)
        {
            var v = CoinViewOf(player); var cur = CurrencyName();
            const string ink = "#F3EFFA", grey = "#A99FB8", line = "#35303D", card = "#201B29";
            // the range's prices
            var take = v.Range == "live" ? 12 : v.Range == "week" ? CoinHistoryMax : 288;
            var pts = coin.History.Skip(Math.Max(0, coin.History.Count - take)).ToList();
            if (pts.Count == 0) pts.Add(coin.Price);
            var price = Mathf.RoundToInt((float)coin.Price);
            var start = pts[0]; var diff = coin.Price - start; var pct = start > 0 ? diff / start * 100 : 0;
            var up = diff >= 0; var col = up ? TGreen : "#FF5C5C";
            AppIconEl(c, page, "wallet", RectA('L', 0, 4, 30, 30));
            ATxt(c, page, "ScrapCoin", 26, FontMarker, TextAnchor.MiddleLeft, Hex(ink), 'L', 38, 0, 300, 38);
            TT(c, $"{price} {cur}", 30, true, TextAnchor.MiddleLeft, ink, 'L', 0, 36, 460, 38);
            var chg = $"{(up ? "+" : "-")}{Math.Abs(Math.Round(diff))} {cur} ({(up ? "+" : "-")}{Math.Abs(pct).ToString("0.00", CultureInfo.InvariantCulture)}%)";
            var when = v.Range == "live" ? "Past hour" : v.Range == "week" ? "Past week" : "Past day";
            var cw = TextWidth(chg, 13, true);
            TT(c, chg, 13, true, TextAnchor.MiddleLeft, col, 'L', 0, 74, cw + 4, 20);
            TT(c, when, 13, false, TextAnchor.MiddleLeft, grey, 'L', cw + 8, 74, 120, 20);
            if (CoinSpiking)
            {
                var px = cw + 16 + TextWidth(when, 13, false);
                TPill(c, TGreen, 'L', px, 74, 76, 20);
                TT(c, "PUMPING", 11, true, TextAnchor.MiddleCenter, "#12200A", 'L', px, 74, 76, 20);
            }
            // the line chart: one thin column per 2 px joins each point to the next
            const float cx0 = 0f, cy0 = 104f, cwid = 460f, chei = 196f; const int cols = 230;
            var lo = pts.Min(); var hi = pts.Max(); if (hi - lo < 1e-6) { lo -= 1; hi += 1; }
            float prevY = 0;
            for (var j = 0; j < cols; j++)
            {
                var t = pts.Count == 1 ? 0 : j / (float)(cols - 1) * (pts.Count - 1);
                var i0 = Mathf.FloorToInt(t); var i1 = Mathf.Min(pts.Count - 1, i0 + 1);
                var val = pts[i0] + (pts[i1] - pts[i0]) * (t - i0);
                var y = cy0 + (1f - (0.06f + 0.88f * (float)((val - lo) / (hi - lo)))) * chei;
                if (j == 0) prevY = y;
                var top = Mathf.Min(y, prevY); var bot = Mathf.Max(y, prevY) + 2.5f;
                APanel(c, page, col, 'L', cx0 + j * 2f, top, 2.2f, bot - top);
                prevY = y;
            }
            TTint(c, "tube_dot.png", col, 'L', cx0 + cwid - 6, prevY - 3, 9, 9);
            // range tabs
            var tabs = new[] { new[] { "live", "LIVE" }, new[] { "day", "1D" }, new[] { "week", "1W" } };
            var tx = 0f;
            for (var k = 0; k < tabs.Length; k++)
            {
                var w = TextWidth(tabs[k][1], 12, true) + (k == 0 ? 10 : 0);
                if (k == 0) TTint(c, "tube_dot.png", col, 'L', tx, 320, 6, 6);
                TT(c, tabs[k][1], 12, true, TextAnchor.MiddleLeft, ink, 'L', tx + (k == 0 ? 10 : 0), 312, w + 4, 22);
                if (v.Range == tabs[k][0]) APanel(c, page, col, 'L', tx, 336, w, 2);
                CBtn(c, "range " + tabs[k][0], 'L', tx - 6, 308, w + 12, 32);
                tx += w + 26;
            }
            APanel(c, page, line, 'L', 0, 346, 460, 1);
            TT(c, "About ScrapCoin", 16, true, TextAnchor.MiddleLeft, ink, 'L', 0, 352, 460, 24);
            TT(c, $"ScrapCoin is paid for in {cur}. Its price moves every {Mathf.RoundToInt(config.CoinTickMinutes)} min and spikes for an hour once a day. {Mathf.RoundToInt(config.CoinFee * 100)}% fee on every trade. A new wipe starts it again.",
                12, false, TextAnchor.UpperLeft, grey, 'L', 0, 378, 460, 58);

            // your balance, top right (like Dealer.net)
            // the Buy / Sell card (rounded), with your balance above it at the same width
            const float bx = 484f;
            AImg(c, page, "balance_wide.png", 'L', bx, 6, 300, 32);
            ATxt(c, page, "BALANCE", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 'L', bx + 14, 6, 80, 32);
            ATxt(c, page, $"{CoinsOf(player)} SC", 14, FontBold, TextAnchor.MiddleRight, ColNeon, 'L', bx + 96, 6, 192, 32);   // your SC, the same balance every app shows (scrap is under Cash)
            AImg(c, page, "coin_card.png", 'L', bx, 44, 300, 392);
            var modes = new[] { new[] { "buy", "Buy SC" }, new[] { "sell", "Sell SC" } };
            for (var k = 0; k < 2; k++)
            {
                var on = v.Sell == (k == 1); var x = bx + 20 + k * 100;
                TT(c, modes[k][1], 15, true, TextAnchor.MiddleLeft, on ? ink : grey, 'L', x, 54, 96, 32);
                if (on) APanel(c, page, TGreen, 'L', x, 86, TextWidth(modes[k][1], 15, true), 2);
                CBtn(c, "mode " + modes[k][0], 'L', x, 52, 92, 38);
            }
            APanel(c, page, line, 'L', bx + 1, 92, 298, 1);
            var mine = CoinsOf(player); var bal = GetBalance(player);
            var each = v.Sell ? CoinSellPrice : CoinBuyPrice;
            long can = v.Sell ? mine : (each > 0 ? bal / each : 0);
            long n = v.Amount == "max" ? can : long.Parse(v.Amount);
            Action<string, string, float> row = (label, value, y) =>
            {
                TT(c, label, 13, false, TextAnchor.MiddleLeft, ink, 'L', bx + 20, y, 130, 30);
                TT(c, value, 13, true, TextAnchor.MiddleRight, ink, 'L', bx + 140, y, 140, 30);
            };
            Action<string, float> box = (text, y) =>
            {
                APanel(c, page, line, 'L', bx + 150, y, 130, 30);
                APanel(c, page, "#14111A", 'L', bx + 151, y + 1, 128, 28);
                TT(c, text, 13, true, TextAnchor.MiddleRight, ink, 'L', bx + 156, y, 116, 30);
            };
            TT(c, v.Sell ? "Get paid in" : "Pay with", 13, false, TextAnchor.MiddleLeft, ink, 'L', bx + 20, 104, 130, 30);
            box(cur.Substring(0, 1).ToUpper() + cur.Substring(1), 104);
            TT(c, "Amount", 13, false, TextAnchor.MiddleLeft, ink, 'L', bx + 20, 142, 130, 30);
            box(v.Amount == "max" ? $"Max ({can}) SC" : $"{n} SC", 142);
            var amts = new[] { "10", "100", "1000", "max" };
            for (var k = 0; k < 4; k++)
            {
                var x = bx + 20 + k * 67f; var on = v.Amount == amts[k];
                TPill(c, on ? ink : TChip, 'L', x, 182, 59, 26);
                TT(c, amts[k] == "max" ? "Max" : amts[k], 12, true, TextAnchor.MiddleCenter, on ? TDark : ink, 'L', x, 182, 59, 26);
                CBtn(c, "amount " + amts[k], 'L', x, 182, 59, 26);
            }
            row("Estimated price", $"{each} {cur}", 218);
            APanel(c, page, line, 'L', bx + 20, 252, 260, 1);
            row(v.Sell ? "You get" : "Estimated cost", $"{n * each} {cur}", 258);
            TT(c, "You own", 12, false, TextAnchor.MiddleLeft, grey, 'L', bx + 20, 290, 130, 22);
            TT(c, $"{mine} SC", 12, true, TextAnchor.MiddleRight, grey, 'L', bx + 140, 290, 140, 22);
            TT(c, "Cash", 12, false, TextAnchor.MiddleLeft, grey, 'L', bx + 20, 310, 130, 22);
            TT(c, $"{bal} {cur}", 12, true, TextAnchor.MiddleRight, grey, 'L', bx + 140, 310, 140, 22);
            var ok = n > 0 && n <= can;
            TPill(c, ok ? TGreen : TChip, 'L', bx + 20, 344, 260, 38);
            TT(c, v.Sell ? "Sell" : "Buy", 15, true, TextAnchor.MiddleCenter, ok ? "#12200A" : grey, 'L', bx + 20, 344, 260, 38);
            CBtn(c, "go", 'L', bx + 20, 344, 260, 38);
            string note;
            if (coinNote.TryGetValue(player.userID, out note)) ATxt(c, page, note, 13, FontRegular, TextAnchor.UpperCenter, Hex(ink), 'L', bx + 20, 394, 260, 40);
        }

        [ConsoleCommand("cropcircles.coin")]
        private void CmdCoin(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !AppOpen(player, "wallet")) return;
            var v = CoinViewOf(player);
            var act = arg.GetString(0); var opt = arg.GetString(1);
            switch (act)
            {
                case "mode": v.Sell = opt == "sell"; DrawPcWindow(player, "wallet"); return;
                case "amount": if (opt == "10" || opt == "100" || opt == "1000" || opt == "max") { v.Amount = opt; DrawPcWindow(player, "wallet"); } return;
                case "range": if (opt == "live" || opt == "day" || opt == "week") { v.Range = opt; DrawPcWindow(player, "wallet"); } return;
                case "go": CoinTrade(player, !v.Sell, v.Amount); return;
                case "buy": case "sell": CoinTrade(player, act == "buy", arg.GetString(1, "1")); return;
            }
        }

        private void CoinTrade(BasePlayer player, bool buy, string what)
        {
            long asked;
            if (what != "max" && (!long.TryParse(what, out asked) || asked <= 0)) return;
            var mine = CoinsOf(player);
            string note;
            if (buy)
            {
                var each = CoinBuyPrice;
                var can = each > 0 ? GetBalance(player) / each : 0;
                long n = what == "max" ? can : Math.Min(can, long.Parse(what));  // (checked above)
                if (n <= 0) note = $"<color=#FF8A8A>Not enough {CurrencyName()}.</color> One SC costs {each}.";
                else if (!TakeBalance(player, (int)(n * each))) note = "<color=#FF8A8A>Payment failed.</color> Nothing was charged.";
                else { coin.Holdings[player.userID] = mine + n; note = $"<color=#9BE33A>Bought {n} SC</color> for {n * each} {CurrencyName()}."; }
            }
            else
            {
                long n = what == "max" ? mine : Math.Min(mine, long.Parse(what));
                if (n <= 0) note = "<color=#FF8A8A>You don't own any SC.</color>";
                else
                {
                    var pay = (int)(n * CoinSellPrice);
                    coin.Holdings[player.userID] = mine - n;
                    PayOut(player, pay);
                    note = $"<color=#9BE33A>Sold {n} SC</color> for {pay} {CurrencyName()}.";
                }
            }
            coinNote[player.userID] = note;
            SaveCoin();
            DrawPcWindow(player, "wallet");
            timer.Once(6f, () => { string cur; if (coinNote.TryGetValue(player.userID, out cur) && cur == note) { coinNote.Remove(player.userID); if (player != null && AppOpen(player, "wallet")) DrawPcWindow(player, "wallet"); } });
        }

        // Pays out currency; scrap comes in full stacks so big payouts don't overflow a slot.
        private void PayOut(BasePlayer player, int amount)
        {
            if (amount <= 0) return;
            var cur = config.Currency.ToLowerInvariant();
            if (cur == "economics" || cur == "serverrewards") { Refund(player, amount); return; }
            var def = ItemManager.FindItemDefinition(config.ScrapItem);
            var stack = def == null ? amount : Math.Max(1, def.stackable);
            while (amount > 0) { var n = Math.Min(stack, amount); Refund(player, n); amount -= n; }
        }

        // ---------------- GrowTube ----------------
        // Laid out like YouTube and everything clicks: chips, pages, search, Shorts, likes, subscribe,
        // Watch later, history and notifications. Videos never play: the player shows YouTube's error, and the
        // description holds the tip. Likes, subscribers, views, history and Watch later are saved.
        private class TubeVideo { public string Cover, Title, Len, Topic, Ago, Desc; public int ViewsK, LikesK; }
        private static readonly string[] TubeTopics = { "All", "Planters", "Watering", "Light", "Genes", "Clones", "Selling" };
        private static readonly TubeVideo[] TubeVideos =
        {
            new TubeVideo { Cover = "tube_1.png", Title = "Planter boxes 101 (big yields)", Len = "8:42", Topic = "Planters", ViewsK = 274, Ago = "1 day ago", LikesK = 12, Desc = "Large planters hold 9 plants and small ones hold 3. Fill every spot and build them under a roof." },
            new TubeVideo { Cover = "tube_2.png", Title = "NEVER let your plants dry out", Len = "6:15", Topic = "Watering", ViewsK = 411, Ago = "2 days ago", LikesK = 18, Desc = "Thirsty plants grow slow and dry ones wither. Fill the planter with water and top it up every visit." },
            new TubeVideo { Cover = "tube_3.png", Title = "Light and heat hacks", Len = "11:03", Topic = "Light", ViewsK = 548, Ago = "3 days ago", LikesK = 21, Desc = "Plants want plenty of light and a warm spot. Grow indoors under ceiling lights and keep a heater close in the snow." },
            new TubeVideo { Cover = "tube_4.png", Title = "Genes explained: G Y H W X", Len = "14:27", Topic = "Genes", ViewsK = 685, Ago = "4 days ago", LikesK = 25, Desc = "G grows faster, Y yields more and H handles the cold. W drinks more water and X does nothing, so breed them out." },
            new TubeVideo { Cover = "tube_5.png", Title = "Why {top} clones are worth it", Len = "9:58", Topic = "Clones", ViewsK = 822, Ago = "5 days ago", LikesK = 33, Desc = "Skip the seed lottery. Buy clones at the clone shop and plant the strain you want straight away." },
            new TubeVideo { Cover = "tube_6.png", Title = "How to sell like a pro (Dealer PC)", Len = "7:31", Topic = "Selling", ViewsK = 959, Ago = "6 days ago", LikesK = 40, Desc = "Sit at a dealer PC and open silkroad.onion in Toke Browser. Buyers post Wanted orders: fill the best ones first." },
            new TubeVideo { Cover = "tube_7.png", Title = "Large vs small planters: which wins?", Len = "10:12", Topic = "Planters", ViewsK = 196, Ago = "1 week ago", LikesK = 9, Desc = "A large planter grows 9 plants in one box and a small one grows 3. Go large if you have the space." },
            new TubeVideo { Cover = "tube_8.png", Title = "Sprinklers vs water jugs", Len = "5:48", Topic = "Watering", ViewsK = 233, Ago = "2 weeks ago", LikesK = 11, Desc = "A sprinkler fed by a water pump keeps a whole room watered. Jugs work too, but you have to keep coming back." },
            new TubeVideo { Cover = "tube_9.png", Title = "One ceiling light, nine plants", Len = "12:40", Topic = "Light", ViewsK = 307, Ago = "3 weeks ago", LikesK = 14, Desc = "Hang a ceiling light over a large planter and all 9 plants get light, day or night." },
            new TubeVideo { Cover = "tube_10.png", Title = "Breeding the perfect six-gene plant", Len = "16:05", Topic = "Genes", ViewsK = 512, Ago = "1 month ago", LikesK = 27, Desc = "Plant your best clone in the middle with better ones round it. Keep the seedlings that come out with more G and Y." },
            new TubeVideo { Cover = "tube_11.png", Title = "Every strain ranked by yield", Len = "13:22", Topic = "Clones", ViewsK = 438, Ago = "1 month ago", LikesK = 19, Desc = "{top} yields the most and {low} the least. Pick the strain that pays back its clones the fastest." },
            new TubeVideo { Cover = "tube_12.png", Title = "Bags vs boxes: which deal pays most?", Len = "8:09", Topic = "Selling", ViewsK = 366, Ago = "2 months ago", LikesK = 16, Desc = "A bag pays the most per gram, a box shifts the most buds in one go. Sell small when you have the time." },
        };
        private static readonly string[] TubeShortTitles = { "Watering in 5 seconds", "Rate my grow out of 10", "When the raid hits your grow", "POV: you forgot to water" };
        private static readonly int[] TubeShortLikesK = { 41, 63, 88, 57 };
        private class TubeData
        {
            public Dictionary<string, List<ulong>> Likes = new Dictionary<string, List<ulong>>();
            public Dictionary<string, List<ulong>> Dislikes = new Dictionary<string, List<ulong>>();
            public List<ulong> Subs = new List<ulong>();     // (old: subscribing used to be opt-in)
            public List<ulong> Unsubs = new List<ulong>();   // everyone is subscribed to CropCircles TV unless they unsubscribe
            public Dictionary<string, long> Views = new Dictionary<string, long>();
            public Dictionary<ulong, List<int>> History = new Dictionary<ulong, List<int>>();
            public Dictionary<ulong, List<int>> Later = new Dictionary<ulong, List<int>>();
        }
        private TubeData tube;
        private void SaveTube() { if (tube != null) Interface.Oxide.DataFileSystem.WriteObject(Name + "_GrowTube", tube); }

        // What each player is looking at (not saved).
        private class TubeView { public string Page = "home", Query = "", Note, Pid = ""; public int Chip, Num, Vid, Short; public bool Bell, BellSeen, Help, Edit; }
        private readonly Dictionary<ulong, TubeView> tubeView = new Dictionary<ulong, TubeView>();
        private TubeView TubeOf(BasePlayer p) { TubeView v; if (!tubeView.TryGetValue(p.userID, out v)) tubeView[p.userID] = v = new TubeView(); return v; }
        private readonly System.Random tubeRng = new System.Random();
        private const string TText = "#F3EFFA", TMuted = "#A99FB8", TChip = "#2A2433", TLine = "#35303D", TDark = "#0F0D14", TGreen = "#9BE33A";

        private string TubePid()
        {
            const string abc = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
            var s = new char[16]; for (var i = 0; i < 16; i++) s[i] = abc[tubeRng.Next(abc.Length)]; return new string(s);
        }
        private string TubeFill(string s)
        {
            if (s.IndexOf('{') < 0) return s;
            var list = config.Strains.Where(st => st != null).OrderByDescending(st => BudYield(st)).ToList();
            return s.Replace("{top}", list.Count > 0 ? list[0].Name : "Blue Dream").Replace("{low}", list.Count > 0 ? list[list.Count - 1].Name : "Home Grown");
        }
        private static string TubeNum(long n)
        {
            var inv = CultureInfo.InvariantCulture;
            if (n < 1000) return n.ToString(inv);
            if (n < 100000) return (Math.Floor(n / 100.0) / 10.0).ToString("0.#", inv) + "K";
            if (n < 1000000) return (n / 1000).ToString(inv) + "K";
            return (Math.Floor(n / 100000.0) / 10.0).ToString("0.#", inv) + "M";
        }
        private long TubeViews(int i) { long x; tube.Views.TryGetValue("v" + i, out x); return TubeVideos[i].ViewsK * 1000L + x; }
        private static int TubeCount(Dictionary<string, List<ulong>> d, string k) { List<ulong> l; return d.TryGetValue(k, out l) ? l.Count : 0; }
        private static bool TubeHas(Dictionary<string, List<ulong>> d, string k, ulong id) { List<ulong> l; return d.TryGetValue(k, out l) && l.Contains(id); }
        private static void TubeSet(Dictionary<string, List<ulong>> d, string k, ulong id, bool on)
        {
            List<ulong> l; if (!d.TryGetValue(k, out l)) d[k] = l = new List<ulong>();
            l.Remove(id); if (on) l.Add(id);
        }
        private static List<int> TubeList(Dictionary<ulong, List<int>> d, ulong id) { List<int> l; if (!d.TryGetValue(id, out l)) d[id] = l = new List<int>(); return l; }
        private bool TubeSubbed(BasePlayer p) => !tube.Unsubs.Contains(p.userID);
        private string TubeSubsText() => TubeNum(12400 - tube.Unsubs.Count) + " subscribers";
        private void TubeVote(string key, bool up, ulong id)
        {
            if (up) { TubeSet(tube.Likes, key, id, !TubeHas(tube.Likes, key, id)); TubeSet(tube.Dislikes, key, id, false); }
            else { TubeSet(tube.Dislikes, key, id, !TubeHas(tube.Dislikes, key, id)); TubeSet(tube.Likes, key, id, false); }
        }
        private string TubeSave(ulong id, int i)
        {
            var l = TubeList(tube.Later, id);
            if (l.Remove(i)) return "Removed from Watch later";
            l.Insert(0, i); return "Saved to Watch later";
        }

        // The videos a page shows, in order.
        private List<int> TubeShown(BasePlayer player, TubeView v)
        {
            var all = Enumerable.Range(0, TubeVideos.Length);
            switch (v.Page)
            {
                case "history": return TubeList(tube.History, player.userID).ToList();
                case "later": return TubeList(tube.Later, player.userID).ToList();
                case "liked": return all.Where(i => TubeHas(tube.Likes, "v" + i, player.userID)).ToList();
                case "subs": return all.ToList();
                case "search": return TubeSearch(v.Query);
                default: return all.Where(i => v.Chip == 0 || TubeVideos[i].Topic == TubeTopics[v.Chip]).ToList();
            }
        }

        // Search: a video matches if any word you typed is in its title, topic or description (title and topic
        // count more), best matches first. Little words (a, to, the...) only count if they're all you typed.
        private List<int> TubeSearch(string query)
        {
            var words = query.ToLowerInvariant().Split(new[] { ' ', ',', '.', '?', '!' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            var big = words.Where(w => w.Length > 2).ToList(); if (big.Count > 0) words = big;
            return Enumerable.Range(0, TubeVideos.Length).Select(i =>
            {
                var head = (TubeFill(TubeVideos[i].Title) + " " + TubeVideos[i].Topic).ToLowerInvariant();
                var body = TubeFill(TubeVideos[i].Desc).ToLowerInvariant();
                var score = words.Sum(w => (head.Contains(w) ? 2 : 0) + (body.Contains(w) ? 1 : 0));
                return new { i, score };
            }).Where(r => r.score > 0).OrderByDescending(r => r.score).ThenBy(r => r.i).Select(r => r.i).ToList();
        }

        // small drawing helpers (on the app's page)
        private void TBtn(CuiElementContainer c, string cmd, char side, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.tube " + cmd, Color = "0 0 0 0" }, RectA(side, x, y, w, h) } });
        private void TTint(CuiElementContainer c, string file, string hex, char side, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { Raw(file, Hex(hex)), RectA(side, x, y, w, h) } });
        private void TT(CuiElementContainer c, string text, int size, bool bold, TextAnchor align, string hex, char side, float x, float y, float w, float h) =>
            ATxt(c, page, text, size, bold ? FontBold : FontRegular, align, Hex(hex), side, x, y, w, h);
        // A pill: two round ends (tube_dot.png) and a middle. Only the round ends' edges are see-through.
        private void TPill(CuiElementContainer c, string hex, char side, float x, float y, float w, float h)
        {
            if (side == 'C') { TTint(c, "tube_dot.png", hex, 'C', x - w / 2 + h / 2, y, h, h); TTint(c, "tube_dot.png", hex, 'C', x + w / 2 - h / 2, y, h, h); APanel(c, page, hex, 'C', x, y, w - h, h); return; }
            TTint(c, "tube_dot.png", hex, side, x, y, h, h); TTint(c, "tube_dot.png", hex, side, x + w - h, y, h, h); APanel(c, page, hex, side, x + h / 2, y, w - h, h);
        }
        private void TBadge(CuiElementContainer c, string text, float x, float y)
        {
            var w = TextWidth(text, 10, true) + 10;
            APanel(c, page, "#0E0B12", 'L', x - w, y, w, 15);
            TT(c, text, 10, true, TextAnchor.MiddleCenter, TText, 'L', x - w, y, w, 15);
        }
        // A scroll area with a scroll bar. Draw into the returned name (as the parent), measured from the top of
        // the content; contentH is how tall the content is.
        private string TScroll(CuiElementContainer c, char side, float x, float y, float w, float h, float contentH)
        {
            var name = CuiHelper.GetGuid();
            c.Add(new CuiElement
            {
                Parent = page, Name = name,
                Components =
                {
                    new CuiImageComponent { Color = "0 0 0 0" },
                    new CuiScrollViewComponent
                    {
                        Vertical = true, Horizontal = false, MovementType = UnityEngine.UI.ScrollRect.MovementType.Clamped,
                        Inertia = true, DecelerationRate = 0.2f, ScrollSensitivity = 24f,
                        ContentTransform = new CuiRectTransform { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = $"0 {F(-Mathf.Max(h, contentH))}", OffsetMax = "0 0" },
                        VerticalScrollbar = new CuiScrollbar { Size = 6f, AutoHide = false, HandleColor = Hex("#4A4458"), HighlightColor = Hex("#5C5570"), PressedColor = Hex("#6E6684"), TrackColor = Hex("#1A1621") }
                    },
                    RectA(side, x, y, w, h)
                }
            });
            return name;
        }

        private void DrawTubeApp(CuiElementContainer c, BasePlayer player)
        {
            if (tube == null) tube = new TubeData();
            var v = TubeOf(player);
            var watch = v.Page == "watch";
            var x0 = watch ? 0f : 160f;
            if (watch) TubeWatch(c, player, v);
            else if (v.Page == "shorts") TubeShortsPage(c, player, v, x0);
            else if (v.Page == "you") TubeYou(c, player, v, x0);
            else if (v.Page == "subs" && !TubeSubbed(player)) TubeSubsEmpty(c, x0);
            else if (v.Page == "home" || v.Page == "subs") TubeGrid(c, player, v, x0);
            else TubeListPage(c, player, v, x0);
            if (!watch) TubeSide(c, player, v);
            TubeTop(c, player, v);
            if (v.Bell) TubeBell(c, player);
            if (!string.IsNullOrEmpty(v.Note))
            {
                var w = TextWidth(v.Note, 12, true) + 32;
                TPill(c, TLine, 'L', 12, 398, w, 30);
                TT(c, v.Note, 12, true, TextAnchor.MiddleCenter, TText, 'L', 12, 398, w, 30);
            }
        }

        private void TubeTop(CuiElementContainer c, BasePlayer player, TubeView v)
        {
            AImg(c, page, "app_tube.png", 'L', 2, 6, 28, 28);
            ATxt(c, page, "GrowTube", 24, FontMarker, TextAnchor.MiddleLeft, Hex(TText), 'L', 36, 0, 150, 40);
            TT(c, "GB", 8, false, TextAnchor.UpperLeft, TMuted, 'L', 186, 6, 20, 12);
            TBtn(c, "home", 'L', 0, 4, 180, 32);
            // search: a rounded box with a magnifier, the button on its right, and the mic
            TPill(c, TLine, 'C', -6, 3, 288, 34);
            TPill(c, "#14111A", 'C', -21.5f, 4, 255, 32);
            APanel(c, page, TChip, 'C', 105.5f, 4, 31, 32);
            TTint(c, "tube_dot.png", TChip, 'C', 121, 4, 32, 32);
            TTint(c, "app_search.png", TMuted, 'C', -132, 12, 16, 16);
            if (v.Edit)   // clicked: takes the keyboard until Enter or clicking away
                c.Add(new CuiElement
                {
                    Parent = page, Name = CuiHelper.GetGuid(),
                    Components =
                    {
                        new CuiInputFieldComponent { Command = "cropcircles.tube find", FontSize = 13, Font = FontRegular, Align = TextAnchor.MiddleLeft, Color = Hex(TText), CharsLimit = 40, Autofocus = true },
                        new CuiNeedsKeyboardComponent(),
                        RectA('C', -16, 4, 204, 32)
                    }
                });
            else TBtn(c, "edit", 'C', -16, 4, 204, 32);
            TTint(c, "app_search.png", TText, 'C', 113.5f, 11, 18, 18);
            TBtn(c, "search", 'C', 113.5f, 3, 48, 34);
            TTint(c, "tube_dot.png", TChip, 'C', 164, 4, 32, 32);
            TTint(c, "tube_mic.png", TText, 'C', 164, 12, 16, 16);
            TBtn(c, "mic", 'C', 164, 4, 32, 32);
            // right: Create, the bell and you
            TPill(c, TChip, 'R', 80, 4, 84, 32);
            TTint(c, "tube_plus.png", TText, 'R', 136, 12, 16, 16);
            TT(c, "Create", 13, true, TextAnchor.MiddleLeft, TText, 'R', 86, 4, 46, 32);
            TBtn(c, "create", 'R', 80, 4, 84, 32);
            TTint(c, "tube_dot.png", TChip, 'R', 40, 4, 32, 32);
            TTint(c, "tube_bell.png", TText, 'R', 46, 10, 20, 20);
            if (TubeSubbed(player) && !v.BellSeen)
            {
                TTint(c, "tube_dot.png", "#E5202E", 'R', 38, 4, 16, 16);
                TT(c, "3", 10, true, TextAnchor.MiddleCenter, "#FFFFFF", 'R', 38, 4, 16, 16);
            }
            TBtn(c, "bell", 'R', 40, 4, 32, 32);
            AvatarA(c, page, player.userID, player.displayName, 'R', 0, 5, 30, "avatar_mask_win.png");
            TBtn(c, "you", 'R', 0, 5, 30, 30);
        }

        private void TubeSide(CuiElementContainer c, BasePlayer player, TubeView v)
        {
            var main = new[] { new[] { "home", "Home", "tube_home.png" }, new[] { "shorts", "Shorts", "tube_shorts.png" }, new[] { "you", "You", "tube_you.png" }, new[] { "subs", "Subscriptions", "tube_subs.png" } };
            for (var i = 0; i < main.Length; i++)
            {
                var y = 48f + i * 38f; var on = v.Page == main[i][0];
                if (on) TPill(c, TChip, 'L', 4, y, 140, 34);
                TTint(c, main[i][2], TText, 'L', 16, y + 7, 20, 20);
                TT(c, main[i][1], 13, on, TextAnchor.MiddleLeft, TText, 'L', 48, y, 90, 34);
                if (i >= 2) TTint(c, "tube_down.png", TText, 'L', 124, y + 11, 12, 12);
                TBtn(c, main[i][0], 'L', 4, y, 140, 34);
            }
            APanel(c, page, TLine, 'L', 12, 204, 128, 1);
            TT(c, "Subscriptions", 13, true, TextAnchor.MiddleLeft, TText, 'L', 16, 210, 130, 22);
            if (TubeSubbed(player))
            {
                AImg(c, page, "logo.png", 'L', 16, 236, 22, 22);
                TT(c, "CropCircles TV", 12, false, TextAnchor.MiddleLeft, TText, 'L', 46, 236, 100, 22);
                TBtn(c, "subs", 'L', 4, 232, 140, 30);
            }
            else TT(c, "Subscribe to see channels here.", 11, false, TextAnchor.UpperLeft, TMuted, 'L', 16, 236, 130, 30);
            APanel(c, page, TLine, 'L', 12, 274, 128, 1);
            var mine = new[] { new[] { "history", "History", "tube_history.png" }, new[] { "later", "Watch later", "tube_later.png" }, new[] { "liked", "Liked videos", "tube_like.png" } };
            for (var i = 0; i < mine.Length; i++)
            {
                var y = 282f + i * 34f; var on = v.Page == mine[i][0];
                if (on) TPill(c, TChip, 'L', 4, y, 140, 32);
                TTint(c, mine[i][2], TText, 'L', 17, y + 7, 18, 18);
                TT(c, mine[i][1], 12, on, TextAnchor.MiddleLeft, TText, 'L', 48, y, 90, 32);
                TBtn(c, mine[i][0], 'L', 4, y, 140, 32);
            }
            TT(c, "How GrowTube works", 10, false, TextAnchor.MiddleLeft, TMuted, 'L', 16, 396, 130, 14);
            TBtn(c, "help", 'L', 16, 396, 110, 14);
            TT(c, "Terms  Privacy  More", 10, false, TextAnchor.MiddleLeft, TMuted, 'L', 16, 412, 130, 14);
            TBtn(c, "terms", 'L', 16, 412, 110, 14);
        }

        // One video in a grid: cover, length, the channel's logo, title, channel and views, and the ⋮ (Watch later).
        private void TubeCard(CuiElementContainer c, int i, float x, float y, float w, float h)
        {
            var vd = TubeVideos[i]; var title = TubeFill(vd.Title);
            AImg(c, page, vd.Cover, 'L', x, y, w, h);
            TBadge(c, vd.Len, x + w - 6, y + h - 21);
            TBtn(c, "watch " + i, 'L', x, y, w, h);
            AImg(c, page, "logo.png", 'L', x, y + h + 8, 26, 26);
            var tw = w - 52; var lines = Mathf.Min(2, TextLines(title, 12, tw, true));
            TT(c, title, 12, true, TextAnchor.UpperLeft, TText, 'L', x + 34, y + h + 6, tw, 30);
            TBtn(c, "watch " + i, 'L', x + 34, y + h + 6, tw, lines * 14);
            var my = y + h + 8 + lines * 14;
            TT(c, "CropCircles TV", 11, false, TextAnchor.UpperLeft, TMuted, 'L', x + 34, my, tw, 14);
            TT(c, $"{TubeNum(TubeViews(i))} views · {vd.Ago}", 11, false, TextAnchor.UpperLeft, TMuted, 'L', x + 34, my + 14, tw + 14, 14);
            TTint(c, "tube_more.png", TText, 'L', x + w - 14, y + h + 8, 14, 14);
            TBtn(c, "save " + i, 'L', x + w - 18, y + h + 4, 20, 24);
        }

        private void TubeGrid(CuiElementContainer c, BasePlayer player, TubeView v, float x0)
        {
            var vw = 784f - x0; var w = (vw - 42f) / 3f; var h = w * 9f / 16f; var step = h + 64f;
            var left = x0;
            var list = TubeShown(player, v);
            if (v.Page == "home")
            {
                var cx = left;
                for (var i = 0; i < TubeTopics.Length; i++)
                {
                    var cw = 20 + TextWidth(TubeTopics[i], 12, true); var on = i == v.Chip;
                    TPill(c, on ? TText : TChip, 'L', cx, 48, cw, 28);
                    TT(c, TubeTopics[i], 12, true, TextAnchor.MiddleCenter, on ? TDark : TText, 'L', cx, 48, cw, 28);
                    TBtn(c, "chip " + i, 'L', cx, 48, cw, 28);
                    cx += cw + 8;
                }
            }
            else TT(c, "Latest from CropCircles TV", 16, true, TextAnchor.MiddleLeft, TText, 'L', left, 46, 400, 30);
            // every video, in a scroll area below the chips
            var was = page;
            page = TScroll(c, 'L', x0, 82, vw, 354, ((list.Count + 2) / 3) * step + 4);
            for (var k = 0; k < list.Count; k++) TubeCard(c, list[k], (k % 3) * (w + 16), 4 + (k / 3) * step, w, h);
            page = was;
        }

        private void TubeSubsEmpty(CuiElementContainer c, float x0)
        {
            var gw = 784f - x0; var mid = x0 + gw / 2f;
            TTint(c, "tube_subs.png", TText, 'L', mid - 32, 104, 64, 64);
            TT(c, "Don't miss new videos", 20, true, TextAnchor.MiddleCenter, TText, 'L', x0, 182, gw, 30);
            TT(c, "Subscribe to CropCircles TV to see their latest videos here.", 13, false, TextAnchor.MiddleCenter, TMuted, 'L', x0, 212, gw, 22);
            TPill(c, TText, 'L', mid - 50, 248, 100, 34);
            TT(c, "Subscribe", 13, true, TextAnchor.MiddleCenter, TDark, 'L', mid - 50, 248, 100, 34);
            TBtn(c, "sub", 'L', mid - 50, 248, 100, 34);
        }

        // History, Watch later, Liked videos and search results: a list with the cover on the left.
        private void TubeListPage(CuiElementContainer c, BasePlayer player, TubeView v, float x0)
        {
            var list = TubeShown(player, v);
            var head = v.Page == "search" ? $"Results for \"{v.Query}\"" : v.Page == "history" ? "History" : v.Page == "later" ? "Watch later" : "Liked videos";
            TT(c, head, 18, true, TextAnchor.MiddleLeft, TText, 'L', x0, 44, 440, 32);
            TT(c, list.Count == 1 ? "1 video" : $"{list.Count} videos", 12, false, TextAnchor.MiddleRight, TMuted, 'R', 0, 44, 120, 32);
            if (list.Count == 0)
            {
                var empty = v.Page == "search" ? "No results found. Try different words." : v.Page == "history" ? "Videos you watch will show up here."
                    : v.Page == "later" ? "Save videos to watch later. They'll show up here." : "Videos you like will show up here.";
                TT(c, empty, 13, false, TextAnchor.MiddleCenter, TMuted, 'L', x0, 180, 784 - x0, 40);
                return;
            }
            var vw = 784f - x0; var was = page;
            page = TScroll(c, 'L', x0, 80, vw, 356, list.Count * 112f);
            for (var k = 0; k < list.Count; k++)
            {
                var i = list[k]; var vd = TubeVideos[i]; var y = 4f + k * 112f; var title = TubeFill(vd.Title);
                AImg(c, page, vd.Cover, 'L', 0, y, 176, 99);
                TBadge(c, vd.Len, 170, y + 78);
                TBtn(c, "watch " + i, 'L', 0, y, 176, 99);
                var tx = 190f; var tw = vw - tx - 40;
                var lines = Mathf.Min(2, TextLines(title, 14, tw, true));
                TT(c, title, 14, true, TextAnchor.UpperLeft, TText, 'L', tx, y, tw, 36);
                TBtn(c, "watch " + i, 'L', tx, y, tw, lines * 17);
                var my = y + lines * 17 + 4;
                TT(c, $"{TubeNum(TubeViews(i))} views · {vd.Ago}", 11, false, TextAnchor.UpperLeft, TMuted, 'L', tx, my, tw, 14);
                AImg(c, page, "logo.png", 'L', tx, my + 20, 18, 18);
                TT(c, "CropCircles TV", 11, false, TextAnchor.MiddleLeft, TMuted, 'L', tx + 24, my + 20, 150, 18);
                TT(c, TubeFill(vd.Desc), 11, false, TextAnchor.UpperLeft, TMuted, 'L', tx, my + 44, tw, 28);
                TTint(c, "tube_more.png", TText, 'L', vw - 26, y + 2, 14, 14);
                TBtn(c, "drop " + i, 'L', vw - 32, y, 20, 24);
            }
            page = was;
        }

        // "You": you, your history, and the Watch later and Liked videos playlists.
        private void TubeYou(CuiElementContainer c, BasePlayer player, TubeView v, float x0)
        {
            var name = Clean(player.displayName, 24);
            var hist = TubeList(tube.History, player.userID);
            AvatarA(c, page, player.userID, player.displayName, 'L', x0, 48, 56, "avatar_mask_win.png");
            TT(c, name, 20, true, TextAnchor.MiddleLeft, TText, 'L', x0 + 70, 48, 400, 30);
            TT(c, $"@{name.Replace(" ", "")} · {hist.Count} watched", 12, false, TextAnchor.MiddleLeft, TMuted, 'L', x0 + 70, 78, 400, 20);
            var gw = 784f - x0; var w = (gw - 36f) / 4f; var h = w * 9f / 16f;
            TT(c, "History", 16, true, TextAnchor.MiddleLeft, TText, 'L', x0, 112, 200, 24);
            TPill(c, TChip, 'R', 0, 110, 72, 28);
            TT(c, "View all", 12, true, TextAnchor.MiddleCenter, TText, 'R', 0, 110, 72, 28);
            TBtn(c, "history", 'R', 0, 110, 72, 28);
            if (hist.Count == 0) TT(c, "Videos you watch will show up here.", 12, false, TextAnchor.MiddleLeft, TMuted, 'L', x0, 146, 400, 20);
            for (var k = 0; k < 4 && k < hist.Count; k++)
            {
                var i = hist[k]; var x = x0 + k * (w + 12);
                AImg(c, page, TubeVideos[i].Cover, 'L', x, 144, w, h);
                TBadge(c, TubeVideos[i].Len, x + w - 6, 144 + h - 21);
                TT(c, TubeFill(TubeVideos[i].Title), 12, true, TextAnchor.UpperLeft, TText, 'L', x, 144 + h + 4, w, 15);
                TBtn(c, "watch " + i, 'L', x, 144, w, h + 20);
            }
            TT(c, "Playlists", 16, true, TextAnchor.MiddleLeft, TText, 'L', x0, 272, 200, 24);
            var later = TubeList(tube.Later, player.userID);
            var liked = Enumerable.Range(0, TubeVideos.Length).Where(i => TubeHas(tube.Likes, "v" + i, player.userID)).ToList();
            var lists = new[] { new { Id = "later", Name = "Watch later", Icon = "tube_later.png", List = later }, new { Id = "liked", Name = "Liked videos", Icon = "tube_like.png", List = liked } };
            for (var k = 0; k < 2; k++)
            {
                var x = x0 + k * (w + 12); const float y = 300f; var l = lists[k];
                if (l.List.Count > 0) AImg(c, page, TubeVideos[l.List[0]].Cover, 'L', x, y, w, h);
                else { APanel(c, page, TChip, 'L', x, y, w, h); TTint(c, l.Icon, TMuted, 'L', x + w / 2 - 14, y + h / 2 - 14, 28, 28); }
                TBadge(c, l.List.Count == 1 ? "1 video" : $"{l.List.Count} videos", x + w - 6, y + h - 21);
                TT(c, l.Name, 12, true, TextAnchor.UpperLeft, TText, 'L', x, y + h + 4, w, 15);
                TT(c, "View full playlist", 11, false, TextAnchor.UpperLeft, TMuted, 'L', x, y + h + 20, w, 14);
                TBtn(c, l.Id, 'L', x, y, w, h + 34);
            }
        }

        // Watching: the player (always YouTube's error), title, channel, buttons, description, and Up next.
        private void TubeWatch(CuiElementContainer c, BasePlayer player, TubeView v)
        {
            var i = Mathf.Clamp(v.Vid, 0, TubeVideos.Length - 1); var vd = TubeVideos[i]; var id = player.userID;
            APanel(c, page, "#000000", 'L', 0, 48, 464, 261);
            TTint(c, "tube_alert.png", TText, 'L', 212, 104, 40, 40);
            TT(c, $"An error occurred. Please try again later. (Playback ID: {v.Pid})", 13, false, TextAnchor.UpperCenter, TText, 'L', 40, 154, 384, 36);
            if (v.Help) TT(c, "GrowTube can't play videos in Rust. The tip is in the description below.", 12, false, TextAnchor.UpperCenter, TMuted, 'L', 40, 194, 384, 32);
            else
            {
                TT(c, "Learn More", 12, true, TextAnchor.MiddleCenter, "#3EA6FF", 'L', 192, 194, 80, 18);
                TBtn(c, "learn", 'L', 192, 194, 80, 18);
            }
            APanel(c, page, "#4A4458", 'L', 12, 279, 440, 3);
            TTint(c, "tube_play.png", TText, 'L', 14, 287, 16, 16);
            TBtn(c, "play", 'L', 8, 284, 28, 22);
            TT(c, $"0:00 / {vd.Len}", 12, false, TextAnchor.MiddleLeft, TText, 'L', 40, 285, 120, 20);
            // under the player
            TT(c, TubeFill(vd.Title), 16, true, TextAnchor.MiddleLeft, TText, 'L', 0, 314, 464, 22);
            AImg(c, page, "logo.png", 'L', 0, 342, 36, 36);
            TT(c, "CropCircles TV", 14, true, TextAnchor.UpperLeft, TText, 'L', 44, 342, 110, 18);
            TT(c, TubeSubsText(), 11, false, TextAnchor.UpperLeft, TMuted, 'L', 44, 361, 110, 14);
            var subbed = TubeSubbed(player);
            TPill(c, subbed ? TChip : TText, 'L', 152, 344, 84, 32);
            TT(c, subbed ? "Subscribed" : "Subscribe", 12, true, TextAnchor.MiddleCenter, subbed ? TText : TDark, 'L', 152, 344, 84, 32);
            TBtn(c, "sub", 'L', 152, 344, 84, 32);
            var liked = TubeHas(tube.Likes, "v" + i, id); var disliked = TubeHas(tube.Dislikes, "v" + i, id);
            TPill(c, TChip, 'L', 244, 344, 86, 32);
            TTint(c, "tube_like.png", liked ? TGreen : TText, 'L', 254, 353, 14, 14);
            TT(c, TubeNum(vd.LikesK * 1000L + TubeCount(tube.Likes, "v" + i)), 11, true, TextAnchor.MiddleLeft, TText, 'L', 272, 344, 32, 32);
            APanel(c, page, "#4A4458", 'L', 302, 352, 1, 16);
            TTint(c, "tube_dislike.png", disliked ? TGreen : TText, 'L', 310, 353, 14, 14);
            TBtn(c, "like", 'L', 244, 344, 58, 32); TBtn(c, "dislike", 'L', 302, 344, 28, 32);
            TPill(c, TChip, 'L', 336, 344, 62, 32);
            TTint(c, "tube_share.png", TText, 'L', 346, 353, 14, 14);
            TT(c, "Share", 12, true, TextAnchor.MiddleLeft, TText, 'L', 364, 344, 34, 32);
            TBtn(c, "share", 'L', 336, 344, 62, 32);
            var saved = TubeList(tube.Later, id).Contains(i);
            TPill(c, TChip, 'L', 404, 344, 60, 32);
            TTint(c, "tube_save.png", saved ? TGreen : TText, 'L', 414, 353, 14, 14);
            TT(c, "Save", 12, true, TextAnchor.MiddleLeft, TText, 'L', 432, 344, 30, 32);
            TBtn(c, "save " + i, 'L', 404, 344, 60, 32);
            APanel(c, page, TChip, 'L', 0, 386, 464, 50);
            TT(c, $"{TubeViews(i).ToString("N0", CultureInfo.InvariantCulture)} views  {vd.Ago}", 12, true, TextAnchor.UpperLeft, TText, 'L', 10, 390, 444, 16);
            TT(c, TubeFill(vd.Desc), 11, false, TextAnchor.UpperLeft, TText, 'L', 10, 406, 444, 28);
            // Up next
            var was = page;
            page = TScroll(c, 'L', 480, 48, 304, 388, (TubeVideos.Length - 1) * 77f);
            for (var k = 0; k < TubeVideos.Length - 1; k++)
            {
                var n = (i + 1 + k) % TubeVideos.Length; var nd = TubeVideos[n]; var y = k * 77f;
                AImg(c, page, nd.Cover, 'L', 0, y, 128, 72);
                TBadge(c, nd.Len, 124, y + 53);
                TT(c, TubeFill(nd.Title), 12, true, TextAnchor.UpperLeft, TText, 'L', 136, y, 156, 30);
                TT(c, "CropCircles TV", 11, false, TextAnchor.UpperLeft, TMuted, 'L', 136, y + 32, 156, 14);
                TT(c, $"{TubeNum(TubeViews(n))} views · {nd.Ago}", 11, false, TextAnchor.UpperLeft, TMuted, 'L', 136, y + 46, 156, 14);
                TBtn(c, "watch " + n, 'L', 0, y, 292, 72);
            }
            page = was;
        }

        // Shorts: a tall player (the same error), the buttons on its right, and arrows to the next one.
        private void TubeShortsPage(CuiElementContainer c, BasePlayer player, TubeView v, float x0)
        {
            var s = ((v.Short % TubeShortTitles.Length) + TubeShortTitles.Length) % TubeShortTitles.Length; var key = "s" + s; var id = player.userID;
            var px = x0 + (784f - x0 - 276f) / 2f;
            APanel(c, page, "#000000", 'L', px, 48, 216, 384);
            TTint(c, "tube_alert.png", TText, 'L', px + 90, 160, 36, 36);
            TT(c, $"An error occurred. Please try again later. (Playback ID: {v.Pid})", 12, false, TextAnchor.UpperCenter, TText, 'L', px + 16, 204, 184, 48);
            AImg(c, page, "logo.png", 'L', px + 10, 352, 24, 24);
            TT(c, "@CropCirclesTV", 12, true, TextAnchor.MiddleLeft, TText, 'L', px + 40, 352, 106, 24);
            var subbed = TubeSubbed(player);
            TPill(c, subbed ? TChip : TText, 'L', px + 146, 352, 62, 24);
            TT(c, subbed ? "Subscribed" : "Subscribe", 10, true, TextAnchor.MiddleCenter, subbed ? TText : TDark, 'L', px + 146, 352, 62, 24);
            TBtn(c, "sub", 'L', px + 146, 352, 62, 24);
            TT(c, TubeShortTitles[s], 13, true, TextAnchor.UpperLeft, TText, 'L', px + 10, 384, 196, 40);
            var ax = px + 228;
            var acts = new[]
            {
                new { Cmd = "slike", Icon = "tube_like.png", On = TubeHas(tube.Likes, key, id), Label = TubeNum(TubeShortLikesK[s] * 1000L + TubeCount(tube.Likes, key)) },
                new { Cmd = "sdislike", Icon = "tube_dislike.png", On = TubeHas(tube.Dislikes, key, id), Label = "Dislike" },
                new { Cmd = "share", Icon = "tube_share.png", On = false, Label = "Share" },
            };
            for (var k = 0; k < acts.Length; k++)
            {
                var y = 220f + k * 70f;
                TTint(c, "tube_dot.png", TChip, 'L', ax, y, 44, 44);
                TTint(c, acts[k].Icon, acts[k].On ? TGreen : TText, 'L', ax + 12, y + 12, 20, 20);
                TT(c, acts[k].Label, 11, true, TextAnchor.UpperCenter, TText, 'L', ax - 8, y + 47, 60, 14);
                TBtn(c, acts[k].Cmd, 'L', ax, y, 44, 44);
            }
            TTint(c, "tube_dot.png", TChip, 'R', 0, 186, 40, 40); TTint(c, "tube_up.png", TText, 'R', 12, 198, 16, 16); TBtn(c, "short -1", 'R', 0, 186, 40, 40);
            TTint(c, "tube_dot.png", TChip, 'R', 0, 236, 40, 40); TTint(c, "tube_down.png", TText, 'R', 12, 248, 16, 16); TBtn(c, "short 1", 'R', 0, 236, 40, 40);
        }

        // The bell: your notifications (the channel's newest three once you've subscribed).
        private void TubeBell(CuiElementContainer c, BasePlayer player)
        {
            var subbed = TubeSubbed(player); var h = subbed ? 216f : 96f;
            APanel(c, page, TLine, 'R', 40, 42, 300, h);
            APanel(c, page, "#201B29", 'R', 41, 43, 298, h - 2);
            TT(c, "Notifications", 14, true, TextAnchor.MiddleLeft, TText, 'R', 126, 44, 200, 34);
            APanel(c, page, TLine, 'R', 41, 80, 298, 1);
            if (!subbed) { TT(c, "Subscribe to channels to get told when they upload.", 12, false, TextAnchor.UpperLeft, TMuted, 'R', 54, 90, 272, 40); return; }
            for (var k = 0; k < 3; k++)
            {
                var y = 86f + k * 56f; var vd = TubeVideos[k];
                AImg(c, page, "logo.png", 'R', 300, y + 6, 28, 28);
                TT(c, $"CropCircles TV uploaded: {TubeFill(vd.Title)}", 11, false, TextAnchor.UpperLeft, TText, 'R', 124, y + 4, 168, 30);
                TT(c, vd.Ago, 10, false, TextAnchor.UpperLeft, TMuted, 'R', 124, y + 34, 168, 14);
                AImg(c, page, vd.Cover, 'R', 52, y + 6, 64, 36);
                TBtn(c, "watch " + k, 'R', 41, y, 298, 56);
            }
        }

        // Open a video's watch page (and count the view, and put it in History).
        private void TubeWatch(BasePlayer player, int n)
        {
            if (tube == null) tube = new TubeData();
            var v = TubeOf(player);
            v.Page = "watch"; v.Vid = n; v.Help = false; v.Pid = TubePid();
            long seen; tube.Views.TryGetValue("v" + n, out seen); tube.Views["v" + n] = seen + 1;
            var hist = TubeList(tube.History, player.userID); hist.Remove(n); hist.Insert(0, n); if (hist.Count > 30) hist.RemoveAt(30);
        }

        [ConsoleCommand("cropcircles.tube")]
        private void CmdTube(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !AppOpen(player, "tube")) return;
            if (tube == null) tube = new TubeData();
            var v = TubeOf(player); var id = player.userID; var count = TubeVideos.Length;
            var act = arg.GetString(0); var n = arg.GetInt(1, -1);
            string note = null;
            switch (act)
            {
                case "home": case "shorts": case "you": case "subs": case "history": case "later": case "liked":
                    v.Page = act; v.Num = 0;
                    if (act == "home") v.Chip = 0;
                    if (act == "shorts") v.Pid = TubePid();
                    break;
                case "chip": if (n < 0 || n >= TubeTopics.Length) return; v.Chip = n; v.Num = 0; break;
                case "watch":
                    if (n < 0 || n >= count) return;
                    TubeWatch(player, n);
                    break;
                case "play": v.Pid = TubePid(); note = "Still not working. Try again later."; break;
                case "learn": v.Help = true; break;
                case "sub":   // everyone stays subscribed to CropCircles TV
                    if (tube.Unsubs.Remove(id)) { v.BellSeen = false; note = "Subscription added"; }
                    else note = "You can't unsubscribe from CropCircles TV.";
                    break;
                case "like": TubeVote("v" + v.Vid, true, id); break;
                case "dislike": TubeVote("v" + v.Vid, false, id); break;
                case "slike": TubeVote("s" + v.Short, true, id); break;
                case "sdislike": TubeVote("s" + v.Short, false, id); break;
                case "share": note = "Sharing is off on dealer PCs."; break;
                case "save": { var k = n >= 0 ? n : v.Vid; if (k < 0 || k >= count) return; note = TubeSave(id, k); break; }
                case "drop":
                    if (n < 0 || n >= count) return;
                    if (v.Page == "history") { TubeList(tube.History, id).Remove(n); note = "Removed from History"; }
                    else if (v.Page == "later") { TubeList(tube.Later, id).Remove(n); note = "Removed from Watch later"; }
                    else if (v.Page == "liked") { TubeSet(tube.Likes, "v" + n, id, false); note = "Removed from Liked videos"; }
                    else note = TubeSave(id, n);
                    break;
                case "bell": v.Bell = !v.Bell; v.BellSeen = true; break;
                case "mic": note = "Voice search isn't on dealer PCs. Type instead."; break;
                case "create": note = "Uploads are off on dealer PCs."; break;
                case "help": note = "It doesn't. Every video errors, so read the descriptions."; break;
                case "terms": note = "By watching you agree to nothing. Nothing plays anyway."; break;
                case "find":   // typed in the search box (Enter or clicking away)
                {
                    var q = Clean(arg.Args == null ? "" : string.Join(" ", arg.Args.Skip(1)), 40);
                    var was = v.Edit; v.Edit = false;
                    if (q.Length == 0) { if (!was) return; break; }   // clicked away: lets go of the keyboard
                    v.Query = q; v.Page = "search"; v.Num = 0;
                    break;
                }
                case "search": if (v.Query.Length == 0) return; v.Page = "search"; v.Num = 0; break;
                case "edit": v.Edit = true; break;
                case "short": v.Short = ((v.Short + n) % TubeShortTitles.Length + TubeShortTitles.Length) % TubeShortTitles.Length; v.Pid = TubePid(); break;
                default: return;
            }
            if (act != "bell") v.Bell = false;
            if (note != null)
            {
                v.Note = note;
                timer.Once(3f, () => { if (v.Note == note) { v.Note = null; if (player != null && AppOpen(player, "tube")) DrawPcWindow(player, "tube"); } });
            }
            DrawPcWindow(player, "tube");
        }

        // Rust map grid square, like G12 (146.3 m squares from the top-left of the map).
        private static string Grid(Vector3 pos)
        {
            var size = (float)ConVar.Server.worldsize;
            const float cell = 146.3f;
            var col = Mathf.Clamp(Mathf.FloorToInt((pos.x + size / 2f) / cell), 0, 701);
            var row = Mathf.Max(0, Mathf.FloorToInt((size / 2f - pos.z) / cell));
            var letters = "";
            var n = col;
            do { letters = (char)('A' + n % 26) + letters; n = n / 26 - 1; } while (n >= 0);
            return letters + row;
        }

        private static string Compass(Vector3 from, Vector3 to)
        {
            var dir = to - from;
            if (new Vector2(dir.x, dir.z).magnitude < 4f) return "-";
            var ang = (Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + 360f) % 360f;
            return new[] { "North", "North-east", "East", "South-east", "South", "South-west", "West", "North-west" }[Mathf.RoundToInt(ang / 45f) % 8];
        }

        // Pisscord: a Discord-style chat app. Everyone at a dealer PC is in the same server (our logo on the left).
        // Channels: #welcome and #rules (posts from The Plug, read only) and #general (everyone talks). The member
        // list on the right shows who's online. #general keeps its last 50 messages until the server restarts.
        private class PcChatMsg { public ulong Id; public string Name; public string Text; public DateTime Time; }
        private readonly List<PcChatMsg> pcChat = new List<PcChatMsg>();
        private readonly Dictionary<ulong, float> pcChatLast = new Dictionary<ulong, float>();
        private readonly Dictionary<ulong, string> pcChan = new Dictionary<ulong, string>();
        private const string PcChatUi = "CropCircles.Laptop.Chat";
        private const string PcChatInputUi = "CropCircles.Laptop.ChatInput";
        private static readonly string[] ChatColours = { "#FF6B6B", "#F0B232", "#4FC3F7", "#EB6FB5", "#B57BFF", "#FF9A4D", "#6FE0C0" };   // the theme's accents (green is The Plug's)
        private static readonly string[] ChatChannels = { "welcome", "rules", "general" };
        private string ChanOf(BasePlayer p) { string ch; return pcChan.TryGetValue(p.userID, out ch) ? ch : "general"; }   // opens on #general, where everyone talks
        private static string ChanTopic(string ch) => ch == "welcome" ? "Start here." : ch == "rules" ? "Read these before you play." : "Talk shop. Don't snitch.";

        // Pisscord in the plugin's theme: four rounded cards side by side (server rail, channels, chat, members), the
        // server name in the marker font, green for what's selected and for The Plug.
        private void PisBot(CuiElementContainer c, string parent, float x, float y)   // the little green BOT tag
        {
            var was = page; page = parent;
            TPill(c, TGreen, 'L', x, y, 26, 14);
            page = was;
            ATxt(c, parent, "BOT", 8, FontBold, TextAnchor.MiddleCenter, Hex("#12200A"), 'L', x, y, 26, 14);
        }

        private void DrawChatApp(CuiElementContainer c, BasePlayer player)
        {
            string muted = Hex("#A99FB8"), white = Hex("#F3EFFA"), ch = ChanOf(player);
            // server rail: our server, selected (green bar)
            AImg(c, page, "pis_rail.png", 'L', 0, 0, 56, 436);
            APanel(c, page, TGreen, 'L', 2, 22, 3, 28);
            AImg(c, page, "pc_server.png", 'L', 8, 14, 40, 40);
            APanel(c, page, "#35303D", 'L', 16, 64, 24, 2);
            // channels
            AImg(c, page, "pis_side.png", 'L', 64, 0, 168, 436);
            ATxt(c, page, Clean(config.PisscordName, 20), 18, FontMarker, TextAnchor.MiddleLeft, white, 'L', 76, 0, 150, 44);
            APanel(c, page, "#35303D", 'L', 65, 44, 166, 1);
            ATxt(c, page, "INFORMATION", 10, FontBold, TextAnchor.MiddleLeft, muted, 'L', 78, 56, 140, 16);
            ATxt(c, page, "TEXT CHANNELS", 10, FontBold, TextAnchor.MiddleLeft, muted, 'L', 78, 142, 140, 16);
            for (var i = 0; i < ChatChannels.Length; i++)
            {
                var id = ChatChannels[i]; var y = i < 2 ? 76f + i * 30f : 162f; var on = id == ch;
                if (on) TPill(c, TChip, 'L', 70, y, 156, 26);
                ATxt(c, page, $"<color={(on ? TGreen : "#6E6684")}>#</color>  {id}", 14, on ? FontBold : FontRegular, TextAnchor.MiddleLeft, on ? white : muted, 'L', 82, y, 140, 26);
                if (!on) c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.pc.chan " + id, Color = "0 0 0 0" }, RectA('L', 70, y, 156, 26) } });
            }
            APanel(c, page, "#35303D", 'L', 65, 390, 166, 1);
            AvatarA(c, page, player.userID, player.displayName, 'L', 74, 397, 30);
            ATxt(c, page, Clean(player.displayName, 16), 13, FontBold, TextAnchor.UpperLeft, white, 'L', 112, 398, 112, 16);
            TTint(c, "tube_dot.png", TGreen, 'L', 112, 418, 7, 7);
            ATxt(c, page, "Online", 11, FontRegular, TextAnchor.UpperLeft, muted, 'L', 123, 414, 100, 14);
            // the chat: header, posts, message box
            AImg(c, page, "pis_main.png", 'L', 240, 0, 376, 436);
            ATxt(c, page, $"<color={TGreen}>#</color>  {ch}", 15, FontBold, TextAnchor.MiddleLeft, white, 'L', 254, 0, 104, 44);
            ATxt(c, page, ChanTopic(ch), 12, FontRegular, TextAnchor.MiddleLeft, muted, 'L', 358, 0, 248, 44);
            APanel(c, page, "#35303D", 'L', 241, 44, 374, 1);
            DrawChatMessages(c, player);
            AImg(c, page, "pis_input.png", 'L', 252, 388, 352, 36);
            if (ch == "general")
            {
                ATxt(c, page, "Enter to send", 11, FontRegular, TextAnchor.MiddleRight, muted, 'L', 252, 388, 338, 36);
                DrawChatInput(c, player);
            }
            else ATxt(c, page, "You can't send messages in this channel.", 12, FontRegular, TextAnchor.MiddleLeft, muted, 'L', 266, 388, 330, 36);
            // members
            AImg(c, page, "pis_members.png", 'L', 624, 0, 160, 436);
            ATxt(c, page, "BOTS — 1", 10, FontBold, TextAnchor.MiddleLeft, muted, 'L', 636, 12, 136, 16);
            AvatarA(c, page, 0, "The Plug", 'L', 634, 34, 28);
            ATxt(c, page, "The Plug", 13, FontBold, TextAnchor.MiddleLeft, Hex(TGreen), 'L', 670, 34, 70, 28);
            PisBot(c, page, 670 + TextWidth("The Plug", 13, true) + 6, 41);
            var online = BasePlayer.activePlayerList.Where(p => p != null).OrderBy(p => p.displayName).ToList();
            ATxt(c, page, "ONLINE — " + online.Count, 10, FontBold, TextAnchor.MiddleLeft, muted, 'L', 636, 76, 136, 16);
            var show = online.Count > 9 ? 8 : online.Count;
            for (var i = 0; i < show; i++)
            {
                var p = online[i]; var y = 98f + i * 36f;
                AvatarA(c, page, p.userID, p.displayName, 'L', 634, y, 28);
                ATxt(c, page, $"<color={ChatColour(p.userID)}>{Clean(p.displayName, 14)}</color>", 13, FontBold, TextAnchor.MiddleLeft, white, 'L', 670, y, 106, 28);
            }
            if (show < online.Count) ATxt(c, page, "+" + (online.Count - show) + " more", 12, FontRegular, TextAnchor.MiddleLeft, muted, 'L', 636, 98 + show * 36, 136, 28);
        }

        // The message box only takes the keyboard once it's clicked; Enter sends, clicking away lets go.
        private readonly HashSet<ulong> pcChatEdit = new HashSet<ulong>();
        private void DrawChatInput(CuiElementContainer c, BasePlayer player)
        {
            c.Add(new CuiElement { Parent = PcContent("chat"), Name = PcChatInputUi, Components = { new CuiImageComponent { Color = "0 0 0 0" }, RectA('L', 266, 388, 286, 36) } });
            if (pcChatEdit.Contains(player.userID))
                c.Add(new CuiElement
                {
                    Parent = PcChatInputUi, Name = CuiHelper.GetGuid(),
                    Components =
                    {
                        new CuiInputFieldComponent { Command = "cropcircles.pc.say", FontSize = 14, Font = FontRegular, Align = TextAnchor.MiddleLeft, Color = Hex("#F3EFFA"), CharsLimit = 90, Autofocus = true },
                        new CuiNeedsKeyboardComponent(),
                        new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" }
                    }
                });
            else c.Add(new CuiButton { Button = { Command = "cropcircles.pc.chatedit", Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1" } }, PcChatInputUi);
        }

        [ConsoleCommand("cropcircles.pc.chatedit")]
        private void CmdPcChatEdit(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !AppOpen(player, "chat") || ChanOf(player) != "general") return;
            pcChatEdit.Add(player.userID);
            CuiHelper.DestroyUi(player, PcChatInputUi);
            var ci = new CuiElementContainer(); DrawChatInput(ci, player); CuiHelper.AddUi(player, ci);
        }

        // The channel's posts. #general: the last messages that fit, newest at the bottom (a welcome from The Plug
        // when it's empty). #welcome and #rules: one post from The Plug.
        private void DrawChatMessages(CuiElementContainer c, BasePlayer player)
        {
            c.Add(new CuiElement { Parent = PcContent("chat"), Name = PcChatUi, Components = { new CuiImageComponent { Color = "0 0 0 0" }, RectA('L', 244, 52, 368, 330) } });
            string text = Hex("#F3EFFA"), muted = Hex("#A99FB8"), ch = ChanOf(player);
            if (ch != "general")
            {
                AvatarA(c, PcChatUi, 0, "The Plug", 'L', 8, 2, 34);
                ATxt(c, PcChatUi, "The Plug", 14, FontBold, TextAnchor.UpperLeft, Hex(TGreen), 'L', 50, 2, 100, 20);
                PisBot(c, PcChatUi, 50 + TextWidth("The Plug", 14, true) + 6, 4);
                if (ch == "welcome")
                    for (var i = 0; i < config.PisscordWelcome.Count && i < 7; i++)
                        ATxt(c, PcChatUi, Clean(config.PisscordWelcome[i], 120), 14, FontRegular, TextAnchor.UpperLeft, text, 'L', 50, 24 + i * 42, 310, 38);
                else
                    for (var i = 0; i < config.Rules.Count && i < 6; i++)
                    {
                        var r = Split(config.Rules[i]); var y = 26 + i * 51;
                        ATxt(c, PcChatUi, $"<color={TGreen}>{i + 1:00}</color>  {r[0]}", 14, FontBold, TextAnchor.UpperLeft, text, 'L', 50, y, 310, 18);
                        ATxt(c, PcChatUi, r[1], 13, FontRegular, TextAnchor.UpperLeft, muted, 'L', 50, y + 18, 310, 32);
                    }
                return;
            }
            // the whole wipe's chat (Pisscord and in-game global chat), newest at the bottom; scroll up for older messages
            var list = pcChat.Count > 0 ? pcChat.Skip(Math.Max(0, pcChat.Count - Math.Max(10, config.PisscordShown))).ToList()
                : new List<PcChatMsg> { new PcChatMsg { Id = 0, Name = "The Plug", Text = "Welcome to #general. Say hi, swap tips, sort out deals. Be nice.", Time = DateTime.Now } };
            var contentH = Mathf.Max(330f, list.Count * 54f);
            var scroll = PcChatUi + ".List";
            c.Add(new CuiElement
            {
                Parent = PcChatUi, Name = scroll,
                Components =
                {
                    new CuiImageComponent { Color = "0 0 0 0" },
                    new CuiScrollViewComponent
                    {
                        Vertical = true, Horizontal = false, MovementType = UnityEngine.UI.ScrollRect.MovementType.Clamped, Inertia = true, DecelerationRate = 0.2f, ScrollSensitivity = 24f,
                        ContentTransform = new CuiRectTransform { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = $"0 {F(-contentH)}", OffsetMax = "0 0" },
                        VerticalNormalizedPosition = 0f,   // starts at the bottom (the newest)
                        VerticalScrollbar = new CuiScrollbar { Size = 6f, AutoHide = true, HandleColor = Hex("#4A4458"), HighlightColor = Hex("#5C5570"), PressedColor = Hex("#6E6684"), TrackColor = Hex("#1A1621") }
                    },
                    new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" }
                }
            });
            var top = contentH - list.Count * 54f;
            var today = DateTime.Now.Date;
            foreach (var m in list)
            {
                AvatarA(c, scroll, m.Id, m.Name, 'L', 8, top + 2, 34);
                var nw = TextWidth(m.Name, 14, true);
                ATxt(c, scroll, m.Name, 14, FontBold, TextAnchor.UpperLeft, Hex(m.Id == 0 ? TGreen : ChatColour(m.Id)), 'L', 50, top, nw + 4, 20);
                var tx = 50 + nw + 8;
                if (m.Id == 0) { PisBot(c, scroll, tx, top + 2); tx += 32; }
                ATxt(c, scroll, m.Time.Date == today ? $"{m.Time:HH:mm}" : $"{m.Time:dd/MM HH:mm}", 11, FontRegular, TextAnchor.UpperLeft, muted, 'L', tx, top + 3, 80, 16);
                ATxt(c, scroll, m.Text, 14, FontRegular, TextAnchor.UpperLeft, text, 'L', 50, top + 20, 300, 34);
                top += 54f;
            }
        }

        [ConsoleCommand("cropcircles.pc.chan")]
        private void CmdPcChan(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !AppOpen(player, "chat")) return;
            var ch = arg.GetString(0, "welcome");
            if (Array.IndexOf(ChatChannels, ch) < 0) return;
            pcChan[player.userID] = ch;
            DrawPcWindow(player, "chat");
        }

        private string ChatColour(ulong id) => id == 0 ? "#9BE33A" : ChatColours[(int)(id % (ulong)ChatColours.Length)];

        // A player's picture: their Steam profile picture (made round by a frame in the colour behind it), or until that has
        // arrived (or for The Plug), a coloured circle with their initial.
        private void AvatarA(CuiElementContainer c, string parent, ulong id, string name, char side, float x, float y, float size, string mask = "avatar_mask_card.png")
        {
            uint pic;
            if (id != 0 && steamPic.TryGetValue(id, out pic))
            {
                c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiRawImageComponent { Png = pic.ToString() }, RectA(side, x, y, size, size) } });
                c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { Raw(mask), RectA(side, x, y, size, size) } });
                return;
            }
            SteamPic(id);
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { Raw("app_avatar.png", Hex(ChatColour(id))), RectA(side, x, y, size, size) } });
            var initial = string.IsNullOrEmpty(name) ? "?" : Clean(name, 1).ToUpper();
            ATxt(c, parent, initial, (int)(size * 0.45f), FontBold, TextAnchor.MiddleCenter, Hex("#FFFFFF"), side, x, y, size, size);
        }

        // Steam profile pictures, straight from Steam (no other plugin): the player's public profile page says where their
        // picture is; the server downloads it once and serves it like the panel pictures. Asked for once per player.
        private readonly Dictionary<ulong, uint> steamPic = new Dictionary<ulong, uint>();
        private readonly HashSet<ulong> steamPicAsked = new HashSet<ulong>();
        private void SteamPic(ulong id)
        {
            if (!config.SteamPictures || id < 76561197960265728UL || steamPic.ContainsKey(id) || !steamPicAsked.Add(id)) return;
            ServerMgr.Instance.StartCoroutine(FetchSteamPic(id));
        }
        private System.Collections.IEnumerator FetchSteamPic(ulong id)
        {
            string url = null;
            using (var www = UnityEngine.Networking.UnityWebRequest.Get($"https://steamcommunity.com/profiles/{id}/?xml=1"))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    var m = Regex.Match(www.downloadHandler.text ?? "", @"<avatarMedium><!\[CDATA\[(https://[^\]]+)\]\]></avatarMedium>");
                    if (m.Success) url = m.Groups[1].Value;
                }
            }
            if (url == null) yield break;
            using (var www = UnityEngine.Networking.UnityWebRequest.Get(url))
            {
                yield return www.SendWebRequest();
                if (www.result != UnityEngine.Networking.UnityWebRequest.Result.Success) yield break;
                var bytes = www.downloadHandler.data;
                if (bytes == null || bytes.Length == 0) yield break;
                var crc = StorePng(bytes);
                if (crc == 0) yield break;
                steamPic[id] = crc;
            }
            PisRedrawSoon();   // the new picture shows straight away
        }

        // No rich text from players, and a length cap.
        private static string Clean(string s, int max)
        {
            s = (s ?? "").Replace("<", "").Replace(">", "").Replace("\n", " ").Trim();
            return s.Length > max ? s.Substring(0, max) : s;
        }

        [ConsoleCommand("cropcircles.pc.say")]
        private void CmdPcSay(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !AppOpen(player, "chat") || ChanOf(player) != "general") return;
            var text = Clean(arg.Args == null ? "" : string.Join(" ", arg.Args), 90);
            if (text.Length == 0) pcChatEdit.Remove(player.userID);   // clicked away: let go of the keyboard (after sending, the box stays ready for the next one)
            CuiHelper.DestroyUi(player, PcChatInputUi);
            var ci = new CuiElementContainer(); DrawChatInput(ci, player); CuiHelper.AddUi(player, ci);
            if (text.Length == 0) return;
            float last;
            if (pcChatLast.TryGetValue(player.userID, out last) && Time.realtimeSinceStartup - last < 2f) return;   // no spam
            pcChatLast[player.userID] = Time.realtimeSinceStartup;
            PisAdd(player.userID, Clean(player.displayName, 24), text);
        }

        // #general keeps the whole wipe (saved in data/CropCircles_Pisscord.json, emptied when the map wipes), and players'
        // in-game global chat goes in too, so it's a live log of everything said this wipe.
        private void PisAdd(ulong id, string name, string text)
        {
            pcChat.Add(new PcChatMsg { Id = id, Name = name, Text = text, Time = DateTime.Now });
            var cap = Mathf.Max(100, config.PisscordKept);
            if (pcChat.Count > cap) pcChat.RemoveRange(0, pcChat.Count - cap);
            pcChatDirty = true;
            PisRedrawSoon();
        }
        private bool pcChatDirty, pisRedrawQueued;
        private void PisRedrawSoon()   // everyone with #general open sees it straight away (several at once: drawn once)
        {
            if (pisRedrawQueued) return;
            pisRedrawQueued = true;
            NextTick(() =>
            {
                pisRedrawQueued = false;
                foreach (var p in BasePlayer.activePlayerList)
                {
                    if (!AppOpen(p, "chat")) continue;
                    if (ChanOf(p) == "general") { var c = new CuiElementContainer(); DrawChatMessages(c, p); UiSend(p, PcFrame("chat"), PcChatUi, c); }
                    else DrawPcWindow(p, "chat");   // (a Steam picture came in for the member list)
                }
            });
        }
        private void SavePisscord() { if (!pcChatDirty) return; pcChatDirty = false; Interface.Oxide.DataFileSystem.WriteObject(Name + "_Pisscord", pcChat); }
        private void LoadPisscord()
        {
            List<PcChatMsg> saved = null;
            try { saved = Interface.Oxide.DataFileSystem.ReadObject<List<PcChatMsg>>(Name + "_Pisscord"); } catch { }
            if (saved != null) { pcChat.Clear(); pcChat.AddRange(saved.Where(m => m != null && !string.IsNullOrEmpty(m.Text))); }
        }
        private void OnPlayerChat(BasePlayer player, string message, ConVar.Chat.ChatChannel channel)
        {
            if (!config.PisscordGameChat || player == null || channel != ConVar.Chat.ChatChannel.Global || string.IsNullOrEmpty(message) || message.StartsWith("/")) return;
            var text = Clean(message, 90);
            if (text.Length > 0) PisAdd(player.userID, Clean(player.displayName, 24), text);
        }

        // Desktop icon: one click selects it (outline), a second click within 0.8 s opens the app.
        private readonly Dictionary<ulong, float> iconClick = new Dictionary<ulong, float>();
        private readonly Dictionary<ulong, string> iconClickId = new Dictionary<ulong, string>();
        private const string PcSelUi = "CropCircles.Laptop.Sel";

        [ConsoleCommand("cropcircles.pc.icon")]
        private void CmdPcIcon(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !LaptopOpen(player)) return;
            float last;
            var now = Time.realtimeSinceStartup;
            var id = arg.GetString(0, "dealer");
            var idx = Array.IndexOf(PcApps, id);
            if (idx < 0) return;
            for (var i = 0; i < 4; i++) CuiHelper.DestroyUi(player, PcSelUi + i);
            string lastId;
            if (iconClick.TryGetValue(player.userID, out last) && now - last <= 0.8f && iconClickId.TryGetValue(player.userID, out lastId) && lastId == id)
            {
                iconClick.Remove(player.userID);
                SetApp(player, id, PcApp.Open);   // opens it, brings it back, or brings it to the front
                PcMenuClose(player);
                DrawPcApp(player);
                return;
            }
            iconClick[player.userID] = now;
            iconClickId[player.userID] = id;
            // the outline is four thin lines straight on the icon area (a panel over the icon would swallow the second click)
            var c = new CuiElementContainer();
            var col = "0.47 0.43 0.55 1";
            var top = PcApps.Length * 78f - idx * 78f; var bot = top - 66f;   // the clicked icon's box, from the bottom of the icon column
            var lines = new[] { new[] { $"0 {F(top - 1)}", $"80 {F(top)}" }, new[] { $"0 {F(bot)}", $"80 {F(bot + 1)}" }, new[] { $"0 {F(bot)}", $"1 {F(top)}" }, new[] { $"79 {F(bot)}", $"80 {F(top)}" } };
            for (var i = 0; i < 4; i++)
                c.Add(new CuiPanel { Image = { Color = col }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = lines[i][0], OffsetMax = lines[i][1] } }, LaptopUi + ".Icons", PcSelUi + i);
            CuiHelper.AddUi(player, c);
        }

        [ConsoleCommand("cropcircles.pc.app")]
        private void CmdPcApp(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !LaptopOpen(player)) return;
            var act = arg.GetString(0);
            var id = arg.GetString(1, CurrentApp(player));
            if (Array.IndexOf(PcApps, id) < 0) return;
            var state = AppState(player, id);
            switch (act)
            {
                case "open": case "focus": SetApp(player, id, PcApp.Open); break;
                case "close": SetApp(player, id, PcApp.Closed); break;
                case "min": SetApp(player, id, PcApp.Minimised); break;
                case "reload": break;   // just draws it again
                case "taskbar":   // bring it up, or minimise it if it's already in front
                    SetApp(player, id, state == PcApp.Open && CurrentApp(player) == id ? PcApp.Minimised : PcApp.Open);
                    break;
                default: return;
            }
            PcMenuClose(player);
            DrawPcApp(player);
        }

        // Search (like Windows): the taskbar's search bar is where you type (click it, type, Enter). A small pop-up above the
        // taskbar shows the Results for what you typed and, under them, Suggested apps; click one to open it. At the
        // bottom are your name and the power button (Shut down gets you up). The logo opens or closes the pop-up too.
        private readonly HashSet<ulong> startShown = new HashSet<ulong>();
        private readonly Dictionary<ulong, string> pcMenuQ = new Dictionary<ulong, string>();
        private readonly HashSet<ulong> pcMenuEdit = new HashSet<ulong>();
        private void PcMenuClose(BasePlayer player)
        {
            startShown.Remove(player.userID); pcMenuQ.Remove(player.userID); pcMenuEdit.Remove(player.userID);
            CuiHelper.DestroyUi(player, PcStartUi);
        }
        private void DrawPcMenu(BasePlayer player)
        {
            // as wide as the taskbar's logo and search bar together, straight above them; apps are listed (icon and name)
            const float W = 202, Row = 32;
            string q; pcMenuQ.TryGetValue(player.userID, out q); q = q ?? "";
            var found = q.Length == 0 ? new List<string>() : PcApps.Where(id => AppTitle(id).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            float y = 12, resultsY = 0, suggestY, footY;
            if (q.Length > 0) { resultsY = y; y += 22 + (found.Count > 0 ? found.Count * Row : 28) + 8; }
            suggestY = y; y += 22 + PcApps.Length * Row + 8; footY = y;
            var H = footY + 44;
            var running = PcApps.Count(id => AppState(player, id) != PcApp.Closed);
            var left = -(111 + running * 22) + 6;   // the logo's left edge on the taskbar
            var c = new CuiElementContainer();
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = $"0.5 {GlassBottom}", AnchorMax = $"0.5 {GlassBottom}", OffsetMin = $"{F(left)} 42", OffsetMax = $"{F(left + W)} {F(42 + H)}" } }, LaptopUi, PcStartUi);
            Img(c, PcStartUi, "pc_menu_top.png", 0, 0, W, 16, H);
            Img(c, PcStartUi, "pc_menu_mid.png", 0, 16, W, footY - 16, H);
            Img(c, PcStartUi, "pc_menu_foot.png", 0, footY, W, 44, H);
            Action<List<string>, float> list = (ids, ry) =>
            {
                for (var i = 0; i < ids.Count; i++)
                {
                    var r = ry + i * Row;
                    AppIconEl(c, PcStartUi, ids[i], Rect(14, r + 4, 24, 24, H));
                    Txt(c, PcStartUi, AppTitle(ids[i]), 12, FontBold, TextAnchor.MiddleLeft, ColText, 46, r, W - 56, Row, H);
                    Btn(c, PcStartUi, "cropcircles.pc.menu open " + ids[i], 6, r, W - 12, Row, H);
                }
            };
            if (q.Length > 0)
            {
                Txt(c, PcStartUi, "Results", 12, FontBold, TextAnchor.MiddleLeft, ColMuted, 14, resultsY, 120, 18, H);
                Txt(c, PcStartUi, "Clear", 11, FontBold, TextAnchor.MiddleRight, ColNeon, 140, resultsY, 50, 18, H);
                Btn(c, PcStartUi, "cropcircles.pc.menu clear", 140, resultsY, 50, 18, H);
                if (found.Count > 0) list(found, resultsY + 22);
                else Txt(c, PcStartUi, "No apps match", 12, FontRegular, TextAnchor.MiddleLeft, ColMuted, 14, resultsY + 22, W - 28, 28, H);
            }
            Txt(c, PcStartUi, "Suggested", 12, FontBold, TextAnchor.MiddleLeft, ColMuted, 14, suggestY, 120, 18, H);
            list(PcApps.ToList(), suggestY + 22);
            // the foot: you, and the power button (Shut down)
            Img(c, PcStartUi, "pc_avatar_small.png", 12, footY + 11, 22, 22, H);
            Txt(c, PcStartUi, Clean(player.displayName, 16), 12, FontBold, TextAnchor.MiddleLeft, ColText, 40, footY, 120, 44, H);
            Img(c, PcStartUi, "pc_power.png", 170, footY + 12, 20, 20, H);
            Btn(c, PcStartUi, "cropcircles.pc.shutdown", 164, footY + 6, 32, 32, H);
            CuiHelper.DestroyUi(player, PcStartUi);
            CuiHelper.AddUi(player, c);
        }

        [ConsoleCommand("cropcircles.pc.menu")]
        private void CmdPcMenu(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !LaptopOpen(player) || pcLocked.Contains(player.userID)) return;
            var open = startShown.Contains(player.userID);
            switch (arg.GetString(0))
            {
                case "":   // the logo: open or close the pop-up
                    if (open) { PcMenuClose(player); DrawPcApp(player); return; }
                    break;
                case "search":   // the search bar: start typing (and show the pop-up)
                    if (pcMenuEdit.Contains(player.userID)) return;
                    pcMenuEdit.Add(player.userID);
                    startShown.Add(player.userID);
                    DrawPcApp(player);   // the taskbar, now with the box to type in (and the pop-up)
                    return;
                case "clear": if (!open) return; pcMenuQ.Remove(player.userID); DrawPcApp(player); return;
                case "open":
                {
                    var id = arg.GetString(1);
                    if (!open || Array.IndexOf(PcApps, id) < 0) return;
                    PcMenuClose(player);
                    SetApp(player, id, PcApp.Open);   // opens it, brings it back, or brings it to the front
                    DrawPcApp(player);
                    return;
                }
                default: return;
            }
            startShown.Add(player.userID);
            DrawPcMenu(player);
        }

        // the taskbar's search box: Enter (or clicking away) searches and lets go of the keyboard
        [ConsoleCommand("cropcircles.pc.menuq")]
        private void CmdPcMenuQ(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !LaptopOpen(player) || pcLocked.Contains(player.userID)) return;
            var q = Clean(arg.Args == null ? "" : string.Join(" ", arg.Args), 30);
            pcMenuEdit.Remove(player.userID);
            if (q.Length > 0) pcMenuQ[player.userID] = q; else pcMenuQ.Remove(player.userID);
            startShown.Add(player.userID);
            DrawPcApp(player);   // the taskbar shows what you typed; the pop-up shows the results
        }

        // Silk Road's market: "Shop by category" on the left (Wanted, Clones for sale, Your buds, then the strains you
        // carry), and a scrolling grid of listing cards for the picked category. Selling all/by deal is the bar below.
        private void DrawLaptopStock(CuiElementContainer c, BasePlayer player)
        {
            var held = BudItems(player).GroupBy(it => BudStrain(it).Key)
                .Select(g => new { Strain = BudStrain(g.First()), Grams = g.Sum(it => it.amount) })
                .OrderByDescending(r => r.Grams).ToList();
            string tab; if (!srTab.TryGetValue(player.userID, out tab)) tab = "all";   // All is the default
            var wanted = SrOrdersFor(player).Count + 1;
            c.Add(new CuiElement { Parent = LaptopContentUi, Name = LaptopStockUi, Components = { new CuiImageComponent { Color = "0 0 0 0" }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "0 0", OffsetMax = "0 -50" } } });
            var was = page; page = LaptopStockUi;
            MarketSide(c, "Shop by category");
            var strainCount = config.Strains.Count(st => st != null);
            var cats = new[] { new[] { "all", "All", (wanted + strainCount).ToString() }, new[] { "wanted", "Wanted (buy orders)", wanted.ToString() }, new[] { "clones", "Clones for sale", config.Strains.Count(st => st != null).ToString() } };
            for (var i = 0; i < cats.Length; i++)
            {
                var y = 32f + i * 22f; var on = cats[i][0] == tab;
                if (on) APanel(c, page, TGreen, 'L', 8, y + 4, 3, 12);
                TT(c, cats[i][1], 12, on, TextAnchor.MiddleLeft, on ? TGreen : TText, 'L', 18, y, 120, 20);
                TT(c, cats[i][2], 12, false, TextAnchor.MiddleRight, TMuted, 'L', 120, y, 38, 20);
                c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = "cropcircles.sr tab " + cats[i][0], Color = "0 0 0 0" }, RectA('L', 6, y, 158, 22) } });
            }
            APanel(c, page, TLine, 'L', 12, 104, 146, 1);
            TT(c, "On you", 12, true, TextAnchor.MiddleLeft, TText, 'L', 12, 110, 100, 20);
            TT(c, $"{held.Sum(r => r.Grams)} g", 12, false, TextAnchor.MiddleRight, TMuted, 'L', 100, 110, 58, 20);
            if (held.Count == 0) TT(c, "Nothing on you yet.", 12, false, TextAnchor.MiddleLeft, TMuted, 'L', 20, 134, 140, 20);
            for (var i = 0; i < held.Count && i < 9; i++)
            {
                var y = 134f + i * 20f;
                TT(c, held[i].Strain.Name, 12, false, TextAnchor.MiddleLeft, TText, 'L', 20, y, 100, 20);
                TT(c, $"{held[i].Grams} g", 12, false, TextAnchor.MiddleRight, TMuted, 'L', 100, y, 58, 20);
            }
            DrawSrCards(c, player, tab);
            page = was;
        }

        // ---- Silk Road's market: vendors selling clone packs, buyers' "Wanted" orders for buds, and your buds.
        // Buy orders are always there: one for every strain at every deal size (what the old sell bar's buttons did,
        // one listing each), plus one for everything you've got (the old Sell all, with its discount). Filling one sells
        // it (same rules as the sell bar had: at the desk, with its wait between sales).
        private class SrOrder { public string Buyer; public Strain Strain; public BudDeal Deal; public int Price; }
        private Timer srTimer;
        private readonly Dictionary<ulong, string> srTab = new Dictionary<ulong, string>();
        private static readonly string[] SrBuyers = { "BigSmoke", "Kushman", "HighTide", "BluntForce", "Mr Green", "StickyIcky", "LeafBlower", "PuffDaddy", "DankKnight", "Hashley", "RollingStone", "Dr Greenthumb" };
        private static readonly string[] SrVendors = { "GreenThumb", "CloneZone", "SeedSnake", "BudBros", "KushKingdom", "NurseryNate", "LeafLabs", "TheGrower" };

        // Every strain (and Home Grown), the ones you carry first (most grams first), each at every deal size, smallest first.
        private List<SrOrder> SrOrdersFor(BasePlayer player)
        {
            var held = BudItems(player).GroupBy(it => BudStrain(it).Key).ToDictionary(g => g.Key, g => g.Sum(it => it.amount));
            var strains = config.Strains.Where(st => st != null).ToList();
            strains.Add(HomeGrown());
            var all = strains.Select((st, i) => new { st, i }).OrderByDescending(x => held.ContainsKey(x.st.Key) ? held[x.st.Key] : 0).ThenBy(x => x.i).ToList();
            var deals = config.BudDeals.Where(d => d != null && d.Grams >= 1f).OrderBy(d => d.Grams).ToList();
            var list = new List<SrOrder>();
            foreach (var x in all)
                for (var d = 0; d < deals.Count; d++)
                {
                    var sc = ToSC(DealPrice(deals[d], x.st));   // what it pays, in SC
                    if (sc < 1) continue;                       // worth under 1 SC (a Bag): not listed
                    list.Add(new SrOrder { Buyer = SrBuyers[(x.i * deals.Count + d) % SrBuyers.Length], Strain = x.st, Deal = deals[d], Price = sc });
                }
            return list;
        }
        private string SrVendor(Strain st) => SrVendors[Mathf.Max(0, config.Strains.IndexOf(st)) % SrVendors.Length];   // each strain has its own vendor

        // The cards for Wanted (buy orders), Clones for sale, or All. What you can do comes first, buying above selling:
        // clone packs you can afford (dearest first), then "everything you've got" and the orders you can fill now
        // (biggest amount first, down to the smallest). At the bottom, greyed out: the clones you can't afford, then
        // the orders you can't fill yet.
        private void DrawSrCards(CuiElementContainer c, BasePlayer player, string tab)
        {
            var cur = "SC"; var bal = CoinsOf(player);   // Toke sites only take ScrapCoin
            var held = BudItems(player).GroupBy(it => BudStrain(it).Key).ToDictionary(g => g.Key, g => g.Sum(it => it.amount));
            var cards = new List<KeyValuePair<float, Action<float, float>>>();   // (sort rank, draw at x, y)
            var sells = new List<KeyValuePair<string, Action<CuiElementContainer>>>();
            srSellBtns[player.userID] = sells;
            // opened (or redrawn) mid-wait: keep the countdown going
            if (AnyOrderWait(player) > 0 && !sellTickTimers.ContainsKey(player.userID)) NextTick(() => { if (player != null && !sellTickTimers.ContainsKey(player.userID)) StartSellCountdown(player); });
            Action<float, float, string, string, string, string, string, string, bool> card = (x, y, icon, title, sub, price, btn, cmd, ok) =>
            {
                AImg(c, page, "sr_card.png", 'L', x, y, 194, 112);
                if (!string.IsNullOrEmpty(icon)) AImg(c, page, icon, 'L', x + 12, y + 10, 40, 40);
                TT(c, title, 13, true, TextAnchor.UpperLeft, TText, 'L', x + 60, y + 10, 126, 34);
                TT(c, sub, 11, false, TextAnchor.MiddleLeft, TMuted, 'L', x + 60, y + 44, 126, 16);
                APanel(c, page, TLine, 'L', x + 12, y + 66, 170, 1);
                TT(c, price, 14, true, TextAnchor.MiddleLeft, ok ? TGreen : TMuted, 'L', x + 12, y + 74, 96, 28);
                // the button: greyed with the seconds left after you use that listing (its own timer)
                var grid = page; var name = SrSellBtnUi + "." + sells.Count;
                var parts = cmd.Split(' ');   // cropcircles.sr fill <strain> <grams>, fill all, or clone <strain>
                var okey = parts[1] == "clone" ? "clone:" + parts[2] : parts.Length >= 4 ? parts[2] + ":" + parts[3] : "all";
                Action<CuiElementContainer> draw = cc =>
                {
                    var wait = OrderWait(player, okey); var now = ok && wait <= 0;
                    cc.Add(new CuiElement { Parent = grid, Name = name, Components = { new CuiImageComponent { Color = "0 0 0 0" }, RectA('L', x + 110, y + 74, 72, 28) } });
                    var was2 = page; page = name;
                    AImg(cc, page, now ? "buy.png" : "buy_off.png", 'L', 0, 0, 72, 28);
                    TT(cc, wait > 0 ? $"WAIT {wait}s" : btn, wait > 0 ? 11 : 13, true, TextAnchor.MiddleCenter, now ? "#12200A" : TMuted, 'L', 0, 0, 72, 28);
                    cc.Add(new CuiElement { Parent = name, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = cmd, Color = "0 0 0 0" }, RectA('L', 0, 0, 72, 28) } });
                    page = was2;
                };
                sells.Add(new KeyValuePair<string, Action<CuiElementContainer>>(name, draw));
                draw(c);
            };
            // ranks: 0.. = clones you can afford (dearer first), 2e6 = everything you've got, 2e6+1.. = orders you can
            // fill (more grams first), 3e6.. = clones you can't afford, 4e6.. = orders you can't fill
            if (tab != "clones")
            {
                int g, total; CountBuds(player, out g, out total);
                var allSc = ToSC(total);
                var gAll = allSc >= 1 ? g : 0;   // worth under 1 SC: nothing to sell yet
                cards.Add(new KeyValuePair<float, Action<float, float>>(g > 0 ? 2e6f : 4e6f - 1f, (x, y) => card(x, y, "buds_og_kush.png", "WANTED: everything you've got",
                    $"all strains, {Mathf.RoundToInt(config.SellAllDiscount * 100)}% off", $"{allSc} {cur}", "SELL", "cropcircles.sr fill all", gAll > 0)));
                foreach (var o in SrOrdersFor(player))
                {
                    var st = o.Strain; int have; held.TryGetValue(st.Key, out have);
                    var ok = have >= o.Deal.Grams;
                    var icon = string.IsNullOrEmpty(st.BudIcon) ? (st.Key == "home" ? config.HomeGrownBudIcon : null) : st.BudIcon;
                    var oo = o;
                    cards.Add(new KeyValuePair<float, Action<float, float>>(ok ? 2e6f + 1f + (1e5f - o.Deal.Grams) : 4e6f + o.Deal.Grams, (x, y) => card(x, y, icon, $"WANTED: {oo.Deal.Name} of {st.Name}",
                        $"{oo.Deal.Grams} g · by {oo.Buyer}", $"{oo.Price} {cur}", "SELL", $"cropcircles.sr fill {st.Key} {Mathf.RoundToInt(oo.Deal.Grams)}", ok)));
                }
            }
            if (tab != "wanted")
            {
                foreach (var st in config.Strains.Where(st => st != null))
                {
                    var price = ToSCBuy(PackPrice(st)); var ok = bal >= price; var s2 = st;
                    cards.Add(new KeyValuePair<float, Action<float, float>>(ok ? 1e5f - price : 3e6f + price, (x, y) => card(x, y, s2.Image, $"{config.PackSize}x {s2.Name} Clone",
                        $"sold by {SrVendor(s2)}", $"{price} {cur}", "BUY", "cropcircles.sr clone " + s2.Key, ok)));
                }
            }
            var sorted = cards.OrderBy(k => k.Key).ToList();
            page = MarketGrid(c, Mathf.Max(1, sorted.Count));
            for (var i = 0; i < sorted.Count; i++) sorted[i].Value((i % 3) * 205f, (i / 3) * 120f);
        }

        [ConsoleCommand("cropcircles.sr")]
        private void CmdSr(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !AppShown(player)) return;
            var act = arg.GetString(0);
            if (act == "tab") { var t = arg.GetString(1); srTab[player.userID] = t == "clones" || t == "wanted" ? t : "all"; DrawPcWindow(player, "dealer"); return; }
            if (config.LaptopEnabled && config.SellOnlyAtLaptop && !AtLaptop(player)) { CloseLaptop(player); player.ChatMessage("Sit at the dealer PC to trade."); return; }
            if (act == "clone") { SrBuyClones(player, StrainByKey(arg.GetString(1))); return; }
            if (act != "fill") return;
            // Each order has its own wait after you fill it (the other orders stay open).
            if (arg.GetString(1) == "all")
            {
                // fill all: everything you've got, less the Sell all discount
                var w0 = OrderWait(player, "all");
                if (w0 > 0) { SellNote(player, $"<color=#FF8A8A>That buyer's busy</color> · sell again in {w0}s"); return; }
                var all = BudItems(player);
                if (all.Count == 0) { SellNote(player, "<color=#FF8A8A>No buds to sell</color> · harvest first"); return; }
                int g0, total0; CountBuds(player, out g0, out total0);
                total0 = ToSC(total0);   // paid in SC
                if (total0 < 1) { SellNote(player, "<color=#FF8A8A>Not worth 1 SC yet</color> · grow some more"); return; }
                var sold0 = all.Sum(it => it.amount);
                foreach (var it in all) { it.RemoveFromContainer(); it.Remove(); }
                SetOrderWait(player, "all");
                GiveCoins(player, total0);
                SellNote(player, $"Sold <color=#9BE33A>{sold0} g</color> for {total0} SC");
                LogToFile("purchases", $"{DateTime.UtcNow:u} {player.displayName} ({player.UserIDString}) sold {sold0} g of buds on Silk Road for {total0} SC", this);
                NextTick(() => { DrawPcWindow(player, "dealer"); StartSellCountdown(player); });
                return;
            }
            // fill <strain key> <grams>: sell that deal of that strain
            var st = arg.GetString(1) == "home" ? HomeGrown() : StrainByKey(arg.GetString(1));
            var want = arg.GetInt(2, 0);
            var deal = config.BudDeals.FirstOrDefault(d => d != null && Mathf.Approximately(d.Grams, want));
            if (st == null || deal == null) return;
            var okey = st.Key + ":" + want;
            var wait = OrderWait(player, okey);
            if (wait > 0) { SellNote(player, $"<color=#FF8A8A>That buyer's busy</color> · sell again in {wait}s"); return; }
            var price = ToSC(DealPrice(deal, st));   // paid in SC
            if (price < 1) { SellNote(player, "<color=#FF8A8A>That buyer's gone</color> · the order's worth under 1 SC now"); return; }
            var items = BudItems(player).Where(it => BudStrain(it).Key == st.Key).ToList();
            if (items.Sum(it => it.amount) < want) { SellNote(player, $"<color=#FF8A8A>Need {want} g of {st.Name}</color>"); return; }
            var left = want;
            foreach (var it in items.OrderBy(it => it.amount))
            {
                if (left <= 0) break;
                var take = Mathf.Min(left, it.amount);
                left -= take;
                if (take >= it.amount) { it.RemoveFromContainer(); it.Remove(); }
                else { it.amount -= take; it.MarkDirty(); }
            }
            SetOrderWait(player, okey);
            GiveCoins(player, price);
            SellNote(player, $"Sold <color=#9BE33A>{want} g of {st.Name}</color> for {price} SC");
            LogToFile("purchases", $"{DateTime.UtcNow:u} {player.displayName} ({player.UserIDString}) sold {want} g of {st.Name} on Silk Road for {price} SC", this);
            NextTick(() => { DrawPcWindow(player, "dealer"); StartSellCountdown(player); });
        }

        // Buying a clone pack on Silk Road (what the old clone shop did).
        private void SrBuyClones(BasePlayer player, Strain strain)
        {
            if (strain == null) return;
            float last;
            if (buyCooldown.TryGetValue(player.userID, out last) && Time.realtimeSinceStartup - last < config.BuyCooldown) return;
            buyCooldown[player.userID] = Time.realtimeSinceStartup;
            // each listing has its own wait after you buy from it, like the buy orders
            var lw = OrderWait(player, "clone:" + strain.Key);
            if (lw > 0) { SellNote(player, $"<color=#FF8A8A>That seller's busy</color> · buy again in {lw}s"); return; }
            var price = ToSCBuy(PackPrice(strain));   // in SC
            var def = ItemManager.FindItemDefinition("clone.hemp");
            var stacks = def != null && def.stackable > 0 ? (config.PackSize + def.stackable - 1) / def.stackable : 1;
            if (CoinsOf(player) < price) SellNote(player, $"<color=#FF8A8A>Not enough SC</color> for {strain.Name} ({price} SC)");
            else if (FreeSlots(player) < stacks) SellNote(player, $"<color=#FF8A8A>No room</color> · needs {stacks} free slots · nothing charged");
            else if (!TakeCoins(player, price)) SellNote(player, "<color=#FF8A8A>Payment failed</color> · nothing charged");
            else if (!GiveClones(player, strain, config.PackSize)) { GiveCoins(player, price); SellNote(player, "<color=#FF8A8A>Couldn't give the clones</color> · refunded"); }
            else
            {
                SetOrderWait(player, "clone:" + strain.Key);
                SellNote(player, $"Bought <color=#9BE33A>{config.PackSize}x {strain.Name} Clone</color> from {SrVendor(strain)} for {price} SC");
                LogToFile("purchases", $"{DateTime.UtcNow:u} {player.displayName} ({player.UserIDString}) bought {config.PackSize}x {strain.Name} on Silk Road for {price} SC", this);
            }
            NextTick(() => { DrawPcWindow(player, "dealer"); StartSellCountdown(player); });
        }

        // The market sites' shared parts: the "Shop by category" box on the left, and the scrolling grid of
        // listing cards (3 across, 194x112, 120 apart) on the right. Both go on the current page.
        private const float MarketH = 345f;   // the sidebar and the grid, from under the header to the bottom
        private const string PcToastUi = "CropCircles.Laptop.Toast";
        // A notice at the bottom of a site's page (what you just bought or sold), as a rounded pill.
        private void PcToast(CuiElementContainer c, string parent, string note)
        {
            if (string.IsNullOrEmpty(note)) return;
            var plain = System.Text.RegularExpressions.Regex.Replace(note, "<[^>]+>", "");
            var w = Mathf.Min(600f, TextWidth(plain, 13, true) + 40f);
            c.Add(new CuiElement { Parent = parent, Name = PcToastUi, Components = { new CuiRectTransformComponent { AnchorMin = "0.5 0", AnchorMax = "0.5 0", OffsetMin = $"{F(-w / 2)} 12", OffsetMax = $"{F(w / 2)} 46" } } });
            var was = page; page = PcToastUi;
            TPill(c, "#35303D", 'L', 0, 0, w, 34);
            ATxt(c, page, note, 13, FontBold, TextAnchor.MiddleCenter, Hex(TText), 'L', 0, 0, w, 34);
            page = was;
        }

        private void MarketSide(CuiElementContainer c, string title)
        {
            AImg(c, page, "sr_side.png", 'L', 0, 0, 170, MarketH);
            TT(c, title, 13, true, TextAnchor.MiddleLeft, TText, 'L', 12, 6, 150, 22);
        }
        private string MarketGrid(CuiElementContainer c, int cards)
        {
            var grid = CuiHelper.GetGuid();
            c.Add(new CuiElement
            {
                Parent = page, Name = grid,
                Components =
                {
                    new CuiImageComponent { Color = "0 0 0 0" },
                    new CuiScrollViewComponent
                    {
                        Vertical = true, Horizontal = false, MovementType = UnityEngine.UI.ScrollRect.MovementType.Clamped, Inertia = true, DecelerationRate = 0.2f, ScrollSensitivity = 24f,
                        ContentTransform = new CuiRectTransform { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = $"0 {F(-Mathf.Max(MarketH, ((cards + 2) / 3) * 120f))}", OffsetMax = "0 0" },
                        VerticalScrollbar = new CuiScrollbar { Size = 6f, AutoHide = true, HandleColor = Hex("#4A4458"), HighlightColor = Hex("#5C5570"), PressedColor = Hex("#6E6684"), TrackColor = Hex("#1A1621") }
                    },
                    RectA('L', 180, 0, 604, MarketH)
                }
            });
            return grid;
        }
        // A market site's header: logo, name, a small tagline, and your balance on the right.
        private void MarketHead(CuiElementContainer c, string logo, string name, string tagline)
        {
            AImg(c, page, logo, 'L', 0, 2, 36, 36);
            ATxt(c, page, name, 24, FontMarker, TextAnchor.MiddleLeft, ColText, 'L', 42, -2, 300, 32);
            TT(c, tagline, 11, false, TextAnchor.MiddleLeft, TMuted, 'L', 44, 28, 300, 14);
        }

        // Placement measured from the top of the parent. side 'L': x from the left; 'R': x is the gap to the right
        // edge; 'S': stretches from x on the left to w (a gap) on the right. So the PC page works at any width.
        private static CuiRectTransformComponent RectA(char side, float x, float y, float w, float h)
        {
            if (side == 'R') return new CuiRectTransformComponent { AnchorMin = "1 1", AnchorMax = "1 1", OffsetMin = $"{F(-(x + w))} {F(-y - h)}", OffsetMax = $"{F(-x)} {F(-y)}" };
            if (side == 'S') return new CuiRectTransformComponent { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = $"{F(x)} {F(-y - h)}", OffsetMax = $"{F(-w)} {F(-y)}" };
            if (side == 'C') return new CuiRectTransformComponent { AnchorMin = "0.5 1", AnchorMax = "0.5 1", OffsetMin = $"{F(x - w / 2)} {F(-y - h)}", OffsetMax = $"{F(x + w / 2)} {F(-y)}" };   // x from the centre
            return new CuiRectTransformComponent { AnchorMin = "0 1", AnchorMax = "0 1", OffsetMin = $"{F(x)} {F(-y - h)}", OffsetMax = $"{F(x + w)} {F(-y)}" };
        }

        private void AImg(CuiElementContainer c, string parent, string file, char side, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { Raw(file, "1 1 1 1"), RectA(side, x, y, w, h) } });

        private void ATxt(CuiElementContainer c, string parent, string text, int size, string font, TextAnchor align, string color, char side, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiTextComponent { Text = text, FontSize = size, Font = font, Align = align, Color = color }, RectA(side, x, y, w, h) } });

        private CuiRectTransformComponent PcBalanceRect() => RectA('R', 12, 6, 92, 32);

        private void RedrawLaptopStock(BasePlayer player)
        {
            if (!AppShown(player)) return;
            var c = new CuiElementContainer();
            DrawLaptopStock(c, player);
            UiSend(player, PcFrame("dealer"), LaptopStockUi, c);
        }

        // Nothing stays open once you get up: open windows, Toke Browser's page and history, GrowTube's page and Pisscord's
        // channel all go back to the start (Toke's scam marking is a setting, so it stays).
        private void ResetPc(ulong id)
        {
            pcApps.Remove(id); pcZ.Remove(id); tokeView.Remove(id); tubeView.Remove(id); pcChan.Remove(id);
            startShown.Remove(id); pcMenuQ.Remove(id); pcMenuEdit.Remove(id);
        }

        private void CloseLaptop(BasePlayer player)
        {
            if (player == null || !laptopDesk.Remove(player.userID)) return;
            ResetPc(player.userID);
            SavePcState();
            iconClick.Remove(player.userID);
            iconClickId.Remove(player.userID);
            pcChatLast.Remove(player.userID);
            pcChatEdit.Remove(player.userID);
            startShown.Remove(player.userID);
            pcLocked.Remove(player.userID); pcHello.Remove(player.userID); pcShutting.Remove(player.userID);
            Timer bt; if (pcBootTimers.TryGetValue(player.userID, out bt)) { bt?.Destroy(); pcBootTimers.Remove(player.userID); }
            CuiHelper.DestroyUi(player, LaptopUi);
            PcForget(player);
        }

        // The power button (and Shut down on the log-in screen): the shut-down screen (the dark screen, the logo,
        // "Shutting down..." and the bar emptying), then you get up from the desk.
        private const string PcShutUi = "CropCircles.Laptop.Shut";
        [ConsoleCommand("cropcircles.pc.shutdown")]
        private void CmdPcShutdown(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null || !LaptopOpen(player) || pcShutting.Contains(player.userID)) return;
            pcShutting.Add(player.userID);
            pcLocked.Add(player.userID);   // nothing else is drawn from now on
            PcMenuClose(player);
            Timer bt; if (pcBootTimers.TryGetValue(player.userID, out bt)) { bt?.Destroy(); pcBootTimers.Remove(player.userID); }
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Parent = LaptopUi, Name = PcShutUi, Components = { Raw("pc_boot.png"), PcGlass() } });
            PcMidPic(c, PcShutUi, "logo.png", -55, -110, 110, 110);
            PcMidText(c, PcShutUi, "Shutting down...", 28, FontBold, ColText, -300, 14, 600, 36);
            c.Add(new CuiElement { Parent = PcShutUi, Name = PcShutUi + ".Bar", Components = { new CuiImageComponent { Color = Hex("#2A2433") }, PcMid(-130, 68, 260, 6) } });
            CuiHelper.DestroyUi(player, PcShutUi);
            CuiHelper.AddUi(player, c);
            var step = 4; var each = Mathf.Max(0.5f, config.PcShutSeconds) / 5f;
            Action bar = () =>
            {
                var b = new CuiElementContainer();
                b.Add(new CuiElement { Parent = PcShutUi + ".Bar", Name = PcShutUi + ".Fill", Components = { new CuiImageComponent { Color = Hex("#9BE33A") }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = $"{F(step / 4f)} 1" } } });
                CuiHelper.DestroyUi(player, PcShutUi + ".Fill");
                if (step > 0) CuiHelper.AddUi(player, b);
            };
            bar();
            pcBootTimers[player.userID] = timer.Repeat(each, 5, () =>
            {
                if (player == null || !player.IsConnected || !LaptopOpen(player)) { pcShutting.Remove(player.userID); return; }
                if (--step >= 0) { bar(); return; }
                pcBootTimers.Remove(player.userID); pcShutting.Remove(player.userID);
                StandUp(player);
            });
        }
        private readonly HashSet<ulong> pcShutting = new HashSet<ulong>();

        [ConsoleCommand("cropcircles.pc.close")]
        private void CmdLaptopClose(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null) return;
            StandUp(player);
        }
        // closes the PC and gets you up from the desk
        private void StandUp(BasePlayer player)
        {
            BaseEntity desk;
            laptopDesk.TryGetValue(player.userID, out desk);
            CloseLaptop(player);
            var seat = desk as BaseMountable;
            if (seat != null && player.GetMounted() == seat) seat.DismountPlayer(player);
        }

        // /ccpc (admin): open the dealer PC without a desk, to see it.
        [ChatCommand("ccpc")]
        private void ChatLaptop(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            OpenLaptop(player, null);
        }

        // The deal buttons and Sell all. While the dealer's busy each button shows the seconds left instead of its price.
        private const string SellBtnsUi = "CropCircles.Welcome.SellBtns";
        private readonly Dictionary<ulong, Timer> sellTickTimers = new Dictionary<ulong, Timer>();

        // Silk Road: each buy order's own wait after you fill it ("all" is everything you've got).
        private readonly Dictionary<ulong, Dictionary<string, float>> orderCooldown = new Dictionary<ulong, Dictionary<string, float>>();

        private void SetOrderWait(BasePlayer player, string key)
        {
            Dictionary<string, float> d;
            if (!orderCooldown.TryGetValue(player.userID, out d)) orderCooldown[player.userID] = d = new Dictionary<string, float>();
            d[key] = Time.realtimeSinceStartup;
        }

        private int OrderWait(BasePlayer player, string key)
        {
            Dictionary<string, float> d; float last;
            if (!orderCooldown.TryGetValue(player.userID, out d) || !d.TryGetValue(key, out last)) return 0;
            return Mathf.Max(0, Mathf.CeilToInt(config.SellCooldown - (Time.realtimeSinceStartup - last)));
        }

        private int AnyOrderWait(BasePlayer player)
        {
            Dictionary<string, float> d;
            if (!orderCooldown.TryGetValue(player.userID, out d)) return 0;
            return d.Keys.Select(k => OrderWait(player, k)).DefaultIfEmpty(0).Max();
        }

        private int SellWait(BasePlayer player)
        {
            float last;
            if (!sellCooldown.TryGetValue(player.userID, out last)) return 0;
            return Mathf.Max(0, Mathf.CeilToInt(config.SellCooldown - (Time.realtimeSinceStartup - last)));
        }

        private void DrawSellButtons(CuiElementContainer c, BasePlayer player, string parent)
        {
            if (parent == LaptopContentUi) // right-hand end of the PC's sell bar, whatever its width
                c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "1 0", AnchorMax = "1 0", OffsetMin = $"-456 {F(ContentH - 425)}", OffsetMax = $"-16 {F(ContentH - 393)}" } }, parent, SellBtnsUi);
            else
                c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"328 {F(ContentH - 425)}", OffsetMax = $"768 {F(ContentH - 393)}" } }, parent, SellBtnsUi);
            var wait = SellWait(player);
            // menu opened (or redrawn) mid-wait: keep the countdown going
            if (wait > 0 && !sellTickTimers.ContainsKey(player.userID)) NextTick(() => { if (player != null && !sellTickTimers.ContainsKey(player.userID)) StartSellCountdown(player); });
            var waitText = $"<size=9>WAIT {wait}s</size>";
            var btnImg = wait > 0 ? "buy_off.png" : "buy.png";       // greyed out while the dealer's busy
            var btnCol = wait > 0 ? ColMuted : ColOnGreen;
            var bx = 0f;
            foreach (var d in config.BudDeals.Where(d => d != null && !string.IsNullOrEmpty(d.Button) && d.Grams >= 1f && Mathf.Approximately(d.Grams, Mathf.Round(d.Grams))).OrderBy(d => d.Grams).Take(5))
            {
                Img(c, SellBtnsUi, btnImg, bx, 0, 64, 32, 32);
                var prices = config.Strains.Where(st => st != null).Concat(new[] { HomeGrown() }).Select(st => DealPrice(d, st)).ToList();
                var lo = prices.Min(); var hi = prices.Max();
                var sub = wait > 0 ? waitText : $"<size=9>{(lo == hi ? lo.ToString() : lo + "-" + hi)}</size>";
                Txt(c, SellBtnsUi, $"{d.Button}\n{sub}", 12, FontBold, TextAnchor.MiddleCenter, btnCol, bx, 0, 64, 32, 32);
                Btn(c, SellBtnsUi, "cropcircles.shop.sellbuds " + Mathf.RoundToInt(d.Grams), bx, 0, 64, 32, 32);
                bx += 72;
            }
            var allSub = wait > 0 ? waitText : config.SellAllDiscount > 0f ? $"<size=9>-{Mathf.RoundToInt(config.SellAllDiscount * 100)}%</size>" : "";
            Img(c, SellBtnsUi, btnImg, 360, 0, 80, 32, 32);
            Txt(c, SellBtnsUi, allSub.Length > 0 ? $"SELL ALL\n{allSub}" : "SELL ALL", 12, FontBold, TextAnchor.MiddleCenter, btnCol, 360, 0, 80, 32, 32);
            Btn(c, SellBtnsUi, "cropcircles.shop.sellbuds", 360, 0, 80, 32, 32);
        }

        // Silk Road's SELL buttons, so the countdown redraws just them.
        private const string SrSellBtnUi = "CropCircles.Sr.Sell";
        private readonly Dictionary<ulong, List<KeyValuePair<string, Action<CuiElementContainer>>>> srSellBtns = new Dictionary<ulong, List<KeyValuePair<string, Action<CuiElementContainer>>>>();

        private void RedrawSellButtons(BasePlayer player)
        {
            if (player != null && player.IsConnected && LaptopOpen(player))
            {
                List<KeyValuePair<string, Action<CuiElementContainer>>> sells;
                var tp = AppOpen(player, "dealer") ? TokeOf(player).Page : null;   // Silk Road's or Armory's buttons
                if ((tp != "dealer" && tp != "guns") || !srSellBtns.TryGetValue(player.userID, out sells)) return;
                foreach (var b in sells) { var one = new CuiElementContainer(); b.Value(one); UiSend(player, PcFrame("dealer"), b.Key, one); }
                return;
            }
            if (player == null || !player.IsConnected || !SellScreen(player) || LaptopOpen(player)) return;   // Silk Road has no sell buttons
            if (!LaptopOpen(player) && config.LaptopEnabled && config.SellOnlyAtLaptop) return;
            var c = new CuiElementContainer();
            DrawSellButtons(c, player, SellParent(player));
            UiSend(player, RootUi, SellBtnsUi, c);
        }

        // Counts the buttons down once a second until the dealer's free again.
        private void StartSellCountdown(BasePlayer player)
        {
            var id = player.userID;
            Timer old;
            if (sellTickTimers.TryGetValue(id, out old)) old?.Destroy();
            Timer t = null;
            t = timer.Every(1f, () =>
            {
                var done = player == null || !player.IsConnected || (SellWait(player) <= 0 && AnyOrderWait(player) <= 0);
                RedrawSellButtons(player);
                if (done) { t?.Destroy(); sellTickTimers.Remove(id); }
            });
            sellTickTimers[id] = t;
            RedrawSellButtons(player);
        }

        private const string SellUi = "CropCircles.Welcome.Sell";

        private void DrawSellLine(CuiElementContainer c, BasePlayer player, string parent)
        {
            int grams, value;
            CountBuds(player, out grams, out value);
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"70 {F(ContentH - 430)}", OffsetMax = $"320 {F(ContentH - 408)}" } }, parent, SellUi);
            string note;
            if (sellNotes.TryGetValue(player.userID, out note))
                Txt(c, SellUi, note, 14, FontBold, TextAnchor.MiddleLeft, ColText, 0, 0, 250, 22, 22);
            else
                Txt(c, SellUi, $"You have <color=#9BE33A>{grams} g</color> · all: {value} {CurrencyName()}", 14, FontBold, TextAnchor.MiddleLeft, ColText, 0, 0, 250, 22, 22);
        }

        // Shop messages show in the menu for a few seconds: buying in the header (where the subtitle is),
        // selling on the sell bar (where "You have" is). If the menu is closed they go to chat instead.
        private const string ShopNoteUi = "CropCircles.Welcome.ShopNote";
        private const float NoteSeconds = 4f;
        private readonly Dictionary<ulong, string> shopNotes = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, string> sellNotes = new Dictionary<ulong, string>();
        private readonly Dictionary<ulong, Timer> shopNoteTimers = new Dictionary<ulong, Timer>();
        private readonly Dictionary<ulong, Timer> sellNoteTimers = new Dictionary<ulong, Timer>();

        private void DrawShopNote(CuiElementContainer c, BasePlayer player, string parent)
        {
            c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"230 {F(ContentH - 38)}", OffsetMax = $"570 {F(ContentH - 6)}" } }, parent, ShopNoteUi);
            string note;
            if (shopNotes.TryGetValue(player.userID, out note))
                Txt(c, ShopNoteUi, note, 13, FontBold, TextAnchor.MiddleRight, ColText, 0, 0, 340, 32, 32);
            else
                Txt(c, ShopNoteUi, $"Packs of {config.PackSize} pre-bred clones · genes locked in", 13, FontRegular, TextAnchor.MiddleRight, ColMuted, 0, 0, 340, 32, 32);
        }

        private void RedrawShopNote(BasePlayer player)
        {
            if (player == null || !player.IsConnected || !openTab.ContainsKey(player.userID)) return;
            var c = new CuiElementContainer();
            DrawShopNote(c, player, PageName("shop"));
            UiSend(player, RootUi, ShopNoteUi, c);
        }

        private void ShopNote(BasePlayer player, string text) => Note(player, text, shopNotes, shopNoteTimers, RedrawShopNote);
        private void SellNote(BasePlayer player, string text) => Note(player, text, sellNotes, sellNoteTimers, RedrawSell);

        private void Note(BasePlayer player, string text, Dictionary<ulong, string> notes, Dictionary<ulong, Timer> timers, Action<BasePlayer> redraw)
        {
            if (player == null) return;
            if (!MenuOpen(player)) { player.ChatMessage(text + "."); return; }
            var id = player.userID;
            notes[id] = text;
            Timer old;
            if (timers.TryGetValue(id, out old)) old?.Destroy();
            redraw(player);
            timers[id] = timer.Once(NoteSeconds, () => { notes.Remove(id); timers.Remove(id); redraw(player); });
        }

        private void RedrawSell(BasePlayer player)
        {
            if (player == null || !player.IsConnected || !SellScreen(player)) return;
            if (LaptopOpen(player))
            {
                // on Silk Road: the notice at the bottom, and the cards
                string note; sellNotes.TryGetValue(player.userID, out note);
                var t = new CuiElementContainer(); PcToast(t, LaptopContentUi, note); UiSend(player, PcFrame("dealer"), PcToastUi, t);
                RedrawLaptopStock(player);
                return;
            }
            if (!LaptopOpen(player) && config.LaptopEnabled && config.SellOnlyAtLaptop) return; // the shop has no sell line then
            var c = new CuiElementContainer();
            DrawSellLine(c, player, SellParent(player));
            UiSend(player, RootUi, SellUi, c);
            RedrawLaptopStock(player);
        }

        private void RedrawBalance(BasePlayer player)
        {
            if (!SellScreen(player) || LaptopOpen(player)) return;   // the Toke sites show your SC instead
            var c = new CuiElementContainer();
            if (LaptopOpen(player)) c.Add(new CuiElement { Parent = SellParent(player), Name = BalanceUi, Components = { new CuiImageComponent { Color = "0 0 0 0" }, PcBalanceRect() } });
            else c.Add(new CuiPanel { Image = { Color = "0 0 0 0" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"680 {F(ContentH - 38)}", OffsetMax = $"772 {F(ContentH - 6)}" } }, SellParent(player), BalanceUi);
            Txt(c, BalanceUi, $"{GetBalance(player)} {CurrencyName()}", 14, FontBold, TextAnchor.MiddleRight, ColNeon, 0, 0, 92, 32, 32);
            UiSend(player, RootUi, BalanceUi, c);
        }

        private void DrawRules(CuiElementContainer c)
        {
            Heading(c, "House rules");
            for (var i = 0; i < config.Rules.Count && i < 6; i++)
            {
                var r = Split(config.Rules[i]);
                var x = (i % 2) * 400f;
                var y = 56f + (i / 2) * 96f;
                Img(c, page, "tip.png", x, y, 384, 84, ContentH);
                var top = CentredTop(y, 84, r[0], 15, r[1], 12, 316, 6);
                Txt(c, page, (i + 1).ToString("00"), 14, FontBold, TextAnchor.UpperLeft, ColNeon, x + 20, top + 1, 26, 20, ContentH);
                Txt(c, page, r[0], 15, FontBold, TextAnchor.UpperLeft, ColText, x + 54, top, 316, 20, ContentH);
                Txt(c, page, r[1], 12, FontRegular, TextAnchor.UpperLeft, ColMuted, x + 54, top + LineH(15) + 6, 316, 34, ContentH);
            }
        }

        // Text measuring, so a title + description block can sit in the middle of its box however many lines the
        // description wraps to. Widths are Roboto Condensed's own (per 1000 em, ASCII 32-126); line height is its ascent + descent.
        private static readonly short[] RcRegular = { 229,246,320,548,494,633,544,175,314,319,431,497,197,248,264,371,494,494,494,494,494,494,494,494,494,494,233,203,446,479,460,422,769,577,546,567,571,497,481,591,620,250,483,545,476,755,620,601,554,601,531,519,521,562,561,762,551,525,523,250,370,250,371,405,309,479,493,462,496,469,316,493,483,229,224,451,229,753,484,502,493,500,305,456,296,483,428,650,439,417,439,307,244,307,589 };
        private static readonly short[] RcBold = { 230,261,321,528,505,638,579,162,323,324,454,476,245,361,291,332,505,505,505,505,505,505,505,505,505,505,273,253,447,503,454,447,766,597,561,570,565,491,476,585,614,270,490,553,479,758,612,604,568,604,553,540,542,571,578,750,560,542,530,264,381,264,391,400,331,471,495,460,496,479,328,503,492,252,245,478,252,742,492,498,495,497,331,454,307,492,449,633,452,445,452,298,253,298,558 };

        private static float LineH(int size) => size * 1.172f;

        private static float TextWidth(string s, int size, bool bold)
        {
            var t = bold ? RcBold : RcRegular; float w = 0;
            foreach (var ch in s) w += ch >= 32 && ch <= 126 ? t[ch - 32] : ch == '\u2014' ? 678 : ch == '\u00B7' ? 244 : 500;
            return w * size / 1000f;
        }

        // How many lines Unity's word wrap gives this text in a box this wide.
        private static int TextLines(string s, int size, float width, bool bold)
        {
            var lines = 1; float line = 0; var space = TextWidth(" ", size, bold);
            foreach (var word in s.Split(' '))
            {
                var w = TextWidth(word, size, bold);
                if (line > 0 && line + space + w > width) { lines++; line = w; }
                else line += (line > 0 ? space : 0) + w;
            }
            return lines;
        }

        // Top of a title line + gap + description lines, centred in a box from boxY that is boxH tall.
        private static float CentredTop(float boxY, float boxH, string title, int titleSize, string desc, int descSize, float width, float gap)
        {
            var h = LineH(titleSize) + gap + TextLines(desc, descSize, width, false) * LineH(descSize);
            return boxY + Mathf.Round((boxH - h) / 2f);
        }

        private void DrawGrow(CuiElementContainer c)
        {
            Img(c, page, "leaf.png", 0, 0, 48, 48, ContentH);
            Txt(c, page, "Grow guide", 26, FontMarker, TextAnchor.MiddleLeft, ColText, 62, 0, 400, 30, ContentH);
            Txt(c, page, "Every plant has 6 genes. Breed toward green, breed out red.", 14, FontRegular, TextAnchor.MiddleLeft, ColMuted, 62, 30, 600, 20, ContentH);

            var genes = new[]
            {
                new[] { "G", "Growth", "Grows faster", ColNeon }, new[] { "Y", "Yield", "More per harvest", ColNeon },
                new[] { "H", "Hardiness", "Copes with bad conditions", ColNeon }, new[] { "W", "Water", "Drinks more water", ColBad },
                new[] { "X", "Empty", "Does nothing", ColBad }
            };
            for (var i = 0; i < genes.Length; i++)
            {
                var x = i * 159f;
                Img(c, page, "gene.png", x, 62, 148, 66, ContentH);
                Txt(c, page, genes[i][0], 22, FontMono, TextAnchor.MiddleLeft, genes[i][3], x + 14, 62, 24, 66, ContentH);
                var top = CentredTop(62, 66, genes[i][1], 13, genes[i][2], 11, 100, 2);
                Txt(c, page, genes[i][1], 13, FontBold, TextAnchor.UpperLeft, ColText, x + 42, top, 100, 18, ContentH);
                Txt(c, page, genes[i][2], 11, FontRegular, TextAnchor.UpperLeft, ColMuted, x + 42, top + LineH(13) + 2, 100, 30, ContentH);
            }

            Img(c, page, "target.png", 0, 142, 784, 64, ContentH);
            Txt(c, page, "TARGET CLONE", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 24, 142, 110, 64, ContentH);
            Txt(c, page, "G G G Y Y Y", 24, FontMono, TextAnchor.MiddleLeft, ColNeon, 140, 142, 260, 64, ContentH);
            Txt(c, page, "or YYYYGG for max yield", 13, FontRegular, TextAnchor.MiddleLeft, ColMuted, 410, 142, 300, 64, ContentH);

            var tips = new[]
            {
                new[] { "Planters", "Large planter boxes give the best ground score. Keep them inside walls." },
                new[] { "Water", "Sprinklers on a water pump or barrel keep saturation steady." },
                new[] { "Light & heat", "Ceiling lights for round-the-clock growth; heaters in snow biomes." },
                new[] { "Breeding", "Neighbouring plants pass genes on. Clone the winner, bin the rest." }
            };
            for (var i = 0; i < tips.Length; i++)
            {
                var x = (i % 2) * 400f;
                var y = 220f + (i / 2) * 96f;
                Img(c, page, "tip.png", x, y, 384, 84, ContentH);
                var top = CentredTop(y, 84, tips[i][0], 14, tips[i][1], 12, 344, 6);
                Txt(c, page, tips[i][0], 14, FontBold, TextAnchor.UpperLeft, ColText, x + 20, top, 344, 20, ContentH);
                Txt(c, page, tips[i][1], 12, FontRegular, TextAnchor.UpperLeft, ColMuted, x + 20, top + LineH(14) + 6, 344, 34, ContentH);
            }
        }

        private void DrawWipe(CuiElementContainer c)
        {
            Img(c, page, "hero_wipe.png", 0, 0, 784, 150, ContentH);
            Txt(c, page, "Harvest day", 26, FontMarker, TextAnchor.MiddleLeft, ColText, 30, 16, 520, 40, ContentH);
            Txt(c, page, "NEXT WIPE · MAP + BLUEPRINTS", 10, FontBold, TextAnchor.UpperLeft, ColGold, 30, 62, 400, 16, ContentH);
            var t = NextWipe();
            Txt(c, page, t.HasValue ? t.Value.ToString("dddd d MMMM · HH:mm", CultureInfo.InvariantCulture) + " GMT" : config.NextWipeUtc,
                22, FontBold, TextAnchor.UpperLeft, ColText, 30, 80, 600, 30, ContentH);

            var info = new[]
            {
                new[] { "SCHEDULE", "Monthly forced wipe", "1st Thursday, 19:00 GMT" },
                new[] { "MAP", config.MapLabel, "Procedural" },
                new[] { "BLUEPRINTS", "Wiped monthly", "With every forced wipe" }
            };
            for (var i = 0; i < info.Length; i++)
            {
                var x = i * 265f;
                Img(c, page, "info.png", x, 166, 254, 84, ContentH);
                Txt(c, page, info[i][0], 10, FontBold, TextAnchor.UpperLeft, ColMuted, x + 20, 182, 220, 16, ContentH);
                Txt(c, page, info[i][1], 15, FontBold, TextAnchor.UpperLeft, ColText, x + 20, 200, 220, 20, ContentH);
                Txt(c, page, info[i][2], 12, FontRegular, TextAnchor.UpperLeft, ColMuted, x + 20, 222, 220, 18, ContentH);
            }
        }

        private void DrawCommands(CuiElementContainer c)
        {
            Heading(c, "Commands");
            for (var i = 0; i < config.Commands.Count && i < 12; i++)
            {
                var cmd = Split(config.Commands[i]);
                var x = (i % 2) * 400f;
                var y = 56f + (i / 2) * 56f;
                Img(c, page, "cmd.png", x, y, 384, 46, ContentH);
                Txt(c, page, cmd[0], 13, FontMono, TextAnchor.MiddleLeft, ColNeon, x + 20, y, 100, 46, ContentH);
                Txt(c, page, cmd[1], 14, FontRegular, TextAnchor.MiddleLeft, ColSoft, x + 126, y, 250, 46, ContentH);
            }
        }

        // ---------------- Kits ----------------
        // Up to 4 kits from the config, two by two: the first item's icon, name, cooldown, description, every item with
        // its amount, then Ready / Ready in 3h 12m / VIP only and CLAIM. Claims are kept in data/CropCircles_Kits.json
        // and a new wipe makes every kit ready again.
        private Dictionary<ulong, Dictionary<string, DateTime>> kitClaims = new Dictionary<ulong, Dictionary<string, DateTime>>();
        private void SaveKits() => Interface.Oxide.DataFileSystem.WriteObject(Name + "_Kits", kitClaims);
        private bool KitAllowed(BasePlayer p, KitDef k) => string.IsNullOrEmpty(k.Permission) || permission.UserHasPermission(p.UserIDString, k.Permission);
        private TimeSpan KitWait(BasePlayer p, KitDef k)
        {
            Dictionary<string, DateTime> mine; DateTime last;
            if (IsAdmin(p)) return TimeSpan.Zero;   // admins claim any kit as often as they like
            if (k.CooldownHours <= 0 || !kitClaims.TryGetValue(p.userID, out mine) || !mine.TryGetValue(k.Key, out last)) return TimeSpan.Zero;
            var left = last.AddHours(k.CooldownHours) - DateTime.UtcNow;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
        private static string KitEvery(float h) => h <= 0 ? "No cooldown" : h < 1 ? $"Every {Mathf.RoundToInt(h * 60)}m" : $"Every {h.ToString("0.#", CultureInfo.InvariantCulture)}h";
        private static string KitLeft(TimeSpan t) => t.TotalHours >= 1 ? $"Ready in {(int)t.TotalHours}h {t.Minutes}m" : $"Ready in {Math.Max(1, (int)Math.Ceiling(t.TotalMinutes))}m";

        private void DrawKits(CuiElementContainer c, BasePlayer player)
        {
            Heading(c, "Kits");
            var kits = (config.Kits ?? new List<KitDef>()).Where(k => k != null && !string.IsNullOrEmpty(k.Key)).Take(4).ToList();
            if (kits.Count == 0) { Txt(c, page, "No kits on this server.", 14, FontRegular, TextAnchor.MiddleLeft, ColMuted, 0, 56, 400, 30, ContentH); return; }
            for (var i = 0; i < kits.Count; i++)
            {
                var k = kits[i]; var x = (i % 2) * 400f; var y = 52f + (i / 2) * 184f;
                Img(c, page, "kit_card.png", x, y, 384, 170, ContentH);
                var first = k.Items.Count > 0 ? ItemManager.FindItemDefinition(k.Items[0].Item) : null;
                if (first != null) c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { ItemId = first.itemid }, Rect(x + 16, y + 14, 48, 48, ContentH) } });
                Txt(c, page, k.Name ?? k.Key, 18, FontBold, TextAnchor.MiddleLeft, ColText, x + 76, y + 12, 180, 26, ContentH);
                Txt(c, page, KitEvery(k.CooldownHours), 12, FontRegular, TextAnchor.MiddleRight, ColMuted, x + 236, y + 12, 132, 26, ContentH);
                Txt(c, page, k.Description ?? "", 12, FontRegular, TextAnchor.UpperLeft, ColSoft, x + 76, y + 40, 292, 32, ContentH);
                for (var j = 0; j < k.Items.Count && j < 8; j++)   // every item, with its amount
                {
                    var def = ItemManager.FindItemDefinition(k.Items[j].Item); var ix = x + 16 + j * 44f;
                    Img(c, page, "cmd.png", ix, y + 78, 38, 38, ContentH);
                    if (def != null) c.Add(new CuiElement { Parent = page, Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { ItemId = def.itemid }, Rect(ix + 4, y + 82, 30, 30, ContentH) } });
                    if (k.Items[j].Amount > 1) Txt(c, page, "x" + k.Items[j].Amount, 9, FontBold, TextAnchor.LowerRight, ColText, ix, y + 78, 36, 37, ContentH);
                }
                var allowed = KitAllowed(player, k); var wait = KitWait(player, k); var ready = allowed && wait == TimeSpan.Zero;
                Txt(c, page, !allowed ? "VIP only" : ready ? "Ready" : KitLeft(wait), 13, FontBold, TextAnchor.MiddleLeft, !allowed ? "1 0.54 0.54 1" : ready ? ColNeon : ColMuted, x + 16, y + 128, 240, 32, ContentH);
                Img(c, page, ready ? "buy.png" : "buy_off.png", x + 268, y + 128, 100, 32, ContentH);
                Txt(c, page, "CLAIM", 13, FontBold, TextAnchor.MiddleCenter, ready ? "0.07 0.13 0.04 1" : ColMuted, x + 268, y + 128, 100, 32, ContentH);
                if (ready) Btn(c, page, "cropcircles.kit " + k.Key, x + 268, y + 128, 100, 32, ContentH);
            }
        }

        [ConsoleCommand("cropcircles.kit")]
        private void CmdKit(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null) return;
            var k = (config.Kits ?? new List<KitDef>()).FirstOrDefault(x => x != null && x.Key == arg.GetString(0));
            if (k == null || !KitAllowed(player, k) || KitWait(player, k) > TimeSpan.Zero) return;
            foreach (var it in k.Items)
            {
                var item = it == null ? null : ItemManager.CreateByName(it.Item, Math.Max(1, it.Amount));
                if (item == null) continue;
                if (!player.inventory.GiveItem(item)) item.Drop(player.GetDropPosition(), player.GetDropVelocity());   // full: it drops at your feet
            }
            Dictionary<string, DateTime> mine;
            if (!kitClaims.TryGetValue(player.userID, out mine)) kitClaims[player.userID] = mine = new Dictionary<string, DateTime>();
            mine[k.Key] = DateTime.UtcNow; SaveKits();
            player.ChatMessage($"You claimed the {k.Name} kit.");
            string tab; if (openTab.TryGetValue(player.userID, out tab) && tab == "kits") RedrawKitsPage(player);
        }

        [ConsoleCommand("cropcircles.ui.tab")]
        private void CmdTab(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null) return;
            var tab = arg.GetString(0, "home");
            if (!Tabs.Contains(tab)) return;
            string current;
            if (!openTab.TryGetValue(player.userID, out current)) { OpenWelcome(player, tab); return; }
            openTab[player.userID] = tab;
            if (config.SwitchTabsInPlace) ShowTab(player, current, tab);
            else DrawNavAndContent(player, tab);
        }

        [ConsoleCommand("cropcircles.ui.close")]
        private void CmdClose(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            if (player == null) return;
            CuiHelper.DestroyUi(player, RootUi);
            openTab.Remove(player.userID);
        }

        [ChatCommand("info")] private void ChatInfo(BasePlayer player, string command, string[] args) => ToggleWelcome(player, "home");
        [ChatCommand("shop")] private void ChatShop(BasePlayer player, string command, string[] args) => player.ChatMessage("Clones are on <color=#9BE33A>Silk Road</color> now: sit at a dealer PC and open Toke Browser.");
        [ChatCommand("kits")] private void ChatKits(BasePlayer player, string command, string[] args) => OpenWelcome(player, "kits");
        [ChatCommand("kit")] private void ChatKit(BasePlayer player, string command, string[] args) => OpenWelcome(player, "kits");
        [ChatCommand("rules")] private void ChatRules(BasePlayer player, string command, string[] args) => OpenWelcome(player, "rules");
        [ChatCommand("grow")] private void ChatGrow(BasePlayer player, string command, string[] args) => OpenWelcome(player, "grow");

        // ---------------- /remove (admins) ----------------
        // /remove turns remove mode on: each hammer hit removes what it hits (building blocks, doors, deployables, anything but
        // players). /remove again turns it off, and so do 60 seconds without a hit. Nothing is refunded.
        private readonly Dictionary<ulong, DateTime> removeUntil = new Dictionary<ulong, DateTime>();
        private const double RemoveIdleSeconds = 60;

        [ChatCommand("remove")]
        private void ChatRemove(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            if (removeUntil.Remove(player.userID)) { player.ChatMessage("Remove mode <color=#F5C542>off</color>."); return; }
            removeUntil[player.userID] = DateTime.UtcNow.AddSeconds(RemoveIdleSeconds);
            player.ChatMessage("Remove mode <color=#9BE33A>on</color>: hit anything with a hammer to remove it. Type /remove again to stop (it also stops after 60 s without a hit).");
        }

        private object OnHammerHit(BasePlayer player, HitInfo info)
        {
            DateTime until;
            if (player == null || !removeUntil.TryGetValue(player.userID, out until)) return null;
            if (DateTime.UtcNow > until || !IsAdmin(player)) { removeUntil.Remove(player.userID); player.ChatMessage("Remove mode <color=#F5C542>off</color>."); return null; }
            var ent = info?.HitEntity;
            if (ent == null || ent.IsDestroyed || ent is BasePlayer) return null;
            removeUntil[player.userID] = DateTime.UtcNow.AddSeconds(RemoveIdleSeconds);
            var name = ent.ShortPrefabName;
            ent.Kill(BaseNetworkable.DestroyMode.Gib);
            Puts($"{player.displayName} ({player.UserIDString}) removed {name} with /remove.");
            return true;                                        // no repair or upgrade from this hit
        }

        [ChatCommand("wipe")]
        private void ChatWipe(BasePlayer player, string command, string[] args)
        {
            var t = NextWipe();
            if (!t.HasValue) { player.ChatMessage($"Next wipe: {config.NextWipeUtc}"); return; }
            var left = t.Value - DateTime.UtcNow;
            player.ChatMessage($"Next wipe: <color=#F5C542>{NextWipeShort()}</color> ({Math.Max(0, (int)left.TotalDays)}d {Math.Max(0, left.Hours)}h to go)");
        }

        private void ToggleWelcome(BasePlayer player, string tab)
        {
            if (openTab.ContainsKey(player.userID))
            {
                CuiHelper.DestroyUi(player, RootUi);
                openTab.Remove(player.userID);
                return;
            }
            OpenWelcome(player, tab);
        }

        #endregion

        #region Shops (vending machines and monument shops)

        // A layer over Rust's own shop screen, like the cupboard panel: opening a vending machine (a player's, or the shops at
        // Outpost and Bandit Camp) opens Rust's screen as usual, and over all of it goes ours, on the Auto Upgrade panel's background:
        // the header (logo, shop name, column names), and a card per offer (the item, how many you get, how many are left,
        // the currency and price, the mark-up) with our own - / amount / + / BUY where Rust's are. Buying is Rust's own
        // transaction. More than 7 offers scroll. Machine owners keep Rust's own screen.
        // It sits on Rust's 1920x1080 inventory layout where Rust's shop panel is (570x709 at 1249,206), and covers it all.
        private const string ShopUi = "CropCircles.Shop";
        private const float ShPX = 1249, ShPY = 206, ShPW = 570, ShPH = 709, ShE = 6;
        // laid out like the cupboard panel: 10 margins, the header to 74, the cards from 84, 6 apart
        private const float ShRow0 = 84, ShRowH = 80, ShRowStep = 86, ShCardW = 550;
        private readonly Dictionary<ulong, VendingMachine> shopOpen = new Dictionary<ulong, VendingMachine>();
        private Timer shopTimer;

        private object OnVendingShopOpen(VendingMachine machine, BasePlayer player)
        {
            if (!config.ShopsEnabled || machine == null || player == null || machine is InvisibleVendingMachine) return null;
            if (!(machine is NPCVendingMachine) && machine.CanPlayerAdmin(player)) return null;   // the owner: Rust's screen as it is
            NextTick(() => { if (player != null && player.IsConnected && machine != null && !machine.IsDestroyed) ShopShow(player, machine); });
            return null;   // Rust opens its shop screen as usual; the layer goes on top
        }

        private void ShopShow(BasePlayer player, VendingMachine machine)
        {
            shopOpen[player.userID] = machine; shopQty[player.userID] = new Dictionary<int, int>();
            UiForget(player, ShopUi);
            CuiHelper.DestroyUi(player, ShopUi);
            var n = machine.sellOrders?.sellOrders?.Count ?? 0;
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Parent = "Overlay", Name = ShopUi, Components = { new CuiRectTransformComponent { AnchorMin = "0.5 0", AnchorMax = "0.5 0", OffsetMin = $"{F((ShPX - 960) * AuK)} {F((1080 - ShPY - ShPH) * AuK)}", OffsetMax = $"{F((ShPX + ShPW - 960) * AuK)} {F((1080 - ShPY) * AuK)}" } } });
            const float fade = 0.1f;
            // the background (the same as the Auto Upgrade panel's), over all of Rust's shop screen
            AuPic(c, ShopUi, "shop_bg.png", -ShE, -ShE, ShPW + 2 * ShE, ShPH + 2 * ShE, fade);
            // the header, as the cupboard's: logo, the shop's name and what it is; on the right, how many offers
            var npc = machine is NPCVendingMachine;
            AuPic(c, ShopUi, "logo.png", AuM, 14, 46, 46, fade);
            AuText(c, ShopUi, Clean(string.IsNullOrEmpty(machine.shopName) ? "A Shop" : machine.shopName, 32), 26, ColNeon, AuM + 58, 10, 330, 32, TextAnchor.MiddleLeft, FontMarker, fade);
            AuText(c, ShopUi, npc ? "Buy with what's in your inventory" : "A player's vending machine", 14, ColMuted, AuM + 58, 40, 330, 20, TextAnchor.MiddleLeft, FontRegular, fade);
            AuText(c, ShopUi, "FOR SALE", 12, ColMuted, ShPW - AuM - 186, 16, 186, 16, TextAnchor.MiddleRight, FontBold, fade);
            AuText(c, ShopUi, n == 1 ? "1 OFFER" : $"{n} OFFERS", 17, ColText, ShPW - AuM - 186, 32, 186, 24, TextAnchor.MiddleRight, FontBold, fade);
            AuBox(c, ShopUi, AuLine, 0, 74, ShPW, 1, fade);   // the line under the header, on top, as the cupboard's
            if (n == 0) AuText(c, ShopUi, "NOTHING FOR SALE RIGHT NOW", 13, ColMuted, 0, ShRow0 + 20, ShPW, 40, TextAnchor.MiddleCenter, FontBold, fade);
            // the rows, in a list under the header (it scrolls when there are more than 7, as Rust's does)
            var listH = ShPH - ShRow0 - AuM; var contentH = Mathf.Max(listH, n * ShRowStep - (ShRowStep - ShRowH));
            var list = new CuiElement { Parent = ShopUi, Name = ShopUi + ".List" };
            list.Components.Add(new CuiImageComponent { Color = "0 0 0 0" });
            if (n > 7)
                list.Components.Add(new CuiScrollViewComponent
                {
                    Vertical = true, Horizontal = false, MovementType = UnityEngine.UI.ScrollRect.MovementType.Clamped, Inertia = true, DecelerationRate = 0.2f, ScrollSensitivity = 24f,
                    ContentTransform = new CuiRectTransform { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = $"0 {F(-contentH * AuK)}", OffsetMax = "0 0" },
                    VerticalScrollbar = new CuiScrollbar { Size = 6f, AutoHide = true, HandleColor = Hex("#4A4458"), HighlightColor = Hex("#5C5570"), PressedColor = Hex("#6E6684"), TrackColor = Hex("#1A1621") }
                });
            list.Components.Add(AuR(0, ShRow0, ShPW, listH));
            c.Add(list);
            ShopDrawRows(player, c);
            CuiHelper.AddUi(player, c);
            if (shopTimer == null) shopTimer = timer.Every(0.5f, ShopTick);
        }

        // our card over each of Rust's rows, round its buttons (only sent if it looks different from what the player has)
        private void ShopDrawRows(BasePlayer player, CuiElementContainer into = null)
        {
            VendingMachine machine; if (!shopOpen.TryGetValue(player.userID, out machine) || machine == null || machine.IsDestroyed) return;
            var orders = machine.sellOrders?.sellOrders; if (orders == null || orders.Count == 0) return;
            Dictionary<int, int> qty; shopQty.TryGetValue(player.userID, out qty);
            UiSwap(player, ShopUi, ShopUi + ".List", ShopUi + ".Rows", (c, name) =>
            {
                for (var k = 0; k < orders.Count; k++)
                {
                    var o = orders[k]; float x = AuM, y = ShRowStep * k;   // (in the list, which starts under the header)
                    var item = ItemManager.FindItemDefinition(o.itemToSellID); var cur = ItemManager.FindItemDefinition(o.currencyID);
                    var stock = ShopStock(machine, o); var price = VendingMachine.GetTotalPriceForOrder(o); var have = ShopCurrency(player, o);
                    var most = ShopMost(player, machine, o); int q; if (qty == null || !qty.TryGetValue(k, out q)) q = 1; q = Mathf.Clamp(q, 1, Mathf.Max(1, most));
                    var total = price * q; var n0 = CultureInfo.InvariantCulture;
                    AuPic(c, name, "shop_row.png", x, y, ShCardW, ShRowH);
                    // the item, in its slot, with how many you get
                    AuPic(c, name, "shop_slot.png", x + 12, y + 12, 56, 56);
                    if (item != null)
                    {
                        AuIcon(c, name, o.itemToSellIsBP ? ItemManager.blueprintBaseDef.itemid : item.itemid, x + 18, y + 18, 44, 44, stock > 0 ? 1f : 0.4f);
                        if (o.itemToSellIsBP) AuIcon(c, name, item.itemid, x + 28, y + 28, 24, 24);
                    }
                    AuText(c, name, "x" + o.itemToSellAmount.ToString("N0", n0), 11, ColText, x + 14, y + 50, 52, 16, TextAnchor.MiddleRight);
                    // its name, how many are left, and the price (red if you can't pay it)
                    var title = item == null ? "UNKNOWN ITEM" : (item.displayName.english + (o.itemToSellIsBP ? " Blueprint" : "")).ToUpper();
                    AuText(c, name, Clean(title, 24), 15, ColText, x + 80, y + 10, 180, 20);
                    AuText(c, name, stock > 0 ? $"{stock.ToString("N0", n0)} LEFT" : "SOLD OUT", 12, stock > 0 ? ColMuted : ColBad, x + 80, y + 30, 180, 16);
                    if (cur != null) AuIcon(c, name, o.currencyIsBP ? ItemManager.blueprintBaseDef.itemid : cur.itemid, x + 80, y + 50, 20, 20);
                    AuText(c, name, "x" + total.ToString("N0", n0), 17, have >= total ? ColText : ColBad, x + 104, y + 48, 90, 24);
                    if (o.priceMultiplier > 1.001f) AuText(c, name, $"+{Mathf.RoundToInt((o.priceMultiplier - 1f) * 100)}%", 12, ColBad, x + 190, y + 48, 60, 24);   // the monument shops' mark-up
                    // how many, then BUY: the cupboard's raid protection controls
                    AuBtn(c, name, "au_sq.png", "-", 18, q > 1 ? ColText : ColMuted, q > 1 ? $"cropcircles.shop qty {k} -1" : null, x + 260, y + 26, 28, 28);
                    AuPic(c, name, "au_days.png", x + 292, y + 26, 106, 28);
                    AuText(c, name, "x" + q, 14, ColText, x + 292, y + 26, 106, 28, TextAnchor.MiddleCenter);
                    AuBtn(c, name, "au_sq.png", "+", 18, q < most ? ColText : ColMuted, q < most ? $"cropcircles.shop qty {k} 1" : null, x + 402, y + 26, 28, 28);
                    if (stock <= 0) AuBtn(c, name, "au_btn_off.png", "SOLD OUT", 13, ColBad, null, x + 434, y + 25, 104, 30);
                    else if (have < total) AuBtn(c, name, "au_btn_off.png", "NEED MORE", 13, ColBad, null, x + 434, y + 25, 104, 30);
                    else AuBtn(c, name, "au_btn.png", "BUY", 15, ColOnGreen, $"cropcircles.shop buy {k}", x + 434, y + 25, 104, 30);
                }
            }, into);
        }

        // how many times the order can be bought from what's in the machine
        private static int ShopStock(VendingMachine m, ProtoBuf.VendingMachine.SellOrder o)
        {
            if (m?.inventory == null || o.itemToSellAmount <= 0) return 0;
            var bp = ItemManager.blueprintBaseDef.itemid; var total = 0;
            foreach (var it in m.inventory.itemList)
                if (o.itemToSellIsBP ? it.info.itemid == bp && it.blueprintTarget == o.itemToSellID : it.info.itemid == o.itemToSellID) total += it.amount;
            return total / o.itemToSellAmount;
        }

        // how much of the order's currency the player has (Rust's rule: below half condition doesn't count), and the most they
        // can buy at once (stock, what they can pay for, and one at a time for things with condition, as in Rust)
        private static int ShopCurrency(BasePlayer p, ProtoBuf.VendingMachine.SellOrder o)
        {
            var bp = ItemManager.blueprintBaseDef.itemid;
            // read the containers themselves (Rust keeps changing its find-items calls between updates)
            var all = new[] { p.inventory.containerMain, p.inventory.containerBelt, p.inventory.containerWear }.Where(x => x != null).SelectMany(x => x.itemList);
            var list = o.currencyIsBP ? all.Where(x => x.info.itemid == bp && x.blueprintTarget == o.currencyID) : all.Where(x => x.info.itemid == o.currencyID);
            return list.Where(x => !x.hasCondition || (x.conditionNormalized >= 0.5f && x.maxConditionNormalized > 0.5f)).Sum(x => x.amount);
        }
        private static int ShopMost(BasePlayer p, VendingMachine m, ProtoBuf.VendingMachine.SellOrder o)
        {
            var item = ItemManager.FindItemDefinition(o.itemToSellID); var price = VendingMachine.GetTotalPriceForOrder(o);
            var most = Mathf.Min(ShopStock(m, o), price > 0 ? ShopCurrency(p, o) / price : 1000);
            if (item != null && item.condition.enabled && !o.itemToSellIsBP) most = Mathf.Min(most, 1);
            return Mathf.Max(0, most);
        }
        private readonly Dictionary<ulong, Dictionary<int, int>> shopQty = new Dictionary<ulong, Dictionary<int, int>>();

        [ConsoleCommand("cropcircles.shop")]
        private void CmdShop(ConsoleSystem.Arg arg)
        {
            var player = arg.Player(); if (player == null) return;
            VendingMachine machine; if (!shopOpen.TryGetValue(player.userID, out machine) || machine == null || machine.IsDestroyed) return;
            var orders = machine.sellOrders?.sellOrders; var i = arg.GetInt(1, -1);
            if (orders == null || i < 0 || i >= orders.Count) return;
            Dictionary<int, int> qty; if (!shopQty.TryGetValue(player.userID, out qty)) shopQty[player.userID] = qty = new Dictionary<int, int>();
            int q; if (!qty.TryGetValue(i, out q)) q = 1;
            switch (arg.GetString(0))
            {
                case "qty": qty[i] = Mathf.Clamp(q + arg.GetInt(2, 0), 1, Mathf.Max(1, ShopMost(player, machine, orders[i]))); break;
                case "buy":
                    if (machine.DoTransaction(player, i, Mathf.Max(1, q)))   // Rust's own purchase: takes the currency, gives the item
                    {
                        Effect.server.Run("assets/prefabs/deployable/vendingmachine/effects/vending-machine-purchase-human.prefab", machine.transform.position);
                        qty[i] = 1;
                    }
                    else player.ChatMessage("<color=#FF8A8A>That didn't go through</color>: the shop or your inventory changed. Try again.");
                    break;
                default: return;
            }
            ShopDrawRows(player);
        }

        private void ShopClose(BasePlayer player)
        {
            if (player == null) return;
            shopOpen.Remove(player.userID); shopQty.Remove(player.userID);
            CuiHelper.DestroyUi(player, ShopUi); UiForget(player, ShopUi);
        }
        // keeps the stock up to date while it's open (buying, or the owner restocking); closes if the shop screen went
        private void ShopTick()
        {
            foreach (var kv in shopOpen.ToList())
            {
                var p = BasePlayer.FindByID(kv.Key); var m = kv.Value;
                if (p == null || !p.IsConnected) { shopOpen.Remove(kv.Key); continue; }
                if (m == null || m.IsDestroyed || p.IsDead() || p.inventory.loot.entitySource != m) { ShopClose(p); continue; }
                ShopDrawRows(p);
            }
            if (shopOpen.Count == 0) { shopTimer?.Destroy(); shopTimer = null; }
        }

        #endregion

        #region Instant craft

        // Every blueprint's craft time is set to 0 while the plugin is loaded, so everything crafts straight away for
        // everyone (Rust still needs the right workbench and takes the same resources). The real times are put back when
        // the plugin unloads.
        private readonly Dictionary<ItemBlueprint, float> craftTimes = new Dictionary<ItemBlueprint, float>();
        private void ApplyInstantCraft()
        {
            if (!config.InstantCraft) return;
            foreach (var bp in ItemManager.bpList)
            {
                if (bp == null) continue;
                if (!craftTimes.ContainsKey(bp)) craftTimes[bp] = bp.time;
                bp.time = 0f;
            }
            Puts($"Instant craft: on for {craftTimes.Count} blueprints.");
        }
        private void RestoreCraftTimes()
        {
            foreach (var kv in craftTimes) if (kv.Key != null) kv.Key.time = kv.Value;
            craftTimes.Clear();
        }

        #endregion

        #region Redraw only what changed

        // Every redraw goes through these: a part is sent to the player only if it looks different from what they have.
        // Each part is remembered by its element name, under the "root" it's drawn inside (a PC window, the welcome panel,
        // the cupboard panel). When a root is drawn again from scratch, what's remembered inside it is forgotten.
        private class UiMemo
        {
            public readonly Dictionary<string, string> Sig = new Dictionary<string, string>(), Root = new Dictionary<string, string>();
            public readonly Dictionary<string, int> Gen = new Dictionary<string, int>();
        }
        private readonly Dictionary<ulong, UiMemo> uiMemo = new Dictionary<ulong, UiMemo>();
        private static readonly Regex UiGuid = new Regex("[0-9a-f]{32}", RegexOptions.Compiled);
        private UiMemo MemoOf(BasePlayer p) { UiMemo m; if (!uiMemo.TryGetValue(p.userID, out m)) uiMemo[p.userID] = m = new UiMemo(); return m; }
        // what a part looks like, without the random element names Oxide gives (the same drawing gives the same text)
        private static string UiSig(CuiElementContainer c) => UiGuid.Replace(CuiHelper.ToJson(c), "#").Replace(HsLiveUi + ".B", HsLiveUi + ".A");   // (High Stakes' two live layers count as one)
        // remembers how the part looks now; false if it looks the same as last time (so it needn't be sent)
        private bool UiChanged(BasePlayer p, string root, string key, string sig)
        {
            var m = MemoOf(p); string old;
            if (m.Sig.TryGetValue(key, out old) && old == sig) return false;
            m.Sig[key] = sig; m.Root[key] = root; return true;
        }
        // forget what's drawn inside root (it's being drawn again from scratch, or it's gone); self: the root's own too
        private void UiForget(BasePlayer p, string root, bool self = false)
        {
            UiMemo m; if (p == null || !uiMemo.TryGetValue(p.userID, out m)) return;
            foreach (var k in m.Root.Where(kv => kv.Value == root || (self && kv.Key == root)).Select(kv => kv.Key).ToList()) { m.Sig.Remove(k); m.Root.Remove(k); }
        }
        // a part with a fixed name: sent (old one off, new one on) only if it changed
        private bool UiSend(BasePlayer p, string root, string key, CuiElementContainer c)
        {
            if (!UiChanged(p, root, key, UiSig(c))) return false;
            CuiHelper.DestroyUi(p, key); CuiHelper.AddUi(p, c); return true;
        }
        // a part in its own full-size layer under parent: only if it changed, the new layer goes on, then the old one comes
        // off (no blink). With into, it's part of a bigger drawing that's sent whole.
        private void UiSwap(BasePlayer p, string root, string parent, string key, Action<CuiElementContainer, string> build, CuiElementContainer into = null)
        {
            var m = MemoOf(p); int g; m.Gen.TryGetValue(key, out g);
            var name = key + "~" + (g + 1);
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Parent = parent, Name = name, Components = { new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1" } } });
            build(c, name);
            if (!UiChanged(p, root, key, UiSig(c).Replace(name, key)) && into == null) return;
            m.Gen[key] = g + 1;
            if (into != null) { into.AddRange(c); return; }
            CuiHelper.AddUi(p, c); CuiHelper.DestroyUi(p, key + "~" + g);
        }

        #endregion

        #region Cupboard: Auto Upgrade and Raid Protection

        // A panel over the tool cupboard's loot screen, in the plugin's own look (solid rounded cards, green buttons):
        //   AUTO UPGRADE: the whole base goes up a grade, a few blocks at a time, paid from what's in the cupboard
        //   (ported from AutoUpgrade 0.7.4; group discounts and speeds are set in the config).
        //   RAID PROTECTION: pay SC per foundation per day; players then do a fifth of the damage to the base
        //   (config: "Raid Protection: damage players do"), so raiding it costs 5x. Decay is not changed.
        // Laid out on Rust's 1920x1080 inventory screen (which scales with the screen's height, centred), hanging from the
        // bottom-middle of the screen, so it lines up with the cupboard's slots at any screen size.
        private const string PermUpgrade = "cropcircles.upgrade";
        private const string AuBg = "CropCircles.Cupboard", AuUnder = "CropCircles.Cupboard.Under";
        private const float AuK = 720f / 1080f;
        private const float AuPX = 1247, AuPY = 108, AuPW = 574, AuPH = 816;   // the panel (it covers Rust's LOOT heading)
        private const float AuSX = 1258, AuSY = 547, AuS = 87, AuSG = 6;       // Rust's cupboard slots: 6 x 4, 87 wide, 6 apart
        private const float AuM = 10, AuGap = 6, AuCW = 134, AuCH = 170, AuCY = 84, AuRowY = 260, AuProtY = 306;
        private const string AuPanel = "#14111A", AuLine = "#35303D", AuChip = "#2A2433";
        private const int AuToolSlot = 24;   // the cupboard's toolbox row (slots 24+) sits under the panel

        private static readonly BuildingGrade.Enum[] AuTargets = { BuildingGrade.Enum.Wood, BuildingGrade.Enum.Stone, BuildingGrade.Enum.Metal, BuildingGrade.Enum.TopTier };
        private static readonly string[] AuGradeLabel = { "WOOD", "STONE", "METAL", "HQM" };
        private static readonly string[] AuGradeRes = { "wood", "stones", "metal.fragments", "metal.refined" };

        private readonly Dictionary<ulong, BuildingPrivlidge> auViewing = new Dictionary<ulong, BuildingPrivlidge>();
        private readonly Dictionary<ulong, int> auDays = new Dictionary<ulong, int>();          // days picked on the raid protection card
        private readonly Dictionary<ulong, string> auMsg = new Dictionary<ulong, string>();     // by cupboard: "Out of wood"...
        private readonly Dictionary<ulong, long> auSig = new Dictionary<ulong, long>();
        private readonly HashSet<ulong> auDirty = new HashSet<ulong>();
        private readonly Dictionary<ulong, float> rpWarned = new Dictionary<ulong, float>();
        private Dictionary<ulong, DateTime> raidProt = new Dictionary<ulong, DateTime>();       // by cupboard: protected until (UTC)
        private Timer auWatch;

        private static ulong AuId(BaseEntity e) => e != null && e.net != null ? e.net.ID.Value : 0;
        private bool AuCanUse(BasePlayer p) => !config.AuNeedPermission || p.IsAdmin || permission.UserHasPermission(p.UserIDString, PermUpgrade);
        private void AuSay(BasePlayer p, string title, string msg) { if (p != null && p.IsConnected) p.ChatMessage($"<color=#9BE33A>{title}</color> {msg}"); }

        private void AuInit()
        {
            permission.RegisterPermission(PermUpgrade, this);
            if (config.AuSpeeds == null) config.AuSpeeds = new Dictionary<string, int>();
            if (config.AuDiscounts == null) config.AuDiscounts = new Dictionary<string, int>();
            raidProt = Interface.Oxide.DataFileSystem.ReadObject<Dictionary<ulong, DateTime>>(Name + "_RaidProtection") ?? new Dictionary<ulong, DateTime>();
        }
        private void AuStart()
        {
            auWatch = timer.Every(0.5f, AuWatchTick);
            var now = DateTime.UtcNow;   // drop protection that ran out, or whose cupboard is gone
            foreach (var id in raidProt.Keys.ToList())
                if (raidProt[id] <= now || !(BaseNetworkable.serverEntities.Find(new NetworkableId(id)) is BuildingPrivlidge)) raidProt.Remove(id);
            SaveProt();
        }
        private void AuUnload()
        {
            foreach (var j in auJobs.Values.ToList()) j.T?.Destroy();
            foreach (var j in wpJobs.Values.ToList()) j.T?.Destroy();
            SaveProt();
            foreach (var p in BasePlayer.activePlayerList) AuHide(p);
        }
        private void SaveProt() => Interface.Oxide.DataFileSystem.WriteObject(Name + "_RaidProtection", raidProt);

        // ---------------- costs (Rust's own numbers for each block) ----------------

        private const System.Reflection.BindingFlags AuFlags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        private static object AuGet(object o, string name)
        {
            if (o == null) return null; var t = o.GetType();
            var fi = t.GetField(name, AuFlags); if (fi != null) return fi.GetValue(o);
            var pi = t.GetProperty(name, AuFlags); return pi != null ? pi.GetValue(o, null) : null;
        }
        private readonly Dictionary<long, List<KeyValuePair<int, int>>> auCost = new Dictionary<long, List<KeyValuePair<int, int>>>();
        private List<KeyValuePair<int, int>> AuCost(BuildingBlock b, BuildingGrade.Enum g)
        {
            var key = (long)b.prefabID * 16 + (int)g;
            List<KeyValuePair<int, int>> res; if (auCost.TryGetValue(key, out res)) return res;
            res = new List<KeyValuePair<int, int>>();
            try
            {
                object cg = null;
                var gm = typeof(BuildingBlock).GetMethod("GetGrade", AuFlags, null, new[] { typeof(BuildingGrade.Enum), typeof(ulong) }, null);
                if (gm != null) cg = gm.Invoke(b, new object[] { g, 0UL });
                if (cg == null)
                {
                    var grades = AuGet(b.blockDefinition, "grades") as Array;
                    if (grades != null) foreach (var x in grades) { var gb = AuGet(x, "gradeBase"); if (gb != null && (BuildingGrade.Enum)AuGet(gb, "type") == g && Convert.ToUInt64(AuGet(gb, "skin") ?? 0UL) == 0) { cg = x; break; } }
                }
                IEnumerable<ItemAmount> list = null;
                if (cg != null)
                {
                    var cm = cg.GetType().GetMethods(AuFlags).FirstOrDefault(m => m.Name == "CostToBuild");
                    if (cm != null) list = cm.Invoke(cg, cm.GetParameters().Length == 1 ? new object[] { BuildingGrade.Enum.None } : new object[0]) as IEnumerable<ItemAmount>;
                    if (list == null) list = AuGet(cg, "costToBuild") as IEnumerable<ItemAmount>;
                }
                if (list != null) foreach (var a in list) if (a.itemDef != null) res.Add(new KeyValuePair<int, int>(a.itemDef.itemid, Mathf.CeilToInt(a.amount)));
            }
            catch (Exception ex) { PrintWarning("Reading a block's upgrade cost: " + ex.Message); }
            auCost[key] = res; return res;
        }
        private static int AuHas(BuildingPrivlidge tc, int itemId) => tc == null || tc.inventory == null ? 0 : tc.inventory.itemList.Where(i => i.info.itemid == itemId).Sum(i => i.amount);
        private static bool AuCanGo(BuildingBlock b, BuildingGrade.Enum g) => b != null && !b.IsDestroyed && b.grade < g;
        private static List<BuildingBlock> AuBlocks(BuildingPrivlidge tc) { var bld = tc?.GetBuilding(); return bld == null ? new List<BuildingBlock>() : bld.buildingBlocks.Where(b => b != null && !b.IsDestroyed).ToList(); }
        private static int AuPay(int amount, int disc) => disc >= 100 ? 0 : Mathf.CeilToInt(amount * (100 - disc) / 100f);
        private class AuNeed { public int Blocks; public Dictionary<int, int> Items = new Dictionary<int, int>(); }
        private AuNeed AuNeeded(BuildingGrade.Enum g, List<BuildingBlock> all, int disc)
        {
            var n = new AuNeed(); var raw = new Dictionary<int, int>();
            foreach (var b in all) if (AuCanGo(b, g)) { n.Blocks++; foreach (var c in AuCost(b, g)) { int v; raw.TryGetValue(c.Key, out v); raw[c.Key] = v + c.Value; } }
            foreach (var kv in raw) { var v = AuPay(kv.Value, disc); if (v > 0) n.Items[kv.Key] = v; }
            return n;
        }
        // the player's discount and speed: the best of their permission groups' (groups not listed use the defaults)
        private int AuDiscount(BasePlayer p)
        {
            var best = 0; int d;
            foreach (var g in permission.GetUserGroups(p.UserIDString)) if (config.AuDiscounts.TryGetValue(g, out d)) best = Math.Max(best, d);
            return Mathf.Clamp(best, 0, 100);
        }
        private int AuSpeedOf(BasePlayer p)
        {
            var best = Mathf.Clamp(config.AuSpeed, 1, 100); int s;
            foreach (var g in permission.GetUserGroups(p.UserIDString)) if (config.AuSpeeds.TryGetValue(g, out s)) best = Math.Max(best, Mathf.Clamp(s, 1, 100));
            return best;
        }

        // ---------------- upgrading, a few blocks each step ----------------

        private class AuJob { public int Disc, Per, Done, Total, Skipped; public BuildingPrivlidge Tc; public BuildingGrade.Enum Grade; public ulong By; public Queue<BuildingBlock> Todo; public Timer T; }
        private readonly Dictionary<ulong, AuJob> auJobs = new Dictionary<ulong, AuJob>();   // by cupboard
        private void AuStartJob(BasePlayer p, BuildingPrivlidge tc, int gi)
        {
            if (auJobs.ContainsKey(AuId(tc)) || wpJobs.ContainsKey(AuId(tc))) return;
            var g = AuTargets[gi]; var all = AuBlocks(tc); var centre = tc.transform.position;
            var list = all.Where(b => AuCanGo(b, g)).OrderBy(b => (b.transform.position - centre).sqrMagnitude).ToList();   // nearest the cupboard first
            if (list.Count == 0) return;
            var disc = AuDiscount(p); var need = AuNeeded(g, all, disc);
            if (need.Items.Any(kv => AuHas(tc, kv.Key) < kv.Value)) return;   // the card shows NOT ENOUGH
            var rate = AuSpeedOf(p);   // up to 10 a second: one block at a time; faster: a few every tenth of a second
            var job = new AuJob { Per = rate >= 10 ? Mathf.CeilToInt(rate / 10f) : 1, Disc = disc, Tc = tc, Grade = g, By = p.userID, Todo = new Queue<BuildingBlock>(list), Total = list.Count };
            auJobs[AuId(tc)] = job;
            AuSay(p, config.AuTitle, $"Upgrading {list.Count} blocks to {AuGradeLabel[gi]}.");
            job.T = timer.Every(rate >= 10 ? 0.1f : 1f / rate, () => AuStep(job));
            AuRefresh(tc);
        }
        private void AuStep(AuJob job)
        {
            var tc = job.Tc;
            if (tc == null || tc.IsDestroyed) { AuEndJob(job, null); return; }
            var by = BasePlayer.FindByID(job.By) ?? BasePlayer.FindSleeping(job.By);
            for (var k = 0; k < job.Per && job.Todo.Count > 0; k++)
            {
                var b = job.Todo.Peek();
                if (!AuCanGo(b, job.Grade)) { job.Todo.Dequeue(); job.Total = Math.Max(job.Done, job.Total - 1); continue; }
                if (b.SecondsSinceAttacked < config.AuAttackedSeconds || b.IsUpgradeBlocked()) { job.Todo.Dequeue(); job.Skipped++; continue; }
                if (Interface.CallHook("OnStructureUpgrade", b, by, job.Grade, 0UL) != null) { job.Todo.Dequeue(); job.Skipped++; continue; }   // other plugins can say no
                var cost = AuCost(b, job.Grade).Select(c => new KeyValuePair<int, int>(c.Key, AuPay(c.Value, job.Disc))).Where(c => c.Value > 0).ToList();
                var shortOf = cost.FirstOrDefault(c => AuHas(tc, c.Key) < c.Value);
                if (shortOf.Value > 0) { AuEndJob(job, ItemManager.FindItemDefinition(shortOf.Key)?.displayName.english ?? "resources"); return; }
                foreach (var c in cost) tc.inventory.Take(null, c.Key, c.Value);
                job.Todo.Dequeue();
                b.ChangeGradeAndSkin(job.Grade, 0, true, true);   // Rust's own upgrade: health, upkeep, the sound and effect
                job.Done++;
            }
            if (job.Todo.Count == 0) { AuEndJob(job, null); return; }
            AuRefresh(tc);
        }
        private void AuEndJob(AuJob job, string outOf)
        {
            job.T?.Destroy(); auJobs.Remove(AuId(job.Tc));
            var p = BasePlayer.FindByID(job.By); var gl = AuGradeLabel[Array.IndexOf(AuTargets, job.Grade)];
            if (outOf != null) AuSay(p, config.AuTitle, $"Stopped: the cupboard ran out of {outOf.ToLower()}. {job.Done} blocks were upgraded.");
            else if (job.Todo.Count == 0) AuSay(p, config.AuTitle, $"Finished: {job.Done} blocks upgraded to {gl}.");
            else AuSay(p, config.AuTitle, $"Stopped: {job.Done} blocks were upgraded.");
            if (job.Skipped > 0) AuSay(p, config.AuTitle, $"{job.Skipped} blocks were skipped (recently damaged or something in the way).");
            if (job.Tc != null && !job.Tc.IsDestroyed) { if (outOf != null) auMsg[AuId(job.Tc)] = "Out of " + outOf.ToLower() + ": put more in, then UPGRADE again"; AuRefresh(job.Tc); }
        }

        // ---------------- wallpaper: the whole base at once ----------------

        // Rust's own wallpaper (the Wallpaper Tool's), put on the base's surfaces with one Workshop wallpaper skin, where the
        // player picks: INSIDE WALLS, OUTSIDE WALLS, FLOORS (foundations, and floor tiles with more base above), CEILINGS (under
        // floor tiles with nothing above them, and roofs): a floor tile holds a floor or a ceiling, not both.
        // A wall face is inside when there's part of the same building above it (a floor or roof over it). Twig isn't
        // papered. Rust takes wallpaper off a face that's outside on its next check; with "keep wallpaper on outside walls"
        // that check is skipped (a patch of Rust's BuildingBlock.CheckWallpaper through Harmony, which Oxide and Carbon have).
        // Rust's wallpaper calls are found by name, so a Rust update that renames them shows UNAVAILABLE instead of breaking.
        private readonly Dictionary<ulong, int> auTab = new Dictionary<ulong, int>();
        private int AuTabOf(BasePlayer p) { int t; return config.WpEnabled && auTab.TryGetValue(p.userID, out t) ? t : 0; }
        // Rust's wallpaper calls, looked for on BuildingBlock and the classes it comes from, by name and loosely by shape
        // (Rust has changed them before): SetWallpaper takes the wallpaper's ID first; any other values are filled in
        // by type (an int is the side, a bool is false). cropcircles.wpinfo lists what this Rust version has.
        private const System.Reflection.BindingFlags WpFlags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly;
        private static IEnumerable<Type> WpTypes() { for (var t = typeof(BuildingBlock); t != null && t != typeof(object); t = t.BaseType) yield return t; }
        private static System.Reflection.MethodInfo WpFind(string name, Func<System.Reflection.ParameterInfo[], bool> fits) =>
            WpTypes().SelectMany(t => t.GetMethods(WpFlags)).Where(m => m.Name == name && fits(m.GetParameters())).OrderBy(m => m.GetParameters().Length).FirstOrDefault();
        private static readonly System.Reflection.MethodInfo WpSetM = WpFind("SetWallpaper", ps => ps.Length >= 1 && ps[0].ParameterType == typeof(ulong));
        private static readonly System.Reflection.MethodInfo WpRemoveM = WpFind("RemoveWallpaper", ps => ps.All(q => q.ParameterType == typeof(int) || q.ParameterType == typeof(bool)));
        // what's on each side now: Rust's wallpaperID / wallpaperID2 are properties (not fields) in this version
        private static readonly System.Reflection.PropertyInfo[] WpIdF = { WpProp("wallpaperID"), WpProp("wallpaperID2") };
        private static System.Reflection.PropertyInfo WpProp(string n) => WpTypes().Select(t => t.GetProperty(n, WpFlags)).FirstOrDefault(q => q != null);
        private static System.Reflection.FieldInfo WpField(string n) => WpTypes().Select(t => t.GetField(n, WpFlags)).FirstOrDefault(f => f != null);
        private static object[] WpArgs(System.Reflection.MethodInfo m, ulong? id, int side)
        {
            var ps = m.GetParameters(); var a = new object[ps.Length]; var k = 0;
            if (id.HasValue) a[k++] = id.Value;
            var sideUsed = false;
            for (; k < ps.Length; k++)
            {
                var t = ps[k].ParameterType;
                if (t == typeof(int) && !sideUsed) { a[k] = side; sideUsed = true; }
                else if (ps[k].HasDefaultValue) a[k] = ps[k].DefaultValue;
                else a[k] = t.IsValueType ? Activator.CreateInstance(t) : null;
            }
            return a;
        }
        private static bool wpInternal;   // our own calls: the wallpaper tool hook leaves them alone
        private static void WpSetOn(BuildingBlock b, ulong id, int side) { wpInternal = true; try { WpSetM.Invoke(b, WpArgs(WpSetM, id, side)); } finally { wpInternal = false; } }
        private static void WpRemoveOn(BuildingBlock b, int side) => WpRemoveM.Invoke(b, WpArgs(WpRemoveM, null, side));
        private static string WpSig(System.Reflection.MethodInfo m) => m == null ? "not found" : m.DeclaringType.Name + "." + m.Name + "(" + string.Join(", ", m.GetParameters().Select(q => q.ParameterType.Name + " " + q.Name)) + ")";
        private string WpInfo()
        {
            var lines = new List<string> { "SetWallpaper: " + WpSig(WpSetM), "RemoveWallpaper: " + WpSig(WpRemoveM),
                "fields: " + string.Join(", ", WpIdF.Select(f => f == null ? "-" : f.Name)) };
            foreach (var t in WpTypes())
            {
                foreach (var m in t.GetMethods(WpFlags).Where(m => m.Name.IndexOf("allpaper", StringComparison.OrdinalIgnoreCase) >= 0)) lines.Add("  method " + WpSig(m));
                foreach (var f in t.GetFields(WpFlags).Where(f => f.Name.IndexOf("allpaper", StringComparison.OrdinalIgnoreCase) >= 0)) lines.Add("  field " + t.Name + "." + f.Name + " : " + f.FieldType.Name);
            }
            return string.Join("\n", lines);
        }
        [ConsoleCommand("cropcircles.wpinfo")]
        private void CcWpInfo(ConsoleSystem.Arg arg)
        {
            if (arg.Connection != null && !IsAdmin(arg.Player())) return;
            var info = WpInfo(); Interface.Oxide.DataFileSystem.WriteObject(Name + "_WallpaperInfo", info.Split('\n'));
            arg.ReplyWith("Wallpaper (Rust's own calls):\n" + info + $"\n(saved in oxide/data/{Name}_WallpaperInfo.json)");
        }
        // for admins, to find out how Rust does it: look at a wall, floor, foundation or ceiling and type
        //   /wplook              what's on each of its two sides (its wallpaper IDs)
        //   /wpset <id> <side>   put that Workshop wallpaper on that side (0 or 1) of it, straight away
        //   /wpset 0 <side>      take it off that side
        private BuildingBlock WpLookAt(BasePlayer p)
        {
            RaycastHit hit;
            if (!Physics.Raycast(p.eyes.HeadRay(), out hit, 6f, LayerMask.GetMask("Construction"))) return null;
            return hit.GetEntity() as BuildingBlock;
        }
        [ChatCommand("wplook")]
        private void ChatWpLook(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            var b = WpLookAt(player); if (b == null) { player.ChatMessage("Look at a building block (within 6 m)."); return; }
            player.ChatMessage($"{b.ShortPrefabName} ({b.grade}): side 0 = {WpOn(b, 0)?.ToString() ?? "?"}, side 1 = {WpOn(b, 1)?.ToString() ?? "?"}");
            // the rest of what Rust keeps per side, to compare a wallpaper we set with one put up by Rust's own tool
            var extra = new List<string>();
            foreach (var f in new[] { "wallpaperRotation", "wallpaperRotation2", "wallpaperHealth", "wallpaperHealth2" })
            {
                var fi = WpTypes().Select(t => t.GetField(f, WpFlags)).FirstOrDefault(x => x != null);
                if (fi != null) extra.Add(f + " = " + fi.GetValue(b));
            }
            if (extra.Count > 0) player.ChatMessage(string.Join(", ", extra));
        }

        // for admins: a wallpaper item that already carries a skin, to put up with Rust's own wallpaper tool and then
        // /wplook, so we can see exactly what Rust stores for it
        //   /wpgive <wall|floor|ceiling> <skin id> [amount]
        [ChatCommand("wpgive")]
        private void ChatWpGive(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            ulong skin; int amount = 5;
            if (args.Length < 2 || !ulong.TryParse(args[1], out skin)) { player.ChatMessage("Use: /wpgive <wall|floor|ceiling> <skin id> [amount]"); return; }
            if (args.Length > 2) int.TryParse(args[2], out amount);
            amount = Mathf.Clamp(amount, 1, 50);
            var kind = args[0].ToLower();
            var papers = ItemManager.itemList.Where(d => d.shortname.StartsWith("wallpaper")).ToList();
            ItemDefinition def = null;
            if (kind.StartsWith("ceil")) def = papers.FirstOrDefault(d => d.shortname.Contains("ceiling"));
            else if (kind.StartsWith("floor")) def = papers.FirstOrDefault(d => d.shortname.Contains("floor"));
            else if (kind.StartsWith("wall")) def = papers.FirstOrDefault(d => !d.shortname.Contains("ceiling") && !d.shortname.Contains("floor") && !d.shortname.Contains("tool") && !d.shortname.Contains("planner"));
            if (def == null) { player.ChatMessage("No such wallpaper item. Rust's wallpaper items: " + string.Join(", ", papers.Select(d => d.shortname))); return; }
            var item = ItemManager.Create(def, amount, skin);
            if (item == null) { player.ChatMessage("Rust couldn't make " + def.shortname + "."); return; }
            player.GiveItem(item);
            var tool = papers.FirstOrDefault(d => d.shortname.Contains("tool") || d.shortname.Contains("planner"));
            if (tool != null && player.inventory.FindItemByItemID(tool.itemid) == null) { var t = ItemManager.Create(tool, 1, 0); if (t != null) player.GiveItem(t); }
            player.ChatMessage($"Gave {amount} x {def.shortname} with skin {skin}" + (tool != null ? $" (and a {tool.shortname} if you had none)" : "") + ". Put one up with the wallpaper tool, then /wplook at it.");
        }
        [ChatCommand("wpset")]
        private void ChatWpSet(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            ulong id; int side;
            if (args.Length < 2 || !ulong.TryParse(args[0], out id) || !int.TryParse(args[1], out side) || side < 0 || side > 1) { player.ChatMessage("Use: /wpset <workshop id> <0 or 1>   (0 as the id takes it off)"); return; }
            var b = WpLookAt(player); if (b == null) { player.ChatMessage("Look at a building block (within 6 m)."); return; }
            if (!WpWorks()) { player.ChatMessage("Rust's SetWallpaper wasn't found (see /wpinfo)."); return; }
            try { if (id == 0) WpRemoveOn(b, side); else WpSetOn(b, id, side); }
            catch (Exception ex) { player.ChatMessage("Rust said no: " + (ex.InnerException ?? ex).Message); return; }
            player.ChatMessage($"{b.ShortPrefabName}: side {side} set to {id}. Now side 0 = {WpOn(b, 0)?.ToString() ?? "?"}, side 1 = {WpOn(b, 1)?.ToString() ?? "?"}");
        }

        // for admins: change a base skin's Workshop IDs without editing the config file
        //   /wpid                               lists the skins with their wall, floor and ceiling IDs
        //   /wpid <skin number> <wall|floor|ceiling> <id>    sets one (0 = use the wall one)
        [ChatCommand("wpid")]
        private void ChatWpId(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            var skins = config.WpSkins ?? new List<WpSkin>();
            if (args.Length < 3)
            {
                for (var i = 0; i < skins.Count; i++) if (skins[i] != null)
                    player.ChatMessage($"{i + 1}. {skins[i].Name}: wall {skins[i].Id}, floor {skins[i].FloorId}, ceiling {skins[i].CeilingId}");
                player.ChatMessage("Use: /wpid <skin number> <wall|floor|ceiling> <workshop id>");
                return;
            }
            int n; ulong id;
            if (!int.TryParse(args[0], out n) || n < 1 || n > skins.Count || skins[n - 1] == null || !ulong.TryParse(args[2], out id)) { player.ChatMessage("Use: /wpid <skin number> <wall|floor|ceiling> <workshop id>"); return; }
            var sk = skins[n - 1];
            switch (args[1].ToLower())
            {
                case "wall": sk.Id = id; break;
                case "floor": sk.FloorId = id; break;
                case "ceiling": sk.CeilingId = id; break;
                default: player.ChatMessage("The second word is wall, floor or ceiling."); return;
            }
            SaveConfig();
            player.ChatMessage($"{sk.Name}: wall {sk.Id}, floor {sk.FloorId}, ceiling {sk.CeilingId} (saved). Re-paper with it to use the new one.");
        }

        // the same in chat, for admins: /wpinfo (also written to the server console, to copy from there)
        [ChatCommand("wpinfo")]
        private void ChatWpInfo(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            var info = WpInfo(); Puts("Wallpaper (Rust's own calls):\n" + info);
            Interface.Oxide.DataFileSystem.WriteObject(Name + "_WallpaperInfo", info.Split('\n'));   // to send as a file
            var lines = info.Split('\n');
            foreach (var line in lines.Take(3)) player.ChatMessage(line);
            player.ChatMessage($"<color=#A99FB8>The whole list ({lines.Length} lines) is saved in oxide/data/{Name}_WallpaperInfo.json, to send as a file.</color>");
        }
        private bool wpWarned;
        private bool WpWorks()
        {
            if (WpSetM != null) return true;
            if (!wpWarned) { wpWarned = true; PrintWarning("Wallpaper: Rust's SetWallpaper wasn't found, so BASE SKINS can't paper anything. What this Rust version has:\n" + WpInfo()); }
            return false;
        }
        private static ulong? WpOn(BuildingBlock b, int side)
        {
            var f = side >= 0 && side < WpIdF.Length ? WpIdF[side] : null;
            try { return f == null ? (ulong?)null : Convert.ToUInt64(f.GetValue(b, null)); } catch { return null; }
        }

        // keeping outside wallpaper: Rust's CheckWallpaper is skipped while this plugin is loaded (patched by reflection, so
        // nothing has to be referenced at compile time; if Harmony isn't there, outside wallpaper just doesn't last)
        private object wpHarmony; private static bool wpKeepOutside;
        private static bool WpSkipCheck() => !wpKeepOutside;
        private void WpPatch()
        {
            wpKeepOutside = config.WpKeepOutside; wtSelf = this;
            var keep = config.WpEnabled && config.WpKeepOutside; var tool = config.WtEnabled;
            if (!keep && !tool) return;
            var hType = AppDomain.CurrentDomain.GetAssemblies().Select(a => { try { return a.GetType("HarmonyLib.Harmony"); } catch { return null; } }).FirstOrDefault(t => t != null);
            if (hType == null) { PrintWarning("Wallpaper: Harmony isn't loaded, so outside wallpaper won't last and the Wallpaper Tool can't put up base skins."); return; }
            try { wpHarmony = Activator.CreateInstance(hType, new object[] { "cropcircles.wallpaper" }); }
            catch (Exception ex) { wpHarmony = null; PrintWarning("Wallpaper: Harmony didn't start: " + (ex.InnerException ?? ex).Message); return; }
            var hmType = hType.Assembly.GetType("HarmonyLib.HarmonyMethod");
            var patch = hType.GetMethods().First(m => m.Name == "Patch" && m.GetParameters().Length >= 2);
            Action<System.Reflection.MethodBase, string, string> add = (target, method, what) =>
            {
                try
                {
                    if (target == null) { PrintWarning("Wallpaper: " + what + " (Rust's method wasn't found)."); return; }
                    var prefix = Activator.CreateInstance(hmType, new object[] { typeof(CropCircles).GetMethod(method, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic) });
                    var args = new object[patch.GetParameters().Length]; args[0] = target; args[1] = prefix;
                    patch.Invoke(wpHarmony, args);
                }
                catch (Exception ex) { PrintWarning("Wallpaper: " + what + ": " + (ex.InnerException ?? ex).Message); }
            };
            if (keep) add(typeof(BuildingBlock).GetMethods(AuFlags).FirstOrDefault(m => m.Name == "CheckWallpaper"), nameof(WpSkipCheck), "outside wallpaper can't be kept; Rust will take it off outside faces");
            if (tool)
            {
                var sets = typeof(BuildingBlock).GetMethods(AuFlags).Where(m => m.Name == "SetWallpaper" && m.GetParameters().Length > 0 && m.GetParameters()[0].ParameterType == typeof(ulong) && !m.IsAbstract).ToList();
                if (sets.Count == 0) add(null, nameof(WtSetPrefix), "the Wallpaper Tool can't put up base skins");
                foreach (var m in sets) add(m, nameof(WtSetPrefix), "the Wallpaper Tool can't put up base skins");
                Puts($"Wallpaper Tool: watching {sets.Count} SetWallpaper method(s): " + string.Join("; ", sets.Select(m => m.DeclaringType.Name + "(" + string.Join(", ", m.GetParameters().Select(x => x.ParameterType.Name)) + ")")));
            }
        }
        private void WpUnpatch()
        {
            wpKeepOutside = false; wtSelf = null;
            try { wpHarmony?.GetType().GetMethods().FirstOrDefault(m => m.Name == "UnpatchAll" && m.GetParameters().Length == 1)?.Invoke(wpHarmony, new object[] { "cropcircles.wallpaper" }); } catch { }
            wpHarmony = null;
        }

        // the places: 1 inside walls, 2 outside walls, 4 floors, 8 ceilings
        private static readonly string[] WpPlaceName = { "INSIDE WALLS", "OUTSIDE WALLS", "FLOORS", "CEILINGS" };
        private struct WpFace { public BuildingBlock B; public int Side, Place; }
        private static bool WpIsWall(string n) => n == "wall" || n == "wall.doorway" || n == "wall.window" || n == "wall.half" || n == "wall.low";
        private static readonly int WpMask = LayerMask.GetMask("Construction");
        // is the space on this side of the wall under a part of the same building?
        private static bool WpCovered(BuildingBlock b, Vector3 dir)
        {
            var from = b.transform.position + dir * 0.6f + Vector3.up * 1.2f;
            RaycastHit hit;
            if (!Physics.Raycast(from, Vector3.up, out hit, 40f, WpMask)) return false;
            var e = hit.GetEntity() as BuildingBlock;
            return e != null && e.buildingID == b.buildingID;
        }
        // is there more of the same building over this floor tile (a roof or another floor within a storey or so)?
        private static bool WpRoomAbove(BuildingBlock b)
        {
            RaycastHit hit;
            if (!Physics.Raycast(b.transform.position + Vector3.up * 0.3f, Vector3.up, out hit, 4.5f, WpMask)) return false;
            var e = hit.GetEntity() as BuildingBlock;
            return e != null && e.buildingID == b.buildingID;
        }
        private static bool WpIsFloor(BuildingBlock b) => b != null && (b.ShortPrefabName == "floor" || b.ShortPrefabName == "floor.triangle");
        // a floor tile's other slot: ceilings used to go on side 1, where Rust only ever shows its plain ceiling tiles
        private static bool WpStray(WpFace f) { if (!WpIsFloor(f.B)) return false; var o = WpOn(f.B, 1 - f.Side); return o != null && o.Value != 0; }
        private List<WpFace> WpFaces(List<BuildingBlock> all, int places)
        {
            var list = new List<WpFace>();
            int fs = Mathf.Clamp(config.WpFloorSide, 0, 1), cs = Mathf.Clamp(config.WpCeilingSide, 0, 1), us = Mathf.Clamp(config.WpFoundationSide, 0, 1);
            foreach (var b in all)
            {
                if (b == null || b.IsDestroyed || b.grade == BuildingGrade.Enum.Twigs) continue;
                var n = b.ShortPrefabName;
                if (WpIsWall(n) && (places & 3) != 0)
                {
                    for (var side = 0; side < 2; side++)
                    {   // side 0 faces the wall's front, side 1 its back (swapped by the config if that's the wrong way round)
                        var front = (side == 0) != config.WpSwapSides;
                        var inside = WpCovered(b, front ? b.transform.forward : -b.transform.forward);
                        var place = inside ? 1 : 2;
                        if ((places & place) != 0) list.Add(new WpFace { B = b, Side = side, Place = place });
                    }
                }
                else if (n == "roof" || n == "roof.triangle")
                {   // Rust lets roofs take wallpaper too: their underside is a ceiling
                    if ((places & 8) != 0) list.Add(new WpFace { B = b, Side = cs, Place = 8 });
                }
                else if (n == "foundation" || n == "foundation.triangle")
                {
                    if ((places & 4) != 0) list.Add(new WpFace { B = b, Side = us, Place = 4 });   // a foundation has only its top
                }
                else if (n == "floor" || n == "floor.triangle")
                {   // a floor tile has one wallpaper slot: a floor skin shows on top, a ceiling skin underneath, never both.
                    // So a tile with more of the base above it is a floor (people walk on it); one with nothing above it
                    // (the top of the base) is the ceiling of the room below.
                    var place = WpRoomAbove(b) ? 4 : 8;
                    if ((places & place) != 0) list.Add(new WpFace { B = b, Side = place == 4 ? fs : cs, Place = place });
                }
            }
            return list;
        }
        // the Workshop ID a skin puts on a place: floors and ceilings use their own upload if the skin has one
        private static ulong WpIdFor(WpSkin sk, int place)
        {
            if (sk == null) return 0;
            var own = place == 4 ? sk.FloorId : place == 8 ? sk.CeilingId : sk.Id;
            return own != 0 ? own : sk.Id != 0 ? sk.Id : sk.FloorId != 0 ? sk.FloorId : sk.CeilingId;
        }
        private static bool WpHasId(WpSkin sk) => sk != null && (sk.Id != 0 || sk.FloorId != 0 || sk.CeilingId != 0);
        // the faces that would change: skin null = take the wallpaper off
        private List<WpFace> WpTodo(List<BuildingBlock> all, int places, WpSkin sk)
        {
            return WpFaces(all, places).Where(f => { var on = WpOn(f.B, f.Side); var id = WpIdFor(sk, f.Place); return WpStray(f) || (sk == null ? on == null || on.Value != 0 : on == null || on.Value != id); }).ToList();
        }
        private int ClothId => ItemManager.FindItemDefinition("cloth")?.itemid ?? 0;
        private WpSkin WpSkinAt(int i) => config.WpSkins != null && i >= 0 && i < config.WpSkins.Count ? config.WpSkins[i] : null;

        private class WpJob { public BuildingPrivlidge Tc; public ulong By; public WpSkin Skin; public int Disc, Done, Total; public Queue<WpFace> Todo; public Timer T; }
        private readonly Dictionary<ulong, WpJob> wpJobs = new Dictionary<ulong, WpJob>();   // by cupboard
        private void WpStartJob(BasePlayer p, BuildingPrivlidge tc)
        {
            if (!WpWorks() || auJobs.ContainsKey(AuId(tc)) || wpJobs.ContainsKey(AuId(tc))) return;
            var pick = SkPickOf(p); var places = SkPlacesOf(p); if (places == 0) return;
            WpSkin skin = null;
            if (pick >= 0) { skin = WpSkinAt(pick); if (!WpHasId(skin)) return; }
            else if (WpRemoveM == null) return;
            var all = AuBlocks(tc); var centre = tc.transform.position;
            var todo = WpTodo(all, places, skin).OrderBy(f => (f.B.transform.position - centre).sqrMagnitude).ToList();
            if (todo.Count == 0) return;
            var disc = AuDiscount(p);
            if (skin != null && AuHas(tc, ClothId) < AuPay(todo.Count * Math.Max(0, config.WpCloth), disc)) return;   // the panel shows NOT ENOUGH
            var job = new WpJob { Tc = tc, By = p.userID, Skin = skin, Disc = disc, Todo = new Queue<WpFace>(todo), Total = todo.Count };
            wpJobs[AuId(tc)] = job;
            AuSay(p, config.WpTitle, skin == null ? $"Taking the wallpaper off {todo.Count} surfaces." : $"Papering {todo.Count} surfaces with {WpSkinAt(pick).Name}.");
            job.T = timer.Every(0.1f, () => WpStep(job));
            AuRefresh(tc);
        }
        private void WpStep(WpJob job)
        {
            var tc = job.Tc; if (tc == null || tc.IsDestroyed) { WpEndJob(job, null); return; }
            var cloth = ClothId;
            for (var k = 0; k < 20 && job.Todo.Count > 0; k++)
            {
                var f = job.Todo.Dequeue();
                if (f.B == null || f.B.IsDestroyed) { job.Total = Math.Max(job.Done, job.Total - 1); continue; }
                try
                {
                    if (WpStray(f) && WpRemoveM != null) WpRemoveOn(f.B, 1 - f.Side);   // clear the old ceiling from the floor's other slot
                    if (job.Skin == null) WpRemoveOn(f.B, f.Side);
                    else
                    {   // cloth is paid by the surface, rounded up, so a discount never makes a surface free unless it's 100%
                        var cost = AuPay(Math.Max(0, config.WpCloth), job.Disc);
                        if (cost > 0 && AuHas(tc, cloth) < cost) { WpEndJob(job, "cloth"); return; }
                        if (cost > 0) tc.inventory.Take(null, cloth, cost);
                        WpSetOn(f.B, WpIdFor(job.Skin, f.Place), f.Side);
                    }
                    job.Done++;
                }
                catch (Exception ex) { PrintWarning("Wallpaper: " + (ex.InnerException ?? ex).Message); WpEndJob(job, null); return; }
            }
            if (job.Todo.Count == 0) { WpEndJob(job, null); return; }
            AuRefresh(tc);
        }
        private void WpEndJob(WpJob job, string outOf)
        {
            job.T?.Destroy(); if (job.Tc != null) wpJobs.Remove(AuId(job.Tc));
            var p = BasePlayer.FindByID(job.By); var removing = job.Skin == null;
            if (outOf != null) AuSay(p, config.WpTitle, $"Stopped: the cupboard ran out of cloth. {job.Done} surfaces were papered.");
            else if (job.Todo.Count == 0) AuSay(p, config.WpTitle, removing ? $"Finished: the wallpaper is off {job.Done} surfaces." : $"Finished: {job.Done} surfaces papered.");
            else AuSay(p, config.WpTitle, removing ? $"Stopped: the wallpaper is off {job.Done} surfaces." : $"Stopped: {job.Done} surfaces were papered.");
            if (job.Tc != null && !job.Tc.IsDestroyed) { if (outOf != null) auMsg[AuId(job.Tc)] = "Out of cloth: put more in, then APPLY again"; AuRefresh(job.Tc); }
        }

        // ---------------- the base skins panel ----------------

        // BASE SKINS opens a list of the skins over the whole cupboard panel (its slots too), in the skin box's look, 16 to
        // a page (NONE first, to take wallpaper off). Clicking one opens a smaller panel on top: the skin, WHERE to put it
        // (inside walls, outside walls, floors, ceilings, any mix), what it costs this base, CANCEL and APPLY.
        private const string AuSk = "CropCircles.Cupboard.Skins";
        private const int SkCols = 4, SkRows = 4, SkPer = SkCols * SkRows;
        private const float SkCW = 134, SkCH = 164, SkGap = 6, SkY0 = 112;
        private const float PopW = 470, PopH = 430, PopX = (AuPW - PopW) / 2, PopY = (AuPH - PopH) / 2;   // in the middle of the panel
        private float SkBtnX => AuM + 554 - 12 - 170;   // lined up with the raid protection BUY button
        private readonly Dictionary<ulong, int> skPick = new Dictionary<ulong, int>();     // the open skin: -1 = NONE
        private readonly HashSet<ulong> skPop = new HashSet<ulong>();                      // the smaller panel is open
        private readonly Dictionary<ulong, int> skPlaces = new Dictionary<ulong, int>();   // the WHERE toggles
        private readonly Dictionary<ulong, int> skPage = new Dictionary<ulong, int>();
        private void SkShow(BasePlayer p, BuildingPrivlidge tc)
        {
            SkHide(p); auTab[p.userID] = 1;
            var c = new CuiElementContainer();
            var screen = new CuiRectTransformComponent { AnchorMin = "0.5 0", AnchorMax = "0.5 0", OffsetMin = $"{F((AuPX - 960) * AuK)} {F((1080 - AuPY - AuPH) * AuK)}", OffsetMax = $"{F((AuPX + AuPW - 960) * AuK)} {F((1080 - AuPY) * AuK)}" };
            c.Add(new CuiElement { Parent = "Overlay", Name = AuSk, Components = { screen } });   // added after the cupboard panel, so on top of it
            const float E = 6;   // the skin box's frame, whole
            AuPic(c, AuSk, "sb_frame.png", -E, -E, AuPW + 2 * E, AuPH + 2 * E);
            AuPic(c, AuSk, "logo.png", AuM, 14, 46, 46);
            AuText(c, AuSk, config.WpTitle, 26, ColNeon, AuM + 58, 10, 300, 32, TextAnchor.MiddleLeft, FontMarker);
            AuText(c, AuSk, config.WpSubtitle, 13, ColMuted, AuM + 58, 40, 306, 20, TextAnchor.MiddleLeft, FontRegular);
            AuBtn(c, AuSk, "au_buy_off.png", "BACK", 15, ColText, "cropcircles.cupboard tab 0", SkBtnX, 20, 170, 34);
            AuBox(c, AuSk, AuLine, 0, 74, AuPW, 1);
            SkDraw(p, tc, c);
            CuiHelper.AddUi(p, c);
        }
        private void SkHide(BasePlayer p)
        {
            if (p == null) return;
            auTab.Remove(p.userID); skPop.Remove(p.userID);
            CuiHelper.DestroyUi(p, AuSk); UiForget(p, AuSk);
        }
        private int SkPickOf(BasePlayer p) { int i; return skPick.TryGetValue(p.userID, out i) && (i == -1 || WpSkinAt(i) != null) ? i : -1; }
        private int SkPlacesOf(BasePlayer p) { int v; return skPlaces.TryGetValue(p.userID, out v) ? v & 15 : 0; }   // nothing picked to start
        private void SkDraw(BasePlayer p, BuildingPrivlidge tc, CuiElementContainer into = null)
        {
            if (p == null || tc == null || tc.IsDestroyed || AuTabOf(p) != 1) return;
            var skins = config.WpSkins ?? new List<WpSkin>(); var count = skins.Count + 1;
            var pages = (count + SkPer - 1) / SkPer; int page; skPage.TryGetValue(p.userID, out page); page = Mathf.Clamp(page, 0, pages - 1);
            UiSwap(p, AuSk, AuSk, AuSk + ".List", (c, name) =>
            {
                // the skins: NONE, then each one, 16 to a page
                AuText(c, name, "SKINS", 15, ColText, AuM, 80, 200, 28);
                if (pages > 1)
                {
                    float rx = AuPW - AuM - 28;
                    AuBtn(c, name, "au_sq.png", ">", 16, ColText, "cropcircles.cupboard skpage 1", rx, 80, 28, 28);
                    AuText(c, name, $"{page + 1} / {pages}", 13, ColMuted, rx - 70, 80, 66, 28, TextAnchor.MiddleCenter);
                    AuBtn(c, name, "au_sq.png", "<", 16, ColText, "cropcircles.cupboard skpage -1", rx - 102, 80, 28, 28);
                }
                else AuText(c, name, skins.Count == 1 ? "1 SKIN" : skins.Count + " SKINS", 13, ColMuted, AuPW - AuM - 200, 80, 200, 28, TextAnchor.MiddleRight);
                for (var k = 0; k < SkPer && page * SkPer + k < count; k++)
                {
                    var i = page * SkPer + k - 1; var sk = i < 0 ? null : skins[i];
                    float x = AuM + k % SkCols * (SkCW + SkGap), y = SkY0 + k / SkCols * (SkCH + SkGap);
                    AuPic(c, name, "sk_card.png", x, y, SkCW, SkCH);
                    if (sk != null && !string.IsNullOrEmpty(sk.Picture)) AuPic(c, name, $"wp_{sk.Picture}.png", x + 12, y + 12, 110, 110);
                    else AuText(c, name, sk == null ? "BARE" : "", 13, ColMuted, x + 12, y + 12, 110, 110, TextAnchor.MiddleCenter);
                    AuText(c, name, sk == null ? "NONE" : sk.Name, 13, ColText, x, y + 128, SkCW, 24, TextAnchor.MiddleCenter);
                    AuHit(c, name, "cropcircles.cupboard skpick " + i, x, y, SkCW, SkCH);
                }
            }, into);
            // the smaller panel, over the list (drawn after it, so on top); empty when it's closed
            UiSwap(p, AuSk, AuSk, AuSk + ".Pop", (c, name) => { if (skPop.Contains(p.userID)) SkPopDraw(c, name, p, tc); }, into);
        }
        private void SkPopDraw(CuiElementContainer c, string name, BasePlayer p, BuildingPrivlidge tc)
        {
            var all = AuBlocks(tc); var disc = AuDiscount(p); var pick = SkPickOf(p); var places = SkPlacesOf(p);
            var ps = pick < 0 ? null : WpSkinAt(pick);
            float X = PopX, Y = PopY;
            AuPic(c, name, "sk_pop.png", X, Y, PopW, PopH);
            // the skin
            if (ps != null && !string.IsNullOrEmpty(ps.Picture)) AuPic(c, name, $"wp_{ps.Picture}.png", X + 16, Y + 16, 120, 120);
            else { AuPic(c, name, "sb_tile.png", X + 16, Y + 16, 120, 120); AuText(c, name, "BARE", 13, ColMuted, X + 16, Y + 16, 120, 120, TextAnchor.MiddleCenter); }
            AuText(c, name, ps == null ? "NONE" : ps.Name, 22, ColNeon, X + 152, Y + 16, 270, 30, TextAnchor.MiddleLeft, FontMarker);
            AuText(c, name, ps == null ? "PICK WHERE TO TAKE WALLPAPER OFF" : "PICK WHAT TO SKIN WITH IT", 13, ColMuted, X + 152, Y + 48, 300, 20);
            if (disc > 0 && ps != null) AuText(c, name, disc >= 100 ? "FREE FOR YOU" : $"-{disc}% FOR YOU", 13, ColNeon, X + 152, Y + 70, 300, 20);
            AuBtn(c, name, "au_sq.png", "X", 16, ColText, "cropcircles.cupboard skclose", X + PopW - 16 - 28, Y + 16, 28, 28);
            // WHERE: four toggles, two by two
            for (var k = 0; k < 4; k++)
            {
                var on = (places & (1 << k)) != 0; float x = X + 16 + k % 2 * 227, y = Y + 152 + k / 2 * 46;
                AuBtn(c, name, on ? "sk_place_w_on.png" : "sk_place_w.png", WpPlaceName[k], 14, on ? ColNeon : ColMuted, "cropcircles.cupboard skplace " + k, x, y, 211, 40);
            }
            AuBox(c, name, AuLine, X + 16, Y + 252, PopW - 32, 1);
            // what it takes this base
            string l1, l2, l3 = "", btn, img, col, cmd = null; var l2col = ColText; var l3col = ColMuted; var l2px = 22f; float bar = -1;
            WpJob job; wpJobs.TryGetValue(AuId(tc), out job); var busy = job != null || auJobs.ContainsKey(AuId(tc));
            if (job != null)
            { l1 = job.Skin == null ? "REMOVING" : "PAPERING"; l2 = $"{job.Done} / {job.Total}"; bar = Mathf.Clamp01((float)job.Done / Math.Max(1, job.Total)); btn = "STOP"; img = "au_btn_w_stop.png"; col = ColBad; cmd = "cropcircles.cupboard wpstop"; }
            else if (!WpWorks() || (ps == null && WpRemoveM == null))
            { l1 = "RUST'S WALLPAPER"; l2 = "NOT FOUND"; l2col = ColBad; l2px = 15; btn = "UNAVAILABLE"; img = "au_btn_w_off.png"; col = ColMuted; }
            else if (ps != null && !WpHasId(ps))
            { l1 = "WORKSHOP ID"; l2 = "NOT ADDED YET"; l2col = ColMuted; l2px = 15; btn = "COMING SOON"; img = "au_btn_w_off.png"; col = ColMuted; }
            else if (places == 0)
            { l1 = "NOTHING PICKED"; l2 = "PICK WHERE ABOVE"; l2col = ColMuted; l2px = 15; btn = "APPLY"; img = "au_btn_w_off.png"; col = ColMuted; }
            else
            {
                var todo = WpTodo(all, places, ps).Count;
                if (todo == 0) { l1 = "NOTHING TO CHANGE"; l2 = ps == null ? "NO WALLPAPER THERE" : "ALREADY DONE"; l2col = ColMuted; l2px = 15; btn = "DONE"; img = "au_btn_w_off.png"; col = ColNeon; }
                else if (ps == null)
                { l1 = $"{todo} SURFACES"; l2 = "FREE"; btn = "REMOVE"; if (busy) { img = "au_btn_w_off.png"; col = ColMuted; } else { img = "au_btn_w.png"; col = ColOnGreen; cmd = "cropcircles.cupboard wp"; } }
                else
                {
                    var cost = AuPay(todo * Math.Max(0, config.WpCloth), disc); var have = AuHas(tc, ClothId); var ok = have >= cost;
                    l1 = $"{todo} SURFACES"; l2 = "x" + cost.ToString("N0", CultureInfo.InvariantCulture) + " CLOTH"; l2col = ok ? ColText : ColBad;
                    l3 = ok ? $"TC HAS {have.ToString("N0", CultureInfo.InvariantCulture)}" : $"SHORT BY {Math.Max(0, cost - have).ToString("N0", CultureInfo.InvariantCulture)}"; l3col = ok ? ColMuted : ColBad;
                    if (!ok) { btn = "NOT ENOUGH"; img = "au_btn_w_off.png"; col = ColBad; }
                    else if (busy) { btn = "APPLY"; img = "au_btn_w_off.png"; col = ColMuted; }
                    else { btn = "APPLY"; img = "au_btn_w.png"; col = ColOnGreen; cmd = "cropcircles.cupboard wp"; }
                }
            }
            AuText(c, name, l1, 12, ColMuted, X + 16, Y + 266, 300, 14);
            AuText(c, name, l2, l2px, l2col, X + 16, Y + 282, 300, 28);
            if (bar >= 0) { AuBox(c, name, AuChip, X + 16, Y + 320, PopW - 32, 6); if (bar > 0) AuBox(c, name, "#9BE33A", X + 16, Y + 320, (PopW - 32) * bar, 6); }
            else if (l3 != "") AuText(c, name, l3, 12, l3col, X + 16, Y + 316, 300, 14);
            AuText(c, name, $"{Math.Max(0, config.WpCloth)} CLOTH PER SURFACE, FROM THIS CUPBOARD", 12, ColMuted, X + 16, Y + 340, PopW - 32, 14);
            AuBtn(c, name, "au_btn_w_off.png", "CANCEL", 15, ColText, "cropcircles.cupboard skclose", X + 16, Y + PopH - 16 - 30, 160, 30);
            AuBtn(c, name, img, btn, btn.Length > 8 ? 13 : 15, col, cmd, X + PopW - 16 - 160, Y + PopH - 16 - 30, 160, 30);
        }

        // ---------------- Rust's Wallpaper Tool: base skins ----------------

        // Rust's own skin menu (right click with the tool) is built by each player's game from the skins they own, so a plugin
        // can't add to it. Instead: the same right click that opens Rust's menu also opens ours, exactly over it (1170 x 606 at
        // 375, 237 on a 1920 x 1080 screen): RUST'S OWN, then each base skin. X, or RUST'S OWN, closes ours and leaves Rust's.
        // When a player has picked one, the wallpaper their tool puts up is swapped for that skin as Rust stores it: a Harmony
        // prefix on BuildingBlock.SetWallpaper finds the player holding the tool who is looking at that block.
        private static CropCircles wtSelf;
        private const string WtUi = "CropCircles.WallpaperTool";
        private const string NeonHex = "#9BE33A";   // the picked card's outline, the same green as the cupboard's progress bar
        private const string WtTool = "wallpaper.tool";
        private const int WtCols = 7, WtRows = 2, WtPer = WtCols * WtRows;
        private const float WtX = 375, WtY = 237, WtW = 1170, WtH = 606, WtGap = 10;   // where Rust's own skin menu is
        private readonly Dictionary<ulong, int> wtPick = new Dictionary<ulong, int>();               // player: -1 = Rust's own
        // picks are kept by skin name in a data file, so they last through plugin reloads and restarts
        private void WtLoad()
        {
            wtPick.Clear();
            var saved = Interface.Oxide.DataFileSystem.ReadObject<Dictionary<ulong, string>>(Name + "_WallpaperTool") ?? new Dictionary<ulong, string>();
            var skins = config.WpSkins ?? new List<WpSkin>();
            foreach (var kv in saved) { var i = skins.FindIndex(k => k != null && k.Name == kv.Value); if (i >= 0) wtPick[kv.Key] = i; }
        }
        private void WtSave()
        {
            var skins = config.WpSkins ?? new List<WpSkin>();
            Interface.Oxide.DataFileSystem.WriteObject(Name + "_WallpaperTool", wtPick.Where(kv => kv.Value >= 0 && kv.Value < skins.Count).ToDictionary(kv => kv.Key, kv => skins[kv.Value].Name));
        }
        private readonly Dictionary<ulong, int> wtPage = new Dictionary<ulong, int>();
        private readonly Dictionary<ulong, float> wtOpen = new Dictionary<ulong, float>();   // ours is showing (since when)
        private readonly Dictionary<ulong, Vector3> wtAim = new Dictionary<ulong, Vector3>();   // where they were looking when it opened
        private static bool wtDebug;   // /wtdebug: say what the tool does, in the server console and the admin's chat
        private static ulong wtDebugBy;
        private void WtDbg(string msg)
        {
            Puts("[wtdebug] " + msg);
            var a = BasePlayer.FindByID(wtDebugBy); if (a != null && a.IsConnected) a.ChatMessage("<color=#A99FB8>[wtdebug] " + msg + "</color>");
        }

        private static bool WtHolding(BasePlayer p) { var it = p?.GetActiveItem(); return it != null && it.info != null && it.info.shortname == WtTool; }
        // ours closes when the tool is put away
        private void OnActiveItemChanged(BasePlayer p, Item oldItem, Item newItem)
        {
            if (!config.WtEnabled || p == null) return;
            if (oldItem?.info != null && oldItem.info.shortname == WtTool && (newItem?.info == null || newItem.info.shortname != WtTool)) WtHide(p);
        }
        private void OnPlayerInput(BasePlayer p, InputState input)
        {
            if (!config.WtEnabled || p == null || input == null) return;
            // Rust's menu is on the player's own game and closing it tells the server nothing. Ours uses that menu's mouse cursor
            // (it takes none of its own), so while Rust's is open the view can't turn and nobody can walk. The moment the view
            // turns or a movement key is pressed, Rust's menu has closed: close ours with it (not while it's still opening)
            float since; Vector3 aim;
            if (wtOpen.TryGetValue(p.userID, out since) && Time.realtimeSinceStartup - since > 0.3f)
            {
                var turned = wtAim.TryGetValue(p.userID, out aim) && input.current != null && Vector3.Angle(Quaternion.Euler(aim) * Vector3.forward, Quaternion.Euler(input.current.aimAngles) * Vector3.forward) > 1.5f;
                if (turned || input.WasJustPressed(BUTTON.FORWARD) || input.WasJustPressed(BUTTON.BACKWARD) || input.WasJustPressed(BUTTON.LEFT) || input.WasJustPressed(BUTTON.RIGHT) || input.WasJustPressed(BUTTON.JUMP))
                { WtHide(p); return; }
            }
            var second = input.WasJustPressed(BUTTON.FIRE_SECONDARY); var primary = input.IsDown(BUTTON.FIRE_PRIMARY);
            if (!second && !primary) return;
            if (wtDebug && p.userID == wtDebugBy && (second || input.WasJustPressed(BUTTON.FIRE_PRIMARY)) && !WtHolding(p)) { var it = p.GetActiveItem(); WtDbg($"click with {(it?.info == null ? "nothing" : it.info.shortname)} (the tool feature only watches {WtTool})"); }
            if (!WtHolding(p)) return;
            if (second) { WtShow(p); return; }
            if (input.WasJustPressed(BUTTON.FIRE_PRIMARY) && wtMissed.Count > 0) { var pl = p; timer.Once(0.1f, () => WtCatchUp(pl)); }
            if (wtDebug && input.WasJustPressed(BUTTON.FIRE_PRIMARY)) { int pk; WtDbg($"{p.displayName} clicked with the tool; base skin picked: " + (wtPick.TryGetValue(p.userID, out pk) && pk >= 0 ? WpSkinAt(pk)?.Name ?? "?" : "none")); }   // the same click opens Rust's menu; ours goes on top of it
        }
        // the click arrives after Rust has stored the wallpaper: anything stock it put up near this player in the last two
        // seconds that wasn't matched to anyone becomes their skin now
        private void WtCatchUp(BasePlayer p)
        {
            int pick; if (p == null || !wtPick.TryGetValue(p.userID, out pick) || pick < 0) return;
            var sk = WpSkinAt(pick); if (sk == null || !WpWorks()) return;
            var now = Time.realtimeSinceStartup; var eyes = p.eyes.position;
            foreach (var kv in wtMissed.ToList())
            {
                var m = kv.Value; wtMissed.Remove(kv.Key);
                if (m.B == null || m.B.IsDestroyed || now - m.T > 2f || (m.B.CenterPoint() - eyes).magnitude > 8f) continue;
                var n = m.B.ShortPrefabName; int place;
                if (WpIsWall(n)) place = 1;
                else if (n.StartsWith("foundation")) place = 4;
                else if (n == "floor" || n == "floor.triangle") place = eyes.y < m.B.transform.position.y ? 8 : 4;
                else if (n.StartsWith("roof")) place = 8;
                else continue;
                var id = WpIdFor(sk, place); if (id == 0) continue;
                try { WpSetOn(m.B, id, m.Side); if (wtDebug) WtDbg($"caught up {n} #{kv.Key} side {m.Side}: now {sk.Name} {id}"); }
                catch (Exception ex) { if (wtDebug) WtDbg("catch-up failed: " + (ex.InnerException ?? ex).Message); }
            }
        }
        // runs before Rust stores a wallpaper on a block; __0 is the wallpaper's skin ID. Rust's tool stores it before the
        // server has even seen the click, so find the player now: holding the tool, a base skin picked, looking at this block
        private class WtMiss { public BuildingBlock B; public int Side; public float T; }
        private static readonly Dictionary<ulong, WtMiss> wtMissed = new Dictionary<ulong, WtMiss>();   // stock wallpaper nobody was matched to
        private static void WtSetPrefix(BuildingBlock __instance, ref ulong __0, int __1)
        {
            try
            {
                var s = wtSelf; if (s == null || wpInternal || __instance?.net == null) return;
                var pos = __instance.transform.position;
                BasePlayer who = null; int pick = -1; var best = 999f;
                foreach (var pl in BasePlayer.activePlayerList)
                {
                    int pk;
                    if (pl == null || !s.wtPick.TryGetValue(pl.userID, out pk) || pk < 0 || !WtHolding(pl)) continue;
                    var eyes = pl.eyes.position; if ((eyes - pos).sqrMagnitude > 10f * 10f) continue;
                    // the server's idea of where they aim can lag a little behind their screen: the crosshair hitting this
                    // block counts, and so does the block being within 20 degrees of their view (the nearest such player wins)
                    RaycastHit hit; float ang;
                    if (Physics.Raycast(eyes, pl.eyes.HeadForward(), out hit, 8f, WpMask) && hit.GetEntity() == __instance) ang = 0f;
                    else
                    {
                        var to = __instance.CenterPoint() - eyes; if (to.magnitude > 8f) continue;
                        ang = Vector3.Angle(pl.eyes.HeadForward(), to); if (ang > 20f) continue;
                    }
                    if (ang < best) { best = ang; who = pl; pick = pk; }
                }
                if (wtDebug) s.WtDbg($"SetWallpaper {__instance.ShortPrefabName} #{__instance.net.ID.Value} side {__1} id {__0}: " + (who == null ? "nobody with the tool and a base skin is aiming at it (noted, in case their click comes)" : $"{who.displayName}'s tool"));
                if (who == null)
                {
                    var now = Time.realtimeSinceStartup;
                    wtMissed[__instance.net.ID.Value] = new WtMiss { B = __instance, Side = __1, T = now };
                    if (wtMissed.Count > 256) foreach (var k in wtMissed.Where(kv => now - kv.Value.T > 5f).Select(kv => kv.Key).ToList()) wtMissed.Remove(k);
                    return;
                }
                var sk = s.WpSkinAt(pick); if (sk == null) return;
                var n = __instance.ShortPrefabName; int place;
                if (WpIsWall(n)) place = 1;
                else if (n.StartsWith("foundation")) place = 4;
                else if (n == "floor" || n == "floor.triangle") place = who.eyes.position.y < pos.y ? 8 : 4;   // from below: a ceiling
                else if (n.StartsWith("roof")) place = 8;
                else return;
                var id = WpIdFor(sk, place); if (id != 0) __0 = id;
                if (wtDebug) s.WtDbg($"swapped to {sk.Name} {id} (place {place})");
            }
            catch (Exception ex) { if (wtDebug) wtSelf?.WtDbg("swap failed: " + ex.Message); }
        }

        private void WtShow(BasePlayer p)
        {
            WtHide(p);
            var c = new CuiElementContainer();
            // "Overall" is the layer above Rust's own menus: on "Overlay" ours showed on top but Rust's menu took the clicks
            c.Add(new CuiElement { Parent = "Overall", Name = WtUi, Components = { new CuiRectTransformComponent { AnchorMin = "0.5 0", AnchorMax = "0.5 0", OffsetMin = $"{F((WtX - 960) * AuK)} {F((1080 - WtY - WtH) * AuK)}", OffsetMax = $"{F((WtX + WtW - 960) * AuK)} {F((1080 - WtY) * AuK)}" } } });   // no cursor of its own: it uses Rust's menu's
            AuPic(c, WtUi, "wt_panel.png", 0, 0, WtW, WtH);
            AuPic(c, WtUi, "logo.png", 12, 10, 40, 40);
            AuText(c, WtUi, config.WtTitle, 24, ColNeon, 62, 8, 400, 28, TextAnchor.MiddleLeft, FontMarker);
            AuText(c, WtUi, config.WtSubtitle, 13, ColMuted, 62, 34, 500, 18, TextAnchor.MiddleLeft, FontRegular);
            AuBtn(c, WtUi, "au_sq.png", "X", 16, ColText, "cropcircles.wptool close", WtW - 12 - 30, 12, 30, 30);   // where Rust's search button is
            CuiHelper.AddUi(p, c);
            wtOpen[p.userID] = Time.realtimeSinceStartup;
            if (p.serverInput?.current != null) wtAim[p.userID] = p.serverInput.current.aimAngles;
            WtDraw(p);
        }
        private void WtHide(BasePlayer p) { if (p == null) return; wtOpen.Remove(p.userID); wtAim.Remove(p.userID); CuiHelper.DestroyUi(p, WtUi); UiForget(p, WtUi); }
        private void WtDraw(BasePlayer p)
        {
            var skins = config.WpSkins ?? new List<WpSkin>(); var count = skins.Count + 1;
            var pages = (count + WtPer - 1) / WtPer; int page; wtPage.TryGetValue(p.userID, out page); page = Mathf.Clamp(page, 0, pages - 1);
            int pick; if (!wtPick.TryGetValue(p.userID, out pick) || WpSkinAt(pick) == null) pick = -1;
            UiSwap(p, WtUi, WtUi, WtUi + ".List", (c, name) =>
            {
                var onPage = Math.Min(WtPer, count - page * WtPer);
                var rows = (onPage + WtCols - 1) / WtCols;
                for (var k = 0; k < onPage; k++)
                {
                    var i = page * WtPer + k - 1; var sk = i < 0 ? null : skins[i]; var on = i == pick;
                    var inRow = Math.Min(WtCols, onPage - k / WtCols * WtCols);   // each row centred, like Rust's
                    float rowX = (WtW - (inRow * SkCW + (inRow - 1) * WtGap)) / 2, rowsY = (WtH - (rows * SkCH + (rows - 1) * WtGap)) / 2 + 8;
                    float x = rowX + k % WtCols * (SkCW + WtGap), y = rowsY + k / WtCols * (SkCH + WtGap);
                    AuPic(c, name, "sk_card.png", x, y, SkCW, SkCH);
                    if (on) { AuBox(c, name, NeonHex, x, y, SkCW, 3); AuBox(c, name, NeonHex, x, y + SkCH - 3, SkCW, 3); AuBox(c, name, NeonHex, x, y, 3, SkCH); AuBox(c, name, NeonHex, x + SkCW - 3, y, 3, SkCH); }
                    if (sk != null && !string.IsNullOrEmpty(sk.Picture)) AuPic(c, name, $"wp_{sk.Picture}.png", x + 12, y + 12, 110, 110);
                    else AuText(c, name, "YOUR\nRUST SKINS", 13, ColMuted, x + 12, y + 12, 110, 110, TextAnchor.MiddleCenter);
                    AuText(c, name, sk == null ? "RUST'S OWN" : sk.Name, 13, on ? ColNeon : ColText, x, y + 128, SkCW, 24, TextAnchor.MiddleCenter);
                    AuHit(c, name, "cropcircles.wptool pick " + i, x, y, SkCW, SkCH);
                }
                if (pages > 1)
                {
                    float rx = WtW - 12 - 28, py = WtH - 12 - 28;
                    AuBtn(c, name, "au_sq.png", ">", 16, ColText, "cropcircles.wptool page 1", rx, py, 28, 28);
                    AuText(c, name, $"{page + 1} / {pages}", 13, ColMuted, rx - 70, py, 66, 28, TextAnchor.MiddleCenter);
                    AuBtn(c, name, "au_sq.png", "<", 16, ColText, "cropcircles.wptool page -1", rx - 102, py, 28, 28);
                }
                var ps = pick < 0 ? null : WpSkinAt(pick);
                AuText(c, name, ps == null ? "YOUR TOOL PUTS UP RUST'S OWN SKINS" : $"YOUR TOOL PUTS UP {ps.Name}", 13, ps == null ? ColMuted : ColNeon, 14, WtH - 12 - 28, 500, 28, TextAnchor.MiddleLeft);
            });
        }
        [ChatCommand("wtdebug")]
        private void ChatWtDebug(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            wtDebug = !wtDebug; wtDebugBy = player.userID;
            player.ChatMessage("Wallpaper Tool debug " + (wtDebug ? "ON: what the tool does shows here in chat (and in the server console)." : "OFF."));
            if (wtDebug) { var it = player.GetActiveItem(); WtDbg($"holding: {(it?.info == null ? "nothing" : it.info.shortname)}; base skins: {(config.WpSkins?.Count ?? 0)}; tool feature on: {config.WtEnabled}; Harmony: {(wpHarmony != null ? "yes" : "no")}"); }
        }
        [ConsoleCommand("cropcircles.wptool")]
        private void CcWpTool(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); if (p == null || !config.WtEnabled) return;
            var a = arg.Args == null ? new string[0] : arg.Args.Select(x => x.ToString()).ToArray(); int n;
            switch (a.Length > 0 ? a[0] : "")
            {
                case "close": WtHide(p); return;
                case "pick": if (a.Length > 1 && int.TryParse(a[1], out n) && (n == -1 || WpSkinAt(n) != null)) { wtPick[p.userID] = n; WtSave(); if (wtDebug) WtDbg($"{p.displayName} picked " + (n < 0 ? "RUST'S OWN" : WpSkinAt(n).Name)); if (n == -1) WtHide(p); else WtDraw(p); } return;   // RUST'S OWN: Rust's menu is underneath
                case "page": if (a.Length > 1 && int.TryParse(a[1], out n)) { int pg; wtPage.TryGetValue(p.userID, out pg); wtPage[p.userID] = Math.Max(0, pg + n); WtDraw(p); } return;
            }
        }

        // how long the cupboard's contents keep the base from decaying: Rust caches it, so ask for a fresh number when it can
        private static readonly System.Reflection.MethodInfo AuProtForce = typeof(BuildingPrivlidge).GetMethod("GetProtectedMinutes", AuFlags, null, new[] { typeof(bool) }, null);
        private static float AuProtMinutes(BuildingPrivlidge tc)
        {
            try { if (AuProtForce != null) return Convert.ToSingle(AuProtForce.Invoke(tc, new object[] { true })); } catch { }
            return tc.GetProtectedMinutes();
        }

        // ---------------- raid protection ----------------

        private static int Foundations(BuildingPrivlidge tc) => AuBlocks(tc).Count(b => b.ShortPrefabName.StartsWith("foundation"));
        private long RpPrice(int foundations, int days) => (long)Math.Ceiling(Math.Max(1, foundations) * Math.Max(0f, config.RpPerFoundation) * days);
        private TimeSpan RpLeft(BuildingPrivlidge tc) { DateTime end; return tc != null && raidProt.TryGetValue(AuId(tc), out end) && end > DateTime.UtcNow ? end - DateTime.UtcNow : TimeSpan.Zero; }
        private static string RpTime(TimeSpan t) => t.TotalHours >= 24 ? $"{(int)t.TotalDays}d {t.Hours}h" : t.TotalMinutes >= 60 ? $"{t.Hours}h {t.Minutes}m" : $"{Math.Max(1, (int)Math.Ceiling(t.TotalMinutes))}m";
        private int RpDaysOf(BasePlayer p) { int d; return Mathf.Clamp(auDays.TryGetValue(p.userID, out d) ? d : 1, 1, Math.Max(1, config.RpMaxDays)); }
        private void RpBuy(BasePlayer p, BuildingPrivlidge tc)
        {
            var days = RpDaysOf(p); var left = RpLeft(tc);
            if (left.TotalDays + days > config.RpMaxBanked + 0.0001) { AuSay(p, "Raid Protection", $"A base can have at most {config.RpMaxBanked} days of protection left. It has {RpTime(left)}."); return; }
            var price = RpPrice(Foundations(tc), days);
            if (price > 0 && !TakeCoins(p, price)) { AuSay(p, "Raid Protection", $"<color=#FF8A8A>Not enough SC.</color> {days} day{(days == 1 ? "" : "s")} costs {price} SC; you have {CoinsOf(p)} SC."); return; }
            raidProt[AuId(tc)] = DateTime.UtcNow + left + TimeSpan.FromDays(days);
            SaveProt();
            AuSay(p, "Raid Protection", $"Bought {days} day{(days == 1 ? "" : "s")} for {price} SC. This base is protected for {RpTime(RpLeft(tc))}.");
            AuRefresh(tc);
        }
        // a protected base takes a fifth of the damage players do to it (bullets, melee, explosives, fire); decay is unchanged
        private void RpScale(BaseCombatEntity entity, HitInfo info)
        {
            if (!config.RpEnabled || raidProt.Count == 0 || info == null) return;
            var de = entity as DecayEntity; if (de == null || de.buildingID == 0) return;
            var attacker = info.InitiatorPlayer; if (attacker == null || attacker.IsNpc) return;
            if (info.damageTypes.GetMajorityDamageType() == Rust.DamageType.Decay) return;
            var tc = BuildingManager.server.GetBuilding(de.buildingID)?.GetDominatingBuildingPrivilege(); if (tc == null) return;
            DateTime end; if (!raidProt.TryGetValue(AuId(tc), out end) || end <= DateTime.UtcNow) return;
            info.damageTypes.ScaleAll(Mathf.Clamp01(config.RpDamage));
            if (!config.RpWarnRaiders || tc.IsAuthed(attacker)) return;
            float last; if (rpWarned.TryGetValue(attacker.userID, out last) && Time.realtimeSinceStartup - last < 30f) return;
            rpWarned[attacker.userID] = Time.realtimeSinceStartup;
            AuSay(attacker, "Raid Protection", $"This base is protected for {RpTime(end - DateTime.UtcNow)}: your damage to it is cut to {Mathf.RoundToInt(Mathf.Clamp01(config.RpDamage) * 100)}%.");
        }

        // ---------------- hooks ----------------

        private void OnLootEntity(BasePlayer p, BaseEntity e)
        {
            var tc = e as BuildingPrivlidge; if (!config.AuEnabled || p == null || tc == null || !AuCanUse(p) || !tc.IsAuthed(p)) return;
            auViewing[p.userID] = tc; AuEmptyToolbox(p, tc);
            NextTick(() => { if (p != null && auViewing.ContainsKey(p.userID)) AuShow(p, tc); });
        }
        private void OnLootEntityEnd(BasePlayer p, BaseCombatEntity e)
        {
            if (p != null && e is BuildingPrivlidge) AuHide(p);
            if (p != null && e is VendingMachine) ShopClose(p);   // the shop layer goes with Rust's shop screen
        }
        private object CanAcceptItem(ItemContainer c, Item i, int pos)
        {   // nothing can go into the toolbox row while the panel covers it: it couldn't be taken back out
            if (!config.AuEnabled || !config.AuNoTools || !(c?.entityOwner is BuildingPrivlidge) || pos < AuToolSlot) return null;
            return ItemContainer.CanAcceptResult.CannotAccept;
        }
        private void AuKickTool(ItemContainer c, Item i)
        {   // got in without picking a slot (shift-click): back to the player looking at the cupboard
            var tc = c?.entityOwner as BuildingPrivlidge; if (!config.AuEnabled || !config.AuNoTools || tc == null || i == null || i.position < AuToolSlot) return;
            NextTick(() =>
            {
                if (i == null || i.parent != c || i.position < AuToolSlot) return;
                var who = auViewing.Where(kv => kv.Value == tc).Select(kv => BasePlayer.FindByID(kv.Key)).FirstOrDefault(q => q != null);
                if (who != null) who.GiveItem(i); else i.Drop(tc.transform.position + Vector3.up, Vector3.zero);
            });
        }
        private void AuEmptyToolbox(BasePlayer p, BuildingPrivlidge tc)
        {
            if (!config.AuNoTools || tc.inventory == null) return;
            foreach (var it in tc.inventory.itemList.Where(x => x.position >= AuToolSlot).ToList()) p.GiveItem(it);
        }
        private void AuChanged(ItemContainer c)
        {   // the cupboard's contents changed: redraw for whoever is looking (once per tick)
            var tc = c?.entityOwner as BuildingPrivlidge; if (tc == null || auJobs.ContainsKey(AuId(tc)) || !auViewing.ContainsValue(tc)) return;
            var id = AuId(tc); if (auDirty.Add(id)) NextTick(() => { auDirty.Remove(id); auMsg.Remove(id); AuRefresh(tc); });
        }
        // stacking onto a stack or taking part of one fires no hook, so open cupboards are also checked twice a second
        private static long AuSigOf(BuildingPrivlidge tc) { long s = 0; if (tc.inventory != null) foreach (var i in tc.inventory.itemList) s = s * 31 + i.info.itemid * 7919L + i.amount * 13L + i.position; return s; }
        private void AuWatchTick()
        {
            foreach (var tc in auViewing.Values.Where(t => t != null && !t.IsDestroyed).Distinct().ToList())
            {
                var id = AuId(tc); var s = AuSigOf(tc); long old;
                if (auSig.TryGetValue(id, out old) && old != s && !auJobs.ContainsKey(id)) { auMsg.Remove(id); AuRefresh(tc); }
                auSig[id] = s;
            }
        }

        [ConsoleCommand("cropcircles.cupboard")]
        private void CmdCupboard(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); if (p == null || arg.Args == null || arg.Args.Length == 0) return;
            var a = arg.Args.Select(x => x.ToString()).ToArray();
            BuildingPrivlidge tc;
            if (!auViewing.TryGetValue(p.userID, out tc) || tc == null || tc.IsDestroyed || !AuCanUse(p) || !tc.IsAuthed(p)) return;
            int n;
            switch (a[0])
            {
                case "up": if (a.Length > 1 && int.TryParse(a[1], out n) && n >= 0 && n < 4) { auMsg.Remove(AuId(tc)); AuStartJob(p, tc, n); } return;
                case "stop": { AuJob j; if (auJobs.TryGetValue(AuId(tc), out j)) AuEndJob(j, null); } return;
                case "days": if (a.Length > 1 && int.TryParse(a[1], out n)) { auDays[p.userID] = Mathf.Clamp(RpDaysOf(p) + n, 1, Math.Max(1, config.RpMaxDays)); AuDraw(p, tc); } return;
                case "buy": if (config.RpEnabled) RpBuy(p, tc); return;
                case "tab": if (a.Length > 1 && int.TryParse(a[1], out n)) { if (config.WpEnabled && n == 1) SkShow(p, tc); else SkHide(p); } return;
                case "skpick": if (a.Length > 1 && int.TryParse(a[1], out n) && (n == -1 || WpSkinAt(n) != null)) { skPick[p.userID] = n; skPlaces[p.userID] = 0; skPop.Add(p.userID); SkDraw(p, tc); } return;   // each skin opens with nothing picked
                case "skclose": skPop.Remove(p.userID); SkDraw(p, tc); return;
                case "skplace": if (a.Length > 1 && int.TryParse(a[1], out n) && n >= 0 && n < 4) { skPlaces[p.userID] = SkPlacesOf(p) ^ (1 << n); SkDraw(p, tc); } return;
                case "skpage": if (a.Length > 1 && int.TryParse(a[1], out n)) { int pg; skPage.TryGetValue(p.userID, out pg); skPage[p.userID] = Math.Max(0, pg + n); skPop.Remove(p.userID); SkDraw(p, tc); } return;
                case "wp": if (config.WpEnabled) { auMsg.Remove(AuId(tc)); WpStartJob(p, tc); } return;
                case "wpstop": { WpJob j; if (wpJobs.TryGetValue(AuId(tc), out j)) WpEndJob(j, null); } return;
            }
        }

        // ---------------- the panel ----------------

        // placed on the panel, measured from its top-left in 1080p pixels
        private static CuiRectTransformComponent AuR(float x, float y, float w, float h) => new CuiRectTransformComponent
        { AnchorMin = "0 1", AnchorMax = "0 1", OffsetMin = $"{F(x * AuK)} {F(-(y + h) * AuK)}", OffsetMax = $"{F((x + w) * AuK)} {F(-y * AuK)}" };
        private void AuBox(CuiElementContainer c, string parent, string hex, float x, float y, float w, float h, float fade = 0f) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { Color = Hex(hex), FadeIn = fade }, AuR(x, y, w, h) } });
        private void AuPic(CuiElementContainer c, string parent, string file, float x, float y, float w, float h, float fade = 0f)
        { var r = Raw(file); r.FadeIn = fade; c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { r, AuR(x, y, w, h) } }); }
        private void AuText(CuiElementContainer c, string parent, string text, float px, string color, float x, float y, float w, float h,
            TextAnchor align = TextAnchor.MiddleLeft, string font = FontBold, float fade = 0f) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiTextComponent { Text = text, FontSize = Mathf.Max(6, Mathf.RoundToInt(px * AuK)), Font = font, Align = align, Color = color, FadeIn = fade }, AuR(x, y, w, h) } });
        private void AuIcon(CuiElementContainer c, string parent, int itemId, float x, float y, float w, float h, float alpha = 1f) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { ItemId = itemId, Color = $"1 1 1 {F(alpha)}" }, AuR(x, y, w, h) } });
        private void AuHit(CuiElementContainer c, string parent, string cmd, float x, float y, float w, float h) =>
            c.Add(new CuiElement { Parent = parent, Name = CuiHelper.GetGuid(), Components = { new CuiButtonComponent { Command = cmd, Color = "0 0 0 0" }, AuR(x, y, w, h) } });
        // a picture button: its surface, its label, and a clear button over both
        private void AuBtn(CuiElementContainer c, string parent, string file, string label, float px, string color, string cmd, float x, float y, float w, float h)
        {
            AuPic(c, parent, file, x, y, w, h);
            AuText(c, parent, label, px, color, x, y, w, h, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(cmd)) AuHit(c, parent, cmd, x, y, w, h);
        }

        private void AuHide(BasePlayer p)
        {
            auViewing.Remove(p.userID);
            CuiHelper.DestroyUi(p, AuBg); CuiHelper.DestroyUi(p, AuUnder);
            UiForget(p, AuBg); SkHide(p);
        }
        private void AuRefresh(BuildingPrivlidge tc) { foreach (var kv in auViewing.ToList()) if (kv.Value == tc) { var p = BasePlayer.FindByID(kv.Key); if (p != null) AuDraw(p, tc); } }

        // the parts that don't change while the cupboard is open: the panel, the frame round Rust's slots, the title
        private void AuShow(BasePlayer p, BuildingPrivlidge tc)
        {
            CuiHelper.DestroyUi(p, AuBg); CuiHelper.DestroyUi(p, AuUnder);
            UiForget(p, AuBg);   // drawn from scratch
            const float fade = 0.1f;   // fades in with Rust's inventory screen
            var c = new CuiElementContainer();
            var screen = new CuiRectTransformComponent { AnchorMin = "0.5 0", AnchorMax = "0.5 0", OffsetMin = $"{F((AuPX - 960) * AuK)} {F((1080 - AuPY - AuPH) * AuK)}", OffsetMax = $"{F((AuPX + AuPW - 960) * AuK)} {F((1080 - AuPY) * AuK)}" };
            c.Add(new CuiElement { Parent = "Overlay", Name = AuBg, Components = { screen } });
            // the panel down to the slots, then the frame round them (edges and the gaps between slots, never the slots)
            float top = AuSY - AuPY, X0 = AuSX - AuPX, x1 = X0 + 6 * AuS + 5 * AuSG, y1 = top + 4 * AuS + 3 * AuSG;
            // the rounded frame: 6 wider than the panel all round, cut into four pieces so none lies over a slot
            const float E = 6;
            AuPic(c, AuBg, "au_frame_top.png", -E, -E, AuPW + 2 * E, top + E, fade);
            AuPic(c, AuBg, "au_frame_l.png", -E, top, X0 + E, y1 - top, fade);
            AuPic(c, AuBg, "au_frame_r.png", x1, top, AuPW - x1 + E, y1 - top, fade);
            AuPic(c, AuBg, "au_frame_bot.png", -E, y1, AuPW + 2 * E, AuPH - y1 + E, fade);
            for (var i = 1; i < 6; i++) AuBox(c, AuBg, AuPanel, X0 + i * (AuS + AuSG) - AuSG, top, AuSG, y1 - top, fade);
            for (var j = 1; j < 4; j++) AuBox(c, AuBg, AuPanel, X0, top + j * (AuS + AuSG) - AuSG, x1 - X0, AuSG, fade);
            // the top bar: logo, title, subtitle
            AuPic(c, AuBg, "logo.png", AuM, 14, 46, 46, fade);   // lined up with the cards' edges
            AuBox(c, AuBg, AuLine, 0, 74, AuPW, 1, fade);
            // behind the slots, in Rust's Under layer: Rust's inventory blur picks up what's under it, so an even dark area
            c.Add(new CuiElement { Parent = "Under", Name = AuUnder, Components = { new CuiImageComponent { Color = Hex(AuPanel) },   // just the slots' area (the frame's rounded corners stay clear)
                new CuiRectTransformComponent { AnchorMin = "0.5 0", AnchorMax = "0.5 0", OffsetMin = $"{F((AuSX - 960) * AuK)} {F((1080 - AuPY - y1) * AuK)}", OffsetMax = $"{F((AuPX + x1 - 960) * AuK)} {F((1080 - AuSY) * AuK)}" } } });
            AuDraw(p, tc, c);   // the cards go in the same message, so everything appears together
            CuiHelper.AddUi(p, c);
        }

        // the parts that change, each in its own layer: the four grade cards, the block count, upkeep, raid protection and
        // the cupboard heading. Only parts that look different are sent, so an upgrade only redraws its own card.
        private void AuDraw(BasePlayer p, BuildingPrivlidge tc, CuiElementContainer into = null)
        {
            if (p == null || tc == null || tc.IsDestroyed) return;
            var all = AuBlocks(tc); AuJob job; auJobs.TryGetValue(AuId(tc), out job); var disc = AuDiscount(p);
            UiSwap(p, AuBg, AuBg, AuBg + ".Top", (c, name) =>
            {   // the title and subtitle; BASE SKINS (none when wallpaper is off) opens the base skins panel over this one
                AuText(c, name, config.AuTitle, 26, ColNeon, AuM + 58, 10, 300, 32, TextAnchor.MiddleLeft, FontMarker);
                AuText(c, name, config.AuSubtitle, 13, ColMuted, AuM + 58, 40, 306, 20, TextAnchor.MiddleLeft, FontRegular);
                if (!config.WpEnabled) return;
                AuBtn(c, name, "au_buy_off.png", "BASE SKINS", 15, ColText, "cropcircles.cupboard tab 1", SkBtnX, 20, 170, 34);   // the raid protection BUY button's size, lined up with it
            }, into);
            for (var n = 0; n < 4; n++)
            {
                var i = n;
                UiSwap(p, AuBg, AuBg, AuBg + ".Card" + i, (c, name) =>
                {
                    float x = AuM + i * (AuCW + AuGap), y = AuCY, w = AuCW; var g = AuTargets[i];
                    var resId = ItemManager.FindItemDefinition(AuGradeRes[i])?.itemid ?? 0;
                    var nd = AuNeeded(g, all, disc); int cost; nd.Items.TryGetValue(resId, out cost); var have = AuHas(tc, resId);
                    var ok = nd.Items.All(kv => AuHas(tc, kv.Key) >= kv.Value); var mine = job != null && job.Grade == g;
                    AuPic(c, name, "au_card.png", x, y, w, AuCH);
                    AuText(c, name, AuGradeLabel[i], 15, ColText, x + 12, y + 8, 80, 20);
                    if (disc > 0 && nd.Blocks > 0) AuText(c, name, disc >= 100 ? "FREE" : "-" + disc + "%", 13, ColNeon, x + w - 62, y + 8, 50, 20, TextAnchor.MiddleRight);
                    if (resId != 0) AuIcon(c, name, resId, x + w / 2 - 20, y + 30, 40, 40, nd.Blocks > 0 || mine ? 1f : 0.4f);
                    if (mine)
                    {
                        AuText(c, name, "UPGRADING", 12, ColMuted, x, y + 74, w, 14, TextAnchor.MiddleCenter);
                        AuText(c, name, $"{job.Done} / {job.Total}", 22, ColText, x, y + 88, w, 24, TextAnchor.MiddleCenter);
                        AuBox(c, name, AuChip, x + 12, y + 116, w - 24, 6);
                        if (job.Done > 0) AuBox(c, name, "#9BE33A", x + 12, y + 116, (w - 24) * Mathf.Clamp01((float)job.Done / Math.Max(1, job.Total)), 6);
                        AuBtn(c, name, "au_btn_stop.png", "STOP", 15, ColBad, "cropcircles.cupboard stop", x + 10, y + 132, 114, 30);
                    }
                    else if (nd.Blocks == 0)
                    {   // nothing left below this grade
                        AuText(c, name, "ALL BLOCKS", 12, ColMuted, x, y + 74, w, 14, TextAnchor.MiddleCenter);
                        AuText(c, name, $"{AuGradeLabel[i]} OR BETTER", 14, ColMuted, x, y + 88, w, 24, TextAnchor.MiddleCenter);
                        AuBtn(c, name, "au_btn_off.png", "DONE", 15, ColNeon, null, x + 10, y + 132, 114, 30);
                    }
                    else
                    {
                        AuText(c, name, $"{nd.Blocks} BLOCKS", 12, ColMuted, x, y + 74, w, 14, TextAnchor.MiddleCenter);
                        AuText(c, name, "x" + cost.ToString("N0", CultureInfo.InvariantCulture), 22, ok ? ColText : ColBad, x, y + 88, w, 24, TextAnchor.MiddleCenter);
                        AuText(c, name, ok ? $"TC HAS {have.ToString("N0", CultureInfo.InvariantCulture)}" : $"SHORT BY {Math.Max(0, cost - have).ToString("N0", CultureInfo.InvariantCulture)}", 12, ok ? ColMuted : ColBad, x, y + 112, w, 14, TextAnchor.MiddleCenter);
                        if (!ok) AuBtn(c, name, "au_btn_off.png", "NOT ENOUGH", 13, ColBad, null, x + 10, y + 132, 114, 30);
                        else if (job != null || wpJobs.ContainsKey(AuId(tc))) AuBtn(c, name, "au_btn_off.png", "UPGRADE", 15, ColMuted, null, x + 10, y + 132, 114, 30);
                        else AuBtn(c, name, "au_btn.png", "UPGRADE", 15, ColOnGreen, "cropcircles.cupboard up " + i, x + 10, y + 132, 114, 30);
                    }
                }, into);
            }
            UiSwap(p, AuBg, AuBg, AuBg + ".Upkeep", (c, name) =>
            {
                // upkeep per 24 hours, and how long the cupboard's contents keep the base from decaying (Rust's own numbers)
                AuPic(c, name, "au_row.png", AuM, AuRowY, 554, 40);
                AuText(c, name, "UPKEEP / 24H", 13, ColText, AuM + 14, AuRowY, 110, 40);
                var up = new List<ItemAmount>(); float mins = 0;
                try { tc.CalculateUpkeepCostAmounts(up); mins = AuProtMinutes(tc); } catch { }
                float ux = AuM + 124;
                foreach (var u in up.Where(u => u.itemDef != null && u.amount > 0).Take(4))
                {
                    AuIcon(c, name, u.itemDef.itemid, ux, AuRowY + 9, 22, 22);
                    AuText(c, name, "x" + Mathf.CeilToInt(u.amount).ToString("N0", CultureInfo.InvariantCulture), 14, ColText, ux + 25, AuRowY, 44, 40);
                    ux += 68;
                }
                var lasts = mins > 0; var keep = TimeSpan.FromMinutes(mins);
                AuPic(c, name, lasts ? "au_chip_ok.png" : "au_chip_bad.png", AuM + 554 - 150, AuRowY + 6, 144, 28);
                AuText(c, name, lasts ? "LASTS " + RpTime(keep) : "DECAYING", 13, lasts ? ColNeon : ColBad, AuM + 554 - 150, AuRowY + 6, 144, 28, TextAnchor.MiddleCenter);
            }, into);
            if (config.RpEnabled) UiSwap(p, AuBg, AuBg, AuBg + ".Raid", (c, name) =>
            {
                // raid protection: bought here with SC, by the day
                float y = AuProtY, rx = AuM + 554 - 12 - 170; var left = RpLeft(tc); var on = left > TimeSpan.Zero;
                var f = Foundations(tc); var d = RpDaysOf(p); var price = RpPrice(f, d); var coins = CoinsOf(p);
                var full = left.TotalDays + d > config.RpMaxBanked + 0.0001;
                AuPic(c, name, "au_prot.png", AuM, y, 554, 98);
                AuPic(c, name, "au_shield.png", AuM + 12, y + 12, 40, 40);
                // the title with its status right after it, in one label (ON in green, OFF grey, a little smaller)
                AuText(c, name, $"RAID PROTECTION  <size={Mathf.RoundToInt(13 * AuK)}><color={(on ? "#9BE33A" : "#A99FB8")}>{(on ? $"ON · {RpTime(left)} LEFT" : "OFF")}</color></size>", 15, ColText, AuM + 62, y + 10, 300, 20);
                AuText(c, name, $"{f} FOUNDATIONS · {RpPrice(f, 1)} SC A DAY", 12, ColSoft, AuM + 62, y + 36, 290, 16);
                AuText(c, name, config.RpText, 12, ColMuted, AuM + 62, y + 54, 290, 16, TextAnchor.MiddleLeft, FontRegular);
                AuText(c, name, $"YOU HAVE {coins} SC", 12, ColMuted, AuM + 62, y + 72, 290, 14);
                AuBtn(c, name, "au_sq.png", "-", 18, ColText, "cropcircles.cupboard days -1", rx, y + 12, 28, 28);
                AuPic(c, name, "au_days.png", rx + 32, y + 12, 106, 28);
                AuText(c, name, d == 1 ? "1 DAY" : $"{d} DAYS", 14, ColText, rx + 32, y + 12, 106, 28, TextAnchor.MiddleCenter);
                AuBtn(c, name, "au_sq.png", "+", 18, ColText, "cropcircles.cupboard days 1", rx + 142, y + 12, 28, 28);
                if (full) AuBtn(c, name, "au_buy_off.png", $"MAX {config.RpMaxBanked} DAYS", 14, ColMuted, null, rx, y + 50, 170, 34);
                else if (coins < price) AuBtn(c, name, "au_buy_off.png", $"NEED {price} SC", 15, ColBad, null, rx, y + 50, 170, 34);
                else AuBtn(c, name, "au_buy.png", $"BUY · {price} SC", 15, ColOnGreen, "cropcircles.cupboard buy", rx, y + 50, 170, 34);
            }, into);
            UiSwap(p, AuBg, AuBg, AuBg + ".Head", (c, name) =>
            {
                // the cupboard heading, over Rust's slots
                string msg; auMsg.TryGetValue(AuId(tc), out msg);
                var used = tc.inventory == null ? 0 : tc.inventory.itemList.Count(i => i.position < 24);
                AuText(c, name, "CUPBOARD", 15, ColText, AuM, 408, 200, 31);
                AuText(c, name, msg ?? $"{used} / 24 SLOTS", msg != null ? 12 : 13, msg != null ? ColBad : ColMuted, AuPW - AuM - 326, 408, 326, 31, TextAnchor.MiddleRight);
            }, into);
            if (AuTabOf(p) == 1) SkDraw(p, tc, into);   // the base skins panel, when it's open
        }

        #endregion

        #region Pot grids (a large planter becomes a grid of plant pots)

        // Every large planter shows the pot grid icon. When one is placed it's taken away and a grid of single plant pots goes
        // in the same square, turned the
        // same way. The pots are a set: picking up any one picks up the whole set (they must all be empty) and gives the large
        // planter back, so one planter never turns into a pile of pots. Sets are kept in a data file through restarts.
        private Dictionary<ulong, List<ulong>> pgSets = new Dictionary<ulong, List<ulong>>();   // set: its pots
        private readonly Dictionary<ulong, ulong> pgOf = new Dictionary<ulong, ulong>();          // pot, tray, barrel: its set
        private Dictionary<ulong, List<ulong>> pgDeco = new Dictionary<ulong, List<ulong>>();     // set: its trays

        private void PgLoad()
        {
            pgSets = Interface.Oxide.DataFileSystem.ReadObject<Dictionary<ulong, List<ulong>>>(Name + "_PotGrids") ?? new Dictionary<ulong, List<ulong>>();
            pgOf.Clear();
            foreach (var kv in pgSets.ToList())
            {
                kv.Value.RemoveAll(id => BaseNetworkable.serverEntities.Find(new NetworkableId(id)) == null);
                if (kv.Value.Count == 0) { pgSets.Remove(kv.Key); continue; }
                foreach (var id in kv.Value) { pgOf[id] = kv.Key; PgNoGroundCheck(BaseNetworkable.serverEntities.Find(new NetworkableId(id)) as BaseEntity); }
            }
            pgKind = Interface.Oxide.DataFileSystem.ReadObject<Dictionary<ulong, string>>(Name + "_PotGridKind") ?? new Dictionary<ulong, string>();
            foreach (var k in pgKind.Keys.ToList()) if (!pgSets.ContainsKey(k)) pgKind.Remove(k);
            pgDeco = Interface.Oxide.DataFileSystem.ReadObject<Dictionary<ulong, List<ulong>>>(Name + "_PotGridDeco") ?? new Dictionary<ulong, List<ulong>>();
            foreach (var kv in pgDeco.ToList())
            {
                kv.Value.RemoveAll(id => BaseNetworkable.serverEntities.Find(new NetworkableId(id)) == null);
                if (kv.Value.Count == 0 || !pgSets.ContainsKey(kv.Key)) { pgDeco.Remove(kv.Key); continue; }
                foreach (var id in kv.Value) { pgOf[id] = kv.Key; PgNoGroundCheck(BaseNetworkable.serverEntities.Find(new NetworkableId(id)) as BaseEntity); }
            }
        }
        // every grid out: saucers taken away, each pot set down on the floor under it (plants stay in their pots)
        private bool pgRespawnAll;
        private int PgRespawnAll()
        {
            var done = 0;
            var ours = new HashSet<ulong>(pgOf.Keys);
            foreach (var key in pgSets.Keys.ToList())
            {
                PgKillDeco(key);
                foreach (var id in pgSets[key])
                {
                    var pot = BaseNetworkable.serverEntities.Find(new NetworkableId(id)) as BaseEntity; if (pot == null || pot.IsDestroyed) continue;
                    var at = pot.transform.position;
                    var floor = Physics.RaycastAll(at + Vector3.up * .5f, Vector3.down, 2f, LayerMask.GetMask("Construction", "Terrain", "World"))
                        .Where(h => { var e = h.GetEntity(); return e == null || e.net == null || !ours.Contains(e.net.ID.Value); }).OrderBy(h => h.distance).ToList();
                    if (floor.Count == 0) continue;
                    var y = floor[0].point.y + (PgOnWallpaper(at) ? config.PotGridWallpaperLift : 0f);
                    pot.transform.position = new Vector3(at.x, y, at.z);
                    pot.SendNetworkUpdateImmediate(); done++;
                }
            }
            PgSave();
            Puts($"Pot grids: saucers removed and {done} pots set down on the floor.");
            return done;
        }
        private void PgSave() { Interface.Oxide.DataFileSystem.WriteObject(Name + "_PotGrids", pgSets); Interface.Oxide.DataFileSystem.WriteObject(Name + "_PotGridDeco", pgDeco); Interface.Oxide.DataFileSystem.WriteObject(Name + "_PotGridKind", pgKind); }
        private Dictionary<ulong, string> pgKind = new Dictionary<ulong, string>();   // set: small or triangle (none = large)
        private string PgKind(ulong key) { string k; return pgKind.TryGetValue(key, out k) ? k : "large"; }
        private void PgKillDeco(ulong key)
        {
            List<ulong> d; if (!pgDeco.TryGetValue(key, out d)) return; pgDeco.Remove(key);
            foreach (var id in d) { pgOf.Remove(id); var e = BaseNetworkable.serverEntities.Find(new NetworkableId(id)) as BaseEntity; if (e != null && !e.IsDestroyed) e.Kill(); }
        }

        private static string PgPrefab(string item) => ItemManager.FindItemDefinition(item)?.GetComponent<ItemModDeployable>()?.entityPrefab?.resourcePath;
        private BaseEntity PgSpawn(string path, Vector3 at, Quaternion rot, ulong owner)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var e = GameManager.server.CreateEntity(path, at, rot) as BaseEntity; if (e == null) return null;
            e.OwnerID = owner; PgNoGroundCheck(e); e.Spawn(); PgNoGroundCheck(e); return e;
        }
        // Rust breaks a deployable that has nothing solid under it; the grid's pots sit on trays and the trays on each other's
        // spots, which Rust doesn't count as ground, so they'd shatter the moment they spawned. They're placed exactly, so
        // the check comes off (again after every restart, when Rust puts it back)
        private static void PgNoGroundCheck(BaseEntity e)
        {
            if (e == null) return;
            foreach (var c in e.GetComponents<GroundWatch>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (var c in e.GetComponents<DestroyOnGroundMissing>()) UnityEngine.Object.DestroyImmediate(c);
        }
        // which planters become pots: large (grid size x grid size), small (one row of 4), triangle (rows of 3, 2, 1)
        private string PgKindOf(PlanterBox planter)
        {
            if (planter == null) return null;
            if (config.PotGrid > 0 && planter.PrefabName == PgPrefab("planter.large")) return "large";
            if (config.PotGridSmall && planter.PrefabName == PgPrefab("planter.small")) return "small";
            if (config.PotGridTriangle && planter.PrefabName == PgPrefab("planter.triangle")) return "triangle";
            return null;
        }
        private static string PgItemOf(string kind) => kind == "small" ? "planter.small" : kind == "triangle" ? "planter.triangle" : "planter.large";
        // where each pot goes, across (x) and along (z) the planter, centred on the planter's middle
        private List<Vector2> PgLayout(string kind, float triStep = 0f)
        {
            var list = new List<Vector2>();
            if (kind == "small")
            {
                var step = Mathf.Clamp(config.PotGridSpan, 1f, 3f) / 4f;
                for (var i = 0; i < 4; i++) list.Add(config.PotGridSmallTurn ? new Vector2(0f, (i - 1.5f) * step) : new Vector2((i - 1.5f) * step, 0f));   // one row of 4
            }
            else if (kind == "triangle")
            {
                // rows across x, the point towards +z (the grid's turn is set from the planter's own shape); centred on the
                // average spot, which for rows of 3, 2, 1 is the middle of the triangle round them
                var step = triStep > 0f ? triStep : Mathf.Clamp(config.PotGridSpan, 1f, 3f) / 4f; var h = step * 0.866f;
                for (var r = 0; r < 3; r++) { var count = 3 - r; for (var i = 0; i < count; i++) list.Add(new Vector2((i - (count - 1) / 2f) * step, r * h)); }
                var avg = Vector2.zero; foreach (var v in list) avg += v; avg /= list.Count;
                for (var k = 0; k < list.Count; k++) list[k] -= avg;
                return list;
            }
            else
            {
                var n = Mathf.Clamp(config.PotGrid, 1, 9); var step = Mathf.Clamp(config.PotGridSpan, 1f, 3f) / n; var half = (n - 1) * step / 2f;
                for (var i = 0; i < n; i++) for (var j = 0; j < n; j++) list.Add(new Vector2(-half + i * step, -half + j * step));
            }
            // centred by the box round the pots, like the planter's own box (for a triangle that isn't the average spot)
            if (list.Count > 0)
            {
                var mid = new Vector2((list.Min(v => v.x) + list.Max(v => v.x)) / 2f, (list.Min(v => v.y) + list.Max(v => v.y)) / 2f);
                for (var k = 0; k < list.Count; k++) list[k] -= mid;
            }
            return list;
        }
        // a triangle planter: its own shape says where it points. The long side of its box is a side of the triangle; a
        // ray down near each end of the short side finds which end is wide (the base). The pots go in rows of 3, 2, 1
        // from the base to the point, spaced to fit inside it, centred on the middle of the triangle.
        private void PgTriangle(PlanterBox planter, ref Vector3 pos, ref Quaternion rot, ref float step)
        {
            var t = planter.transform; var b = planter.bounds;
            var alongX = b.size.x >= b.size.z;
            var side = alongX ? b.size.x : b.size.z; var high = alongX ? b.size.z : b.size.x;
            Vector3 baseAxis = alongX ? Vector3.right : Vector3.forward, upAxis = alongX ? Vector3.forward : Vector3.right;
            Func<float, bool> solid = sgn =>
            {
                var local = b.center + upAxis * (sgn * high * .38f) + baseAxis * (side * .3f); local.y = b.max.y + .5f;
                RaycastHit hit; return Physics.Raycast(t.TransformPoint(local), Vector3.down, out hit, b.size.y + 1.5f, LayerMask.GetMask("Deployed")) && hit.GetEntity() == planter;
            };
            var plus = solid(1f); var minus = solid(-1f);
            var point = plus && !minus ? -1f : 1f;   // the base is the end that's solid wide: the point is the other end
            if (config.PotGridTriangleFlip) point = -point;
            var dir = t.TransformDirection(upAxis * point); dir.y = 0f;
            if (dir.sqrMagnitude > .001f) rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            var centre = t.TransformPoint(b.center - upAxis * (point * high / 6f));   // the middle of the triangle is a third of the way up
            pos = new Vector3(centre.x, pos.y, centre.z);
            // rows of 3 spaced s fit a triangle of side 2s + 2 x 1.73 x the pot's radius (0.25 m); 15 cm for the rim
            step = Mathf.Clamp((side - .3f - .87f) / 2f, .5f, .9f);
            if (wtDebug) WtDbg($"triangle planter: side {side:0.00} m along {(alongX ? "x" : "z")}, wide end {(plus ? "+" : "")}{(minus ? "-" : "")} -> point {(point > 0 ? "+" : "-")}, pots {step:0.00} m apart");
        }

        // Rust lets a planter go down at any angle: the pots line up with the floor, foundation or roof under them instead
        // (a triangle in 30 degree steps, so an edge runs along a wall; square ones in 90 degree steps)
        private static Quaternion PgSnap(Vector3 pos, Quaternion rot, float steps)
        {
            RaycastHit hit;
            if (!Physics.Raycast(pos + Vector3.up * .5f, Vector3.down, out hit, 1.5f, LayerMask.GetMask("Construction"))) return rot;
            var b = hit.GetEntity() as BuildingBlock; if (b == null) return rot;
            var baseYaw = b.transform.eulerAngles.y; var yaw = rot.eulerAngles.y;
            var snapped = baseYaw + Mathf.Round(Mathf.DeltaAngle(baseYaw, yaw) / steps) * steps;
            return Quaternion.Euler(0f, snapped, 0f);
        }
        private void PgReplace(PlanterBox planter, string kind)
        {
            if (planter.GetParentEntity() != null) return;   // on a boat or train: leave it
            var path = PgPrefab("plantpot.single");
            if (string.IsNullOrEmpty(path)) { PrintWarning("Pot grids: Rust's single plant pot wasn't found; large planters stay as they are."); return; }
            // the middle of the planter's box (a triangle planter's pivot isn't its middle), at its base
            var t = planter.transform; var mid = t.TransformPoint(planter.bounds.center); var pos = new Vector3(mid.x, t.position.y, mid.z);
            var rot = PgSnap(pos, t.rotation, 90f); var owner = planter.OwnerID; var triStep = 0f;
            if (kind == "triangle") PgTriangle(planter, ref pos, ref rot, ref triStep);
            if (wtDebug) WtDbg($"pot grid from {planter.ShortPrefabName}: pivot {t.position}, box middle (local) {planter.bounds.center}, box size {planter.bounds.size}, turn {t.eulerAngles.y:0} -> {rot.eulerAngles.y:0}, step {triStep:0.00}");
            NextTick(() =>
            {
                if (planter == null || planter.IsDestroyed) return;
                planter.Kill();
                PgBuild(pos, rot, owner, kind, triStep);
            });
        }
        private void PgBuild(Vector3 pos, Quaternion rot, ulong owner, string kind = "large", float triStep = 0f)
        {
            if (PgOnWallpaper(pos)) pos += Vector3.up * config.PotGridWallpaperLift;   // wallpaper sits a little above the floor
            var path = PgPrefab("plantpot.single"); if (string.IsNullOrEmpty(path)) return;
            var spots = PgLayout(kind, triStep); var count = spots.Count; if (count == 0) return;
            {
                var deco = new List<ulong>();
                // trays: one under each pot (the config's item), centred, laid flat if asked; the pots sit on top
                var lift = 0f; var trayPath = string.IsNullOrEmpty(config.PotGridTray) ? null : PgPrefab(config.PotGridTray);
                var trays = new BaseEntity[count];
                if (!string.IsNullOrEmpty(config.PotGridTray) && trayPath == null) PrintWarning($"Pot grids: '{config.PotGridTray}' isn't a deployable item, so no trays.");
                if (trayPath != null)
                    for (var k = 0; k < count; k++)
                        {
                            var tray = PgSpawn(trayPath, pos, rot, owner); if (tray == null) continue;
                            var tr = config.PotGridTrayFlat ? rot * Quaternion.Euler(-90f, 0f, 0f) : config.PotGridTrayUpsideDown ? rot * Quaternion.Euler(180f, 0f, 0f) : rot;
                            var bc = tray.bounds.center; var bs = tray.bounds.size; var high = config.PotGridTrayFlat ? bs.z : bs.y;
                            var show = Mathf.Clamp(config.PotGridTrayHeight, .005f, high);   // sunk: only its top shows above the floor
                            if (config.PotGridPotsOnTray) lift = Mathf.Max(lift, show);
                            var target = pos + rot * new Vector3(spots[k].x, show - high / 2f, spots[k].y);
                            tray.transform.SetPositionAndRotation(target - tr * bc, tr);
                            tray.SendNetworkUpdateImmediate();
                            if (tray.net != null) deco.Add(tray.net.ID.Value);
                            trays[k] = tray;
                        }
                var set = new List<ulong>(); var pots = new List<BaseEntity>();
                for (var k = 0; k < count; k++)
                    {
                        var pot = PgSpawn(path, pos + rot * new Vector3(spots[k].x, trayPath != null ? lift + config.PotGridPotGap : 0f, spots[k].y), rot, owner);   // no saucers: on the floor
                        if (pot?.net == null) continue;
                        set.Add(pot.net.ID.Value); pots.Add(pot);
                        var tray = trays[k];   // attached to its pot: the game shows or hides them together
                        if (config.PotGridTrayAttach && tray != null && !tray.IsDestroyed) { tray.SetParent(pot, true, true); tray.SendNetworkUpdateImmediate(); }
                    }
                if (set.Count == 0) return;
                pgSets[set[0]] = set; foreach (var id in set) pgOf[id] = set[0];
                if (kind != "large") pgKind[set[0]] = kind;
                if (deco.Count > 0) { pgDeco[set[0]] = deco; foreach (var id in deco) pgOf[id] = set[0]; }
                PgSave();
            }
        }

        // is the floor, foundation or roof under this spot wallpapered on top?
        private bool PgOnWallpaper(Vector3 pos)
        {
            RaycastHit hit;
            if (!Physics.Raycast(pos + Vector3.up * .5f, Vector3.down, out hit, 1.5f, LayerMask.GetMask("Construction"))) return false;
            var b = hit.GetEntity() as BuildingBlock; if (b == null || WpIsWall(b.ShortPrefabName)) return false;
            // a ceiling skin in a floor tile's slot shows underneath, so it doesn't count
            var ceilings = new HashSet<ulong>((config.WpSkins ?? new List<WpSkin>()).Where(k => k != null).Select(k => k.CeilingId));
            for (var side = 0; side < 2; side++) { var on = WpOn(b, side); if (on != null && on.Value != 0 && !ceilings.Contains(on.Value)) return true; }
            return false;
        }
        private object CanPickupEntity(BasePlayer player, BaseEntity entity)
        {
            ulong key; List<ulong> set;
            if (entity?.net == null || !pgOf.TryGetValue(entity.net.ID.Value, out key) || !pgSets.TryGetValue(key, out set)) return null;
            var pots = set.Select(id => BaseNetworkable.serverEntities.Find(new NetworkableId(id)) as BaseEntity).Where(e => e != null && !e.IsDestroyed).ToList();
            if (pots.Any(e => e.children != null && e.children.Any(c => c is GrowableEntity)))
            { player.ChatMessage("Empty every pot in this set first: picking one up picks up the whole set, as one large planter."); return false; }
            foreach (var e in pots) { pgOf.Remove(e.net.ID.Value); e.Kill(); }
            var kind = PgKind(key); pgKind.Remove(key);
            pgSets.Remove(key); PgKillDeco(key); PgSave();
            var item = kind == "large" ? PgMakeItem(1) : ItemManager.CreateByName(PgItemOf(kind), 1);
            if (item != null) player.GiveItem(item, BaseEntity.GiveItemReason.PickedUp);
            return false;   // we did the pickup: the whole set, as one large planter
        }

        // ---- admins: /potgrid opens a panel to tune the grid; REBUILD re-lays the grid you're looking at ----
        private const string PgUi = "CropCircles.PotGridUi";
        private const float PgW = 470, PgH = 480;
        private readonly Dictionary<ulong, string> pgNote = new Dictionary<ulong, string>();
        [ChatCommand("potgrid")]
        private void ChatPotGrid(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            if (args != null && args.Length > 0 && args[0].ToLowerInvariant() == "respawn") { player.ChatMessage($"Pot grids: saucers removed and {PgRespawnAll()} pots set down on the floor."); return; }
            PgUiShow(player);
        }
        private void PgUiShow(BasePlayer p)
        {
            CuiHelper.DestroyUi(p, PgUi);
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Parent = "Overlay", Name = PgUi, Components = { new CuiRectTransformComponent { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = $"{F(-PgW / 2 * AuK)} {F(-PgH / 2 * AuK)}", OffsetMax = $"{F(PgW / 2 * AuK)} {F(PgH / 2 * AuK)}" }, new CuiNeedsCursorComponent() } });
            AuPic(c, PgUi, "sk_pop.png", 0, 0, PgW, PgH);
            AuPic(c, PgUi, "icon_potgrid.png", 16, 12, 48, 48);
            AuText(c, PgUi, "Pot Grids", 24, ColNeon, 74, 12, 300, 30, TextAnchor.MiddleLeft, FontMarker);
            AuText(c, PgUi, "Every change rebuilds the grid you're looking at", 13, ColMuted, 74, 40, 330, 20, TextAnchor.MiddleLeft, FontRegular);
            AuBtn(c, PgUi, "au_sq.png", "X", 16, ColText, "cropcircles.potgrid close", PgW - 16 - 28, 16, 28, 28);
            var n = config.PotGrid; var saucers = !string.IsNullOrEmpty(config.PotGridTray);
            var rows = new[]
            {
                new[] { "GRID SIZE", n <= 0 ? "OFF" : $"{n} x {n}  ({n * n} pots)", "size" },
                new[] { "FILL", $"{config.PotGridSpan:0.00} m  ({config.PotGridSpan / Math.Max(1, n):0.00} m apart)", "fill" },
                new[] { "SAUCER HEIGHT", $"{Mathf.RoundToInt(config.PotGridTrayHeight * 100)} cm", "height" },
                new[] { "POT HEIGHT", $"{Mathf.RoundToInt(config.PotGridPotGap * 100):+0;-0;0} cm", "pots" },
                new[] { "ON WALLPAPER", $"+{Mathf.RoundToInt(config.PotGridWallpaperLift * 100)} cm", "wplift" },
                new[] { "SAUCERS", saucers ? "ON" : "OFF", "saucers" },
            };
            for (var i = 0; i < rows.Length; i++)
            {
                float y = 76 + i * 50;
                AuBox(c, PgUi, "#2A2433", 16, y, PgW - 32, 42);   // solid row, the skins' purple
                AuText(c, PgUi, rows[i][0], 14, ColMuted, 30, y, 140, 42, TextAnchor.MiddleLeft);
                var toggle = rows[i][2] == "saucers";
                if (toggle)
                    AuBtn(c, PgUi, rows[i][1] == "ON" ? "au_btn_w.png" : "au_sq.png", rows[i][1], 14, rows[i][1] == "ON" ? ColOnGreen : ColText, "cropcircles.potgrid " + rows[i][2], PgW - 16 - 14 - 110, y + 6, 110, 30);
                else
                {
                    AuBtn(c, PgUi, "au_sq.png", "-", 18, ColText, "cropcircles.potgrid " + rows[i][2] + " -1", 170, y + 7, 28, 28);
                    AuText(c, PgUi, rows[i][1], 14, ColText, 204, y, PgW - 204 - 16 - 14 - 34, 42, TextAnchor.MiddleCenter);
                    AuBtn(c, PgUi, "au_sq.png", "+", 18, ColText, "cropcircles.potgrid " + rows[i][2] + " 1", PgW - 16 - 14 - 28, y + 7, 28, 28);
                }
            }
            string note; pgNote.TryGetValue(p.userID, out note);
            AuText(c, PgUi, note ?? "Look at a pot grid before opening this. Settings are saved and new grids use them.", 12, ColMuted, 16, PgH - 16 - 40, PgW - 32, 40, TextAnchor.MiddleLeft);
            CuiHelper.AddUi(p, c);
        }
        [ConsoleCommand("cropcircles.potgrid")]
        private void CcPotGrid(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); if (p == null || !IsAdmin(p)) return;
            var a = arg.Args == null ? new string[0] : arg.Args.Select(x => x.ToString()).ToArray();
            int d = 0; if (a.Length > 1) int.TryParse(a[1], out d);
            switch (a.Length > 0 ? a[0] : "")
            {
                case "close": CuiHelper.DestroyUi(p, PgUi); pgNote.Remove(p.userID); return;
                case "size": config.PotGrid = Mathf.Clamp(config.PotGrid + d, 0, 7); if (config.PotGrid == 1 || config.PotGrid == 2) config.PotGrid = d > 0 ? 3 : 0; break;
                case "fill": config.PotGridSpan = Mathf.Clamp((float)Math.Round(config.PotGridSpan + d * .05f, 2), 1.5f, 3f); break;
                case "height": config.PotGridTrayHeight = Mathf.Clamp((float)Math.Round(config.PotGridTrayHeight + d * .01f, 2), .01f, .3f); break;
                case "wplift": config.PotGridWallpaperLift = Mathf.Clamp((float)Math.Round(config.PotGridWallpaperLift + d * .01f, 2), 0f, .2f); break;
                case "pots": config.PotGridPotGap = Mathf.Clamp((float)Math.Round(config.PotGridPotGap + d * .01f, 2), -.3f, .3f); break;
                case "saucers": config.PotGridTray = string.IsNullOrEmpty(config.PotGridTray) ? "plantpot.single" : ""; break;
                default: return;
            }
            SaveConfig();
            pgNote[p.userID] = PgRebuild(p);   // every change shows on the grid under the crosshair
            PgUiShow(p);
        }
        // re-lays the grid under the admin's crosshair with the current settings (its pots must be empty)
        private string PgRebuild(BasePlayer p)
        {
            if (config.PotGrid <= 0 && !config.PotGridSmall && !config.PotGridTriangle) return "Saved. Pot grids are OFF: new planters stay planters.";
            RaycastHit hit;
            if (!Physics.Raycast(p.eyes.position, p.eyes.HeadForward(), out hit, 12f, LayerMask.GetMask("Deployed", "Construction", "Default")))
                return "Saved. You're not looking at a pot grid, so nothing was rebuilt.";
            var e = hit.GetEntity(); ulong key; List<ulong> set;
            if (e?.net == null || !pgOf.TryGetValue(e.net.ID.Value, out key) || !pgSets.TryGetValue(key, out set)) return "Saved. You're not looking at a pot grid, so nothing was rebuilt.";
            var pots = set.Select(id => BaseNetworkable.serverEntities.Find(new NetworkableId(id)) as BaseEntity).Where(x => x != null && !x.IsDestroyed).ToList();
            if (pots.Count == 0) return "That grid has no pots left.";
            if (pots.Any(x => x.children != null && x.children.Any(ch => ch is GrowableEntity))) return "Saved. That grid has plants in it, so it wasn't rebuilt.";
            var rot = pots[0].transform.rotation; var owner = pots[0].OwnerID;
            // the middle of the box round the pots, in the grid's own turn (as it was laid out)
            var o = pots[0].transform.position; var inv = Quaternion.Inverse(rot);
            var loc = pots.Select(x => inv * (x.transform.position - o)).ToList();
            var centre = o + rot * new Vector3((loc.Min(v => v.x) + loc.Max(v => v.x)) / 2f, 0f, (loc.Min(v => v.z) + loc.Max(v => v.z)) / 2f);
            // a triangle grid is centred on its average spot, at its own spacing
            var tAvg = Vector3.zero; foreach (var x in pots) tAvg += x.transform.position; tAvg /= pots.Count;
            var tStep = pots.Skip(1).Select(x => Vector3.Distance(x.transform.position, pots[0].transform.position)).DefaultIfEmpty(0f).Min();
            // the floor under the middle of the grid
            RaycastHit floor; var y = pots.Min(x => x.transform.position.y);
            foreach (var x in pots) { pgOf.Remove(x.net.ID.Value); x.Kill(); }
            var kind = PgKind(key); pgKind.Remove(key);
            pgSets.Remove(key); PgKillDeco(key);
            if (Physics.Raycast(centre + Vector3.up * .5f, Vector3.down, out floor, 2f, LayerMask.GetMask("Construction", "Terrain", "World"))) y = floor.point.y;
            var at = new Vector3(centre.x, y, centre.z);
            if (kind == "triangle") at = new Vector3(tAvg.x, at.y, tAvg.z);
            NextTick(() => PgBuild(at, rot, owner, kind, tStep));
            return "Saved and rebuilt the grid you're looking at.";
        }

        // ---- the whole grid as one planter: plant one pot and the rest fill; crop one and the rest are cropped ----
        private static bool pgFilling, pgHarvesting;
        private List<BaseEntity> PgPotsOf(BaseEntity pot)
        {
            ulong key; List<ulong> set;
            if (pot?.net == null || !pgOf.TryGetValue(pot.net.ID.Value, out key) || !pgSets.TryGetValue(key, out set) || !set.Contains(pot.net.ID.Value)) return null;
            return set.Select(id => BaseNetworkable.serverEntities.Find(new NetworkableId(id)) as BaseEntity).Where(e => e != null && !e.IsDestroyed).ToList();
        }
        private static bool PgHasPlant(BaseEntity pot) => pot.children != null && pot.children.Any(c => c is GrowableEntity && !c.IsDestroyed);
        private void PgFillAll(GrowableEntity first, BasePlayer player, string shortname, string name, int code)
        {
            if (first == null || first.IsDestroyed || player == null) return;
            var pot = first.GetParentEntity(); var pots = PgPotsOf(pot); if (pots == null) return;
            var offset = pot.transform.InverseTransformPoint(first.transform.position); var turn = Quaternion.Inverse(pot.transform.rotation) * first.transform.rotation;
            string strainKey; data.PlantStrains.TryGetValue(first.net.ID.Value, out strainKey);
            var genes = first.Genes != null ? GrowableGeneEncoding.EncodeGenesToInt(first.Genes) : 0;
            var planted = 0;
            pgFilling = true;
            try
            {
                foreach (var other in pots)
                {
                    if (other == pot || PgHasPlant(other)) continue;
                    // one matching seed or clone from the player: same item, same name, same genes
                    var item = player.inventory.containerBelt.itemList.Concat(player.inventory.containerMain.itemList).FirstOrDefault(i => i?.info != null && i.info.shortname == shortname && i.name == name && (i.instanceData?.dataInt ?? 0) == code && i.amount > 0);
                    if (item == null) break;
                    var e = GameManager.server.CreateEntity(first.PrefabName, other.transform.TransformPoint(offset), other.transform.rotation * turn) as GrowableEntity;
                    if (e == null) break;
                    e.OwnerID = player.userID;
                    e.SetParent(other, true, false);
                    e.Spawn();
                    if (e.Genes != null && genes != 0) { GrowableGeneEncoding.DecodeIntToGenes(genes, e.Genes); e.SendNetworkUpdate(); }
                    item.UseItem(1);
                    planted++;
                    if (e.net != null && !string.IsNullOrEmpty(strainKey))
                    {
                        data.PlantStrains[e.net.ID.Value] = strainKey; strainPlants[e.net.ID.Value] = e;
                        var st = StrainByKey(strainKey); var pe = e;
                        if (st != null) NextTick(() => { if (pe != null && !pe.IsDestroyed) ApplyGenes(pe, st); });
                    }
                }
            }
            catch (Exception ex) { PrintWarning("Pot grids: filling the grid stopped: " + ex.Message); }
            finally { pgFilling = false; }
            if (planted > 0) player.ChatMessage($"Planted {planted} more in the rest of the pot grid.");
        }
        // either hook can fire first (or both): the grid is cropped once, a moment later, from the pot that was picked
        private readonly Dictionary<ulong, float> pgCropAt = new Dictionary<ulong, float>();
        private void PgHarvestSoon(GrowableEntity plant, BasePlayer player)
        {
            var pot = plant?.GetParentEntity(); ulong key;
            if (pot?.net == null || !pgOf.TryGetValue(pot.net.ID.Value, out key)) return;
            float last; var now = Time.realtimeSinceStartup;
            if (pgCropAt.TryGetValue(key, out last) && now - last < 1f) return;
            pgCropAt[key] = now;
            var pots = PgPotsOf(pot); var keep = pot;
            timer.Once(.2f, () => PgHarvestAll(keep, pots, plant, player));
        }
        // a plant appeared in a grid pot (planted by hand, from the hold-E wheel, or any other way): fill the other pots
        // from the nearest player's matching seeds or clones
        private readonly Dictionary<ulong, float> pgFillAt = new Dictionary<ulong, float>();
        private void PgPlanted(GrowableEntity plant)
        {
            if (plant == null || plant.IsDestroyed || plant.net == null || pgFilling) return;
            var pot = plant.GetParentEntity(); ulong key;
            if (pot?.net == null || !pgOf.TryGetValue(pot.net.ID.Value, out key) || PgPotsOf(pot) == null) return;
            float last; var now = Time.realtimeSinceStartup;
            if (pgFillAt.TryGetValue(key, out last) && now - last < 1f) return;   // one fill at a time per grid
            pgFillAt[key] = now;
            var who = BasePlayer.activePlayerList.Where(p => p != null && p.IsAlive() && (p.transform.position - pot.transform.position).sqrMagnitude < 6f * 6f)
                .OrderBy(p => (p.transform.position - pot.transform.position).sqrMagnitude).FirstOrDefault();
            if (who == null) return;
            var genes = plant.Genes != null ? GrowableGeneEncoding.EncodeGenesToInt(plant.Genes) : 0;
            Func<Item, bool> grows = i => i?.info != null && i.info.GetComponent<ItemModDeployable>()?.entityPrefab?.resourcePath == plant.PrefabName;
            var items = who.inventory.containerBelt.itemList.Concat(who.inventory.containerMain.itemList).Where(grows).ToList();
            var match = items.FirstOrDefault(i => (i.instanceData?.dataInt ?? 0) == genes && genes != 0) ?? items.FirstOrDefault();
            if (match == null) return;
            PgFillAll(plant, who, match.info.shortname, match.name, match.instanceData?.dataInt ?? 0);
        }
        private void PgHarvestAll(BaseEntity pot, List<BaseEntity> pots, GrowableEntity first, BasePlayer player)
        {
            if (player == null || pots == null) return;
            var pick = typeof(GrowableEntity).GetMethods(AuFlags).FirstOrDefault(m => m.Name == "PickFruit" && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType == typeof(BasePlayer));
            if (pick == null) { PrintWarning("Pot grids: Rust's harvest method wasn't found, so only one pot was cropped."); return; }
            var done = 0;
            pgHarvesting = true;
            try
            {
                foreach (var other in pots)
                {
                    if (other.children == null) continue;
                    foreach (var g in other.children.OfType<GrowableEntity>().ToList())
                    {
                        if (g == null || g.IsDestroyed || (first != null && g == first) || g.State != PlantProperties.State.Ripe || (g.net != null && budIds.Contains(g.net.ID.Value))) continue;
                        var args = new object[pick.GetParameters().Length]; args[0] = player;
                        for (var k = 1; k < args.Length; k++) { var pt = pick.GetParameters()[k]; args[k] = pt.HasDefaultValue ? pt.DefaultValue : (pt.ParameterType.IsValueType ? Activator.CreateInstance(pt.ParameterType) : null); }
                        pick.Invoke(g, args); done++;
                    }
                }
            }
            catch (Exception ex) { PrintWarning("Pot grids: cropping the grid stopped: " + (ex.InnerException ?? ex).Message); }
            finally { pgHarvesting = false; }
            if (done > 0) player.ChatMessage($"Cropped {done} more from the rest of the pot grid.");
        }

        // clones taken from one pot in a grid: the same for every other plant in the grid that can be cloned
        private static bool pgCloning;
        private readonly Dictionary<ulong, float> pgCloneAt = new Dictionary<ulong, float>();
        private void PgCloneSoon(GrowableEntity plant, BasePlayer player)
        {
            var pot = plant?.GetParentEntity(); ulong key;
            if (pot?.net == null || !pgOf.TryGetValue(pot.net.ID.Value, out key)) return;
            float last; var now = Time.realtimeSinceStartup;
            if (pgCloneAt.TryGetValue(key, out last) && now - last < 1f) return;
            pgCloneAt[key] = now;
            var pots = PgPotsOf(pot);
            timer.Once(.2f, () => PgCloneAll(pots, plant, player));
        }
        private void PgCloneAll(List<BaseEntity> pots, GrowableEntity first, BasePlayer player)
        {
            if (player == null || pots == null) return;
            var take = typeof(GrowableEntity).GetMethods(AuFlags).FirstOrDefault(m => m.Name == "TakeClones" && m.GetParameters().Length >= 1 && m.GetParameters()[0].ParameterType == typeof(BasePlayer));
            if (take == null) { PrintWarning("Pot grids: Rust's clone method wasn't found, so only one pot was cloned."); return; }
            var can = typeof(GrowableEntity).GetMethods(AuFlags).FirstOrDefault(m => m.Name == "CanClone" && m.GetParameters().Length == 0 && m.ReturnType == typeof(bool));
            var done = 0;
            pgCloning = true;
            try
            {
                foreach (var other in pots)
                {
                    if (other == null || other.IsDestroyed || other.children == null) continue;
                    foreach (var g in other.children.OfType<GrowableEntity>().ToList())
                    {
                        if (g == null || g.IsDestroyed || g == first || (g.net != null && budIds.Contains(g.net.ID.Value))) continue;
                        try { if (can != null && !(bool)can.Invoke(g, null)) continue; } catch { continue; }
                        var args = new object[take.GetParameters().Length]; args[0] = player;
                        for (var k = 1; k < args.Length; k++) { var pt = take.GetParameters()[k]; args[k] = pt.HasDefaultValue ? pt.DefaultValue : (pt.ParameterType.IsValueType ? Activator.CreateInstance(pt.ParameterType) : null); }
                        try { take.Invoke(g, args); done++; } catch (Exception ex) { PrintWarning("Pot grids: clone failed: " + (ex.InnerException ?? ex).Message); }
                    }
                }
            }
            finally { pgCloning = false; }
            if (done > 0) player.ChatMessage($"Took clones from {done} more plants in the pot grid.");
        }

        // every large planter item shows the pot grid icon (in inventories, boxes and loot; Rust's crafting menu keeps its own)
        private bool PgIsItem(Item item) => config.PotGrid > 0 && item?.info != null && item.info.shortname == "planter.large";
        private Item PgMakeItem(int amount)
        {
            var item = ItemManager.CreateByName("planter.large", Math.Max(1, amount)); if (item == null) return null;
            uint crc; if (iconCrc.TryGetValue("potgrid", out crc)) SetItemIcon(item, crc);
            return item;
        }
        private void PgForget(ulong id)
        {
            ulong key; if (!pgOf.TryGetValue(id, out key)) return;
            pgOf.Remove(id); List<ulong> set, d;
            if (pgDeco.TryGetValue(key, out d) && d.Remove(id)) return;   // a tray or the barrel went: the pots stay
            if (pgSets.TryGetValue(key, out set)) { set.Remove(id); if (set.Count == 0) { pgSets.Remove(key); NextTick(() => PgKillDeco(key)); } }
        }

        #endregion

        #region Skin box (/skin)

        // /skin opens a panel in the cupboard panel's style, in the middle of the screen: the player's items that have more
        // than one look, and the looks of the one picked. The looks are Rust's own, the Crop Circles skin (the default skins
        // above) and the config's extra Workshop skins. Only Workshop items: approved store skins are never offered.
        private const string SbUi = "CropCircles.SkinBox", PermSkin = "cropcircles.skin";
        private const float SbPW = 574, SbPH = 816, SbX0 = 11, SbS = 87, SbSG = 6, SbItemsY = 112, SbSkinsY = 526;
        private const int SbCols = 6, SbItemRows = 4, SbSkinRows = 3;
        private class SbState { public ulong Item; public int Page; }
        private readonly Dictionary<ulong, SbState> sbOpen = new Dictionary<ulong, SbState>();
        private HashSet<ulong> sbStock = new HashSet<ulong>();   // items set to Rust's own look: the default skin isn't put back on them

        private void SbInit()
        {
            permission.RegisterPermission(PermSkin, this);
            sbStock = Interface.Oxide.DataFileSystem.ReadObject<HashSet<ulong>>(Name + "_SkinBox") ?? new HashSet<ulong>();
        }
        private void SbSave() => Interface.Oxide.DataFileSystem.WriteObject(Name + "_SkinBox", sbStock);
        private void SbUnload() { foreach (var p in BasePlayer.activePlayerList) CuiHelper.DestroyUi(p, SbUi); sbOpen.Clear(); SbSave(); }

        private List<ulong> SbLooks(string shortname)
        {
            var list = new List<ulong> { 0 };
            var ours = DefaultItemSkin(shortname); if (ours != 0) list.Add(ours);
            List<ulong> more;
            if (config.SbSkins != null && config.SbSkins.TryGetValue(shortname, out more) && more != null)
                foreach (var s in more) if (s != 0 && !list.Contains(s)) list.Add(s);
            return list;
        }
        private IEnumerable<Item> SbAll(BasePlayer p) => new[] { p.inventory.containerBelt, p.inventory.containerMain, p.inventory.containerWear }
            .Where(c => c?.itemList != null).SelectMany(c => c.itemList.OrderBy(i => i.position));
        private List<Item> SbItems(BasePlayer p) => SbAll(p).Where(i => i?.info != null && SbLooks(i.info.shortname).Count > 1).ToList();

        [ChatCommand("skin")]
        private void ChatSkin(BasePlayer p, string command, string[] args)
        {
            if (!config.SbEnabled) { p.ChatMessage("The skin box is off on this server."); return; }
            if (config.SbNeedPermission && !IsAdmin(p) && !permission.UserHasPermission(p.UserIDString, PermSkin)) { p.ChatMessage("You need the cropcircles.skin permission."); return; }
            if (p.IsDead() || p.IsSleeping() || p.inventory == null) return;
            var items = SbItems(p); var held = p.GetActiveItem();   // starts on the item in hand, if it has skins
            var st = new SbState { Item = held != null && items.Contains(held) ? held.uid.Value : items.Count > 0 ? items[0].uid.Value : 0 };
            sbOpen[p.userID] = st; SbDraw(p);
        }
        private void SbClose(BasePlayer p) { if (p == null) return; sbOpen.Remove(p.userID); CuiHelper.DestroyUi(p, SbUi); }

        [ConsoleCommand("cropcircles.skin")]
        private void CcSkin(ConsoleSystem.Arg arg)
        {
            var p = arg.Player(); SbState st; if (p == null || arg.Args == null || arg.Args.Length == 0 || !sbOpen.TryGetValue(p.userID, out st)) return;
            var a = arg.Args.Select(x => x.ToString()).ToArray(); ulong v; int n;   // as text, like the cupboard's commands (switch needs strings)
            switch (a[0])
            {
                case "close": SbClose(p); return;
                case "pick": if (a.Length > 1 && ulong.TryParse(a[1], out v)) { st.Item = v; st.Page = 0; SbDraw(p); } return;
                case "page": if (a.Length > 1 && int.TryParse(a[1], out n)) { st.Page = Math.Max(0, st.Page + n); SbDraw(p); } return;
                case "set":
                    if (a.Length > 1 && ulong.TryParse(a[1], out v))
                    {
                        var it = SbAll(p).FirstOrDefault(i => i.uid.Value == st.Item);
                        if (it?.info != null && SbLooks(it.info.shortname).Contains(v)) SbApply(p, it, v);
                        SbDraw(p);
                    }
                    return;
            }
        }
        private void SbApply(BasePlayer p, Item it, ulong skin)
        {
            if (it.skin == skin) return;
            it.skin = skin;
            var held = it.GetHeldEntity(); if (held != null) { held.skinID = skin; held.SendNetworkUpdate(); }   // a weapon in hand changes too
            it.MarkDirty();
            var stock = skin == 0 && DefaultItemSkin(it.info.shortname) != 0;
            if (stock ? sbStock.Add(it.uid.Value) : sbStock.Remove(it.uid.Value)) SbSave();
            if (it.parent == p.inventory.containerWear) p.SendNetworkUpdate();   // worn clothing: redrawn for everyone
        }
        private string SbLookName(string shortname, ulong skin) => skin == 0 ? "RUST" : skin == DefaultItemSkin(shortname) ? "CROP CIRCLES" : "WORKSHOP";

        private void SbDraw(BasePlayer p)
        {
            SbState st; if (p == null || !sbOpen.TryGetValue(p.userID, out st)) return;
            CuiHelper.DestroyUi(p, SbUi);
            var c = new CuiElementContainer();
            c.Add(new CuiElement { Parent = "Overlay", Name = SbUi, Components = { new CuiRectTransformComponent { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5",
                OffsetMin = $"{F(-SbPW / 2 * AuK)} {F(-SbPH / 2 * AuK)}", OffsetMax = $"{F(SbPW / 2 * AuK)} {F(SbPH / 2 * AuK)}" }, new CuiNeedsCursorComponent() } });
            const float E = 6;   // the cupboard panel's rounded frame, whole (nothing of Rust's under this one)
            AuPic(c, SbUi, "sb_frame.png", -E, -E, SbPW + 2 * E, SbPH + 2 * E);
            AuPic(c, SbUi, "logo.png", AuM, 14, 46, 46);
            AuText(c, SbUi, config.SbTitle, 26, ColNeon, AuM + 58, 10, 300, 32, TextAnchor.MiddleLeft, FontMarker);
            AuText(c, SbUi, config.SbSubtitle, 14, ColMuted, AuM + 58, 40, 330, 20, TextAnchor.MiddleLeft, FontRegular);
            AuBtn(c, SbUi, "au_sq.png", "X", 16, ColText, "cropcircles.skin close", SbPW - AuM - 28, 23, 28, 28);
            AuBox(c, SbUi, AuLine, 0, 74, SbPW, 1);

            // the player's items with skins (belt, then backpack, then what they wear)
            var items = SbItems(p); var it = items.FirstOrDefault(i => i.uid.Value == st.Item);
            if (it == null && items.Count > 0) { it = items[0]; st.Item = it.uid.Value; st.Page = 0; }
            AuText(c, SbUi, "YOUR ITEMS", 15, ColText, AuM, 80, 200, 28);
            AuText(c, SbUi, $"{items.Count} WITH SKINS", 13, ColMuted, SbPW - AuM - 200, 80, 200, 28, TextAnchor.MiddleRight);
            if (items.Count == 0) AuText(c, SbUi, "NOTHING YOU CARRY HAS SKINS", 14, ColMuted, SbX0, SbItemsY, SbCols * (SbS + SbSG) - SbSG, SbItemRows * (SbS + SbSG) - SbSG, TextAnchor.MiddleCenter);
            for (var k = 0; k < Math.Min(items.Count, SbCols * SbItemRows); k++)
            {
                var i = items[k]; float x = SbX0 + k % SbCols * (SbS + SbSG), y = SbItemsY + k / SbCols * (SbS + SbSG);
                AuPic(c, SbUi, i == it ? "sb_tile_on.png" : "sb_tile.png", x, y, SbS, SbS);
                c.Add(new CuiElement { Parent = SbUi, Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { ItemId = i.info.itemid, SkinId = i.skin }, AuR(x + 12, y + 12, 63, 63) } });
                if (i.amount > 1) AuText(c, SbUi, "x" + i.amount.ToString("N0", CultureInfo.InvariantCulture), 12, ColText, x, y + 66, SbS - 6, 18, TextAnchor.MiddleRight);
                AuHit(c, SbUi, "cropcircles.skin pick " + i.uid.Value, x, y, SbS, SbS);
            }
            AuBox(c, SbUi, AuLine, 0, 488, SbPW, 1);

            // the looks of the picked item, the one it has framed in green
            AuText(c, SbUi, it == null ? "SKINS" : "SKINS · " + it.info.displayName.english.ToUpper(), 15, ColText, AuM, 494, 360, 28);
            if (it == null) { CuiHelper.AddUi(p, c); return; }
            var looks = SbLooks(it.info.shortname); const int per = SbCols * SbSkinRows;
            var pages = (looks.Count + per - 1) / per; st.Page = Mathf.Clamp(st.Page, 0, pages - 1);
            if (pages > 1)
            {
                float rx = SbPW - AuM - 28;
                AuBtn(c, SbUi, "au_sq.png", ">", 16, ColText, "cropcircles.skin page 1", rx, 494, 28, 28);
                AuText(c, SbUi, $"{st.Page + 1} / {pages}", 13, ColMuted, rx - 70, 494, 66, 28, TextAnchor.MiddleCenter);
                AuBtn(c, SbUi, "au_sq.png", "<", 16, ColText, "cropcircles.skin page -1", rx - 102, 494, 28, 28);
            }
            else AuText(c, SbUi, looks.Count + " SKINS", 13, ColMuted, SbPW - AuM - 200, 494, 200, 28, TextAnchor.MiddleRight);
            for (var k = 0; k < per && st.Page * per + k < looks.Count; k++)
            {
                var s = looks[st.Page * per + k]; float x = SbX0 + k % SbCols * (SbS + SbSG), y = SbSkinsY + k / SbCols * (SbS + SbSG);
                AuPic(c, SbUi, s == it.skin ? "sb_tile_on.png" : "sb_tile.png", x, y, SbS, SbS);
                c.Add(new CuiElement { Parent = SbUi, Name = CuiHelper.GetGuid(), Components = { new CuiImageComponent { ItemId = it.info.itemid, SkinId = s }, AuR(x + 16, y + 8, 55, 55) } });
                AuText(c, SbUi, SbLookName(it.info.shortname, s), 12, s == it.skin ? ColNeon : ColMuted, x, y + 64, SbS, 16, TextAnchor.MiddleCenter);
                AuHit(c, SbUi, "cropcircles.skin set " + s, x, y, SbS, SbS);
            }
            CuiHelper.AddUi(p, c);
        }

        #endregion

        #region Test bench (admins)

        private bool IsAdmin(BasePlayer player) => player != null && (player.IsAdmin || permission.UserHasPermission(player.UserIDString, PermAdmin));

        // /ccicontest [strain]: gives one strain clone and 5 sticks carrying the same picture, then reports what the
        // server set. If the sticks show it but the clone doesn't, Rust ignores pictures on clones; if neither does,
        // the picture isn't reaching the game.
        // ---- Aim recording (admin) ----
        // Numbers every moment on screen and logs where the crosshair line passes each nearby plant. A screen recording
        // shows the same numbers and whether Rust's plant panel is open, so the two can be lined up to copy Rust's rule.
        private readonly Dictionary<ulong, Timer> hitTests = new Dictionary<ulong, Timer>();
        private const string HitUi = "CropCircles.HitTest";

        // /ccwhy (admin): look at a plant and type it. Says what the crosshair line hits first and whether the label would
        // show, with the item in your hand, so you can tell which items (or things in the way) stop the plant label.
        [ChatCommand("ccwhy")]
        private void ChatWhy(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            var item = player.GetActiveItem();
            var heldEnt = player.GetHeldEntity();
            var lines = new List<string> { $"Holding: <color=#9BE33A>{(item == null ? "nothing" : item.info.shortname)}</color>{(heldEnt != null ? " (" + heldEnt.GetType().Name + ")" : "")}{(HeldHidesLabel(player) ? " · <color=#FF8A8A>hides the label</color>" : "")}" };
            var hits = Physics.RaycastAll(player.eyes.HeadRay(), config.AimRange, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            var n = 0;
            foreach (var hit in hits)
            {
                if (n++ >= 6) break;
                var ent = hit.GetEntity();
                var layer = hit.collider != null ? LayerMask.LayerToName(hit.collider.gameObject.layer) : "?";
                var what = ent != null ? ent.ShortPrefabName : (hit.collider != null ? hit.collider.name : "?");
                var note = OwnedBy(ent, player) ? " (yours, skipped)" : hit.collider != null && hit.collider.isTrigger ? " (trigger, skipped)" : "";
                lines.Add($"{hit.distance:0.00} m  {what}  [{layer}]{note}");
            }
            if (hits.Length == 0) lines.Add("The line hits nothing.");
            var plant = PlantUnderCrosshair(player);
            lines.Add(plant != null ? "<color=#9BE33A>Label would show</color>" : "<color=#FF8A8A>Label would NOT show</color>");
            var msg = string.Join("\n", lines);
            player.ChatMessage(msg);
            Puts($"ccwhy {player.displayName}: " + msg.Replace("\n", " | "));
        }

        [ChatCommand("cchit")]
        private void ChatHit(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) return;
            Timer t;
            if (hitTests.TryGetValue(player.userID, out t))
            {
                t?.Destroy(); hitTests.Remove(player.userID);
                CuiHelper.DestroyUi(player, HitUi);
                player.ChatMessage("Recording stopped. Send me the video and today's cropcircles_aim file from oxide/logs/CropCircles (Carbon: carbon/logs).");
                return;
            }
            var tick = 0;
            LogToFile("aim", $"--- start {DateTime.Now:HH:mm:ss} --- tick | plant | stage | eye-to-stem m | along line m | gap to stem m | height on stem m | blocked at m | blocked by", this);
            hitTests[player.userID] = timer.Every(0.1f, () =>
            {
                if (player == null || !player.IsConnected) return;
                tick++;
                var origin = player.eyes.position;
                var dir = player.eyes.HeadForward().normalized;

                var blockedAt = float.MaxValue;
                var blockedBy = "-";
                var hits = Physics.RaycastAll(new Ray(origin, dir), 6f, ~0, QueryTriggerInteraction.Collide);
                Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
                foreach (var hit in hits)
                {
                    var ent = hit.GetEntity();
                    if (ent == player || ent is GrowableEntity) continue;
                    if (hit.collider == null || hit.collider.isTrigger || hit.collider.gameObject.layer == PreventBuildingLayer) continue;
                    blockedAt = hit.distance;
                    blockedBy = ent != null ? ent.ShortPrefabName : hit.collider.name;
                    break;
                }

                foreach (var plant in PlantsNear(origin, 6f))
                {
                    if (plant?.net == null || budIds.Contains(plant.net.ID.Value)) continue;
                    var a = plant.transform.position;
                    // closest approach between the crosshair line and the stem (base up to 2 m)
                    var seg = Vector3.up * 2f;
                    var w0 = origin - a;
                    float bb = Vector3.Dot(dir, seg), cc = 4f, dd = Vector3.Dot(dir, w0), ee = Vector3.Dot(seg, w0);
                    var denom = cc - bb * bb;
                    var u = denom < 1e-5f ? Mathf.Clamp01(ee / cc) : Mathf.Clamp01((ee - bb * dd) / denom);
                    var along = Vector3.Dot(a + seg * u - origin, dir);
                    if (along < 0f) continue;
                    var gap = Vector3.Distance(origin + dir * along, a + seg * u);
                    if (gap > 1f) continue;
                    LogToFile("aim", $"{tick} | {plant.net.ID.Value} | {plant.State} | {Vector3.Distance(origin, a):F2} | {along:F2} | {gap:F3} | {u * 2f:F2} | {(blockedAt == float.MaxValue ? "none" : blockedAt.ToString("F2"))} | {blockedBy}", this);
                }

                CuiHelper.DestroyUi(player, HitUi);
                var ui = new CuiElementContainer();
                ui.Add(new CuiPanel { Image = { Color = "0 0 0 1" }, RectTransform = { AnchorMin = "0 1", AnchorMax = "0 1", OffsetMin = "20 -90", OffsetMax = "260 -30" } }, "Overlay", HitUi);
                ui.Add(new CuiLabel { Text = { Text = $"TICK {tick}", FontSize = 30, Align = TextAnchor.MiddleCenter, Color = "1 1 1 1" }, RectTransform = { AnchorMin = "0 0", AnchorMax = "1 1" } }, HitUi);
                CuiHelper.AddUi(player, ui);
            });
            player.ChatMessage("Recording. Sweep slowly on and off plants, then type /cchit again.");
        }

        [ChatCommand("ccicontest")]
        private void CmdIconTest(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) return;
            var strain = StrainByKey(args.Length > 0 ? args[0] : "og") ?? config.Strains.FirstOrDefault();
            if (strain == null) return;
            uint crc = 0;
            if (!iconCrc.TryGetValue(strain.Key, out crc)) { player.ChatMessage($"{strain.Name}'s icon {strain.Icon} isn't loaded - check the server console."); return; }
            var clone = CreateCloneItem(strain, 1);
            var sticks = ItemManager.CreateByName("sticks", 5);
            if (sticks != null) SetItemIcon(sticks, crc);
            if (clone != null) player.GiveItem(clone);
            if (sticks != null) player.GiveItem(sticks);
            var member = IconMember();
            var msg = $"Icon test: picture {crc}, field {member?.Name ?? "none"}, clone has {(clone != null ? GetItemIcon(clone) : 0)}, sticks have {(sticks != null ? GetItemIcon(sticks) : 0)}.";
            player.ChatMessage(msg);
            Puts(msg);
            var uints = typeof(Item).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(uint) || f.FieldType == typeof(ulong)).Select(f => f.Name + "=" + f.GetValue(clone));
            Puts("Clone number fields: " + string.Join(", ", uints));
            // Every Item member that mentions image/icon/sprite, to spot the one the game draws from.
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
            var named = typeof(Item).GetMembers(all).Where(m => System.Text.RegularExpressions.Regex.IsMatch(m.Name, "image|icon|sprite", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                .Select(m => m.MemberType + " " + m.Name).Distinct();
            Puts("Item members about pictures: " + string.Join(", ", named));
            // Show the stored picture in a small box for 10 seconds: if it appears here, the game can fetch it.
            var c = new CuiElementContainer();
            c.Add(new CuiPanel { Image = { Color = "0.1 0.08 0.14 0.95" }, RectTransform = { AnchorMin = "0.5 0.5", AnchorMax = "0.5 0.5", OffsetMin = "-90 -90", OffsetMax = "90 110" } }, "Overlay", "CropCircles.IconTest");
            c.Add(new CuiElement { Parent = "CropCircles.IconTest", Name = CuiHelper.GetGuid(), Components = { new CuiRawImageComponent { Png = crc.ToString() }, new CuiRectTransformComponent { AnchorMin = "0 0", AnchorMax = "1 1", OffsetMin = "10 10", OffsetMax = "-10 -30" } } });
            c.Add(new CuiLabel { Text = { Text = "STORED PICTURE TEST", FontSize = 12, Align = TextAnchor.MiddleCenter, Color = "1 1 1 1" }, RectTransform = { AnchorMin = "0 1", AnchorMax = "1 1", OffsetMin = "0 -26", OffsetMax = "0 0" } }, "CropCircles.IconTest");
            CuiHelper.DestroyUi(player, "CropCircles.IconTest");
            CuiHelper.AddUi(player, c);
            timer.Once(10f, () => { if (player != null && player.IsConnected) CuiHelper.DestroyUi(player, "CropCircles.IconTest"); });
        }

        [ChatCommand("cctest")]
        private void ChatTest(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            DrawTest(player);
        }

        private static string HexToCui(string hex)
        {
            Color col;
            return ColorUtility.TryParseHtmlString(hex, out col)
                ? $"{F(col.r)} {F(col.g)} {F(col.b)} 1"
                : "1 1 1 1";
        }

        private static readonly Dictionary<string, string> BudSwatch = new Dictionary<string, string>
        {
            { "red", "#E02938" }, { "blue", "#4773FA" }, { "green", "#B8F26B" }, { "yellow", "#FADB33" }, { "white", "#F7F7F0" }, { "black", "#2A1A33" }
        };

        private void DrawTest(BasePlayer player)
        {
            CuiHelper.DestroyUi(player, TestUi);
            // Rust scales CUI to a 1280x720 layout: keep this panel on the right half so the crosshair stays clear.
            const float w = 600f, h = 692f;
            const string g = "0.22 0.18 0.28 1";
            const string purple = "0.45 0.3 0.7 1";
            var c = new CuiElementContainer();
            c.Add(new CuiPanel
            {
                Image = { Color = "0.07 0.06 0.09 0.94" },
                RectTransform = { AnchorMin = "1 0.5", AnchorMax = "1 0.5", OffsetMin = $"{F(-w - 10)} {F(-h / 2)}", OffsetMax = $"-10 {F(h / 2)}" },
                CursorEnabled = true
            }, "Overlay", TestUi);

            string page;
            if (!testPage.TryGetValue(player.userID, out page)) page = "buds";
            Txt(c, TestUi, "Strain test bench", 18, FontBold, TextAnchor.MiddleLeft, ColNeon, 16, 8, 200, 28, h);
            Btn(c, TestUi, "cropcircles.test.page buds", 300, 8, 110, 28, h, "BUDS", page == "buds" ? "0.61 0.89 0.23 1" : g, 10, page == "buds" ? ColOnGreen : ColText);
            Btn(c, TestUi, "cropcircles.test.page dry", 414, 8, 120, 28, h, "DRY PLANT", page == "dry" ? "0.61 0.89 0.23 1" : g, 10, page == "dry" ? ColOnGreen : ColText);
            Btn(c, TestUi, "cropcircles.test.close", w - 44, 8, 30, 28, h, "X", "0.35 0.12 0.15 1", 13);

            var budsOk = config.Strains.Count(x => berryPrefabs.ContainsKey(x.BudColour.ToLowerInvariant()));
            var status = $"Hemp: {(hempPrefab != null ? "<color=#9BE33A>found</color>" : "<color=#FF8A8A>MISSING</color>")} · " +
                         $"Bud prefabs: {(budsOk == config.Strains.Count ? "<color=#9BE33A>" : "<color=#FF8A8A>")}{budsOk}/{config.Strains.Count}</color> · " +
                         $"Buds {(config.BudsEnabled ? "<color=#9BE33A>ON</color>" : "<color=#FF8A8A>OFF</color>")} at {string.Join(", ", config.BudStages.ToArray())} · " +
                         $"Bushes {BushCount}/{config.MaxBuds} · Tests {(config.FreezeTestPlants ? "frozen" : "growing")}\n" +
                         $"Main bud X/Y/Z {F(config.BudOffset[0])} / {F(config.BudOffset[1])} / {F(config.BudOffset[2])} m · turn {F(config.BudYaw)}°{(config.BudFlip ? " · flipped" : "")}";
            Txt(c, TestUi, status, 11, FontRegular, TextAnchor.UpperLeft, ColSoft, 16, 40, w - 32, 32, h);

            Txt(c, TestUi, "GIVE CLONES · DRY-LOOKING PLANT PER STRAIN · SPAWN A PLANT WHERE YOU'RE LOOKING AT A STAGE", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 16, 76, w - 32, 16, h);
            for (var i = 0; i < config.Strains.Count && i < 8; i++)
            {
                var s = config.Strains[i];
                var y = 96f + i * 34f;
                string sw;
                BudSwatch.TryGetValue(s.BudColour.ToLowerInvariant(), out sw);
                c.Add(new CuiPanel { Image = { Color = HexToCui(sw ?? "#FFFFFF") }, RectTransform = { AnchorMin = "0 0", AnchorMax = "0 0", OffsetMin = $"16 {F(h - y - 22)}", OffsetMax = $"28 {F(h - y - 10)}" } }, TestUi);
                Txt(c, TestUi, s.Name, 11, FontBold, TextAnchor.MiddleLeft, ColText, 34, y, 100, 32, h);
                Btn(c, TestUi, "cropcircles.test.give " + s.Key, 136, y + 2, 56, 28, h, $"GIVE {config.PackSize}", "0.61 0.89 0.23 1", 9, ColOnGreen);
                Btn(c, TestUi, "cropcircles.test.wither " + s.Key, 196, y + 2, 66, 28, h, s.DryPlant ? "DRY PLANT" : "FRESH", s.DryPlant ? "0.42 0.3 0.16 1" : g, 9);
                for (var k = 0; k < TestStages.Length; k++)
                    Btn(c, TestUi, $"cropcircles.test.spawn {s.Key} {TestStages[k]}", 266 + k * 54, y + 2, 52, 28, h, TestStages[k].ToString().ToUpperInvariant(), g, 9);
            }

            var top = 96f + Math.Min(config.Strains.Count, 8) * 34f + 6f;

            Txt(c, TestUi, "PLANT YOU'RE LOOKING AT · SET STAGE", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 16, top, 400, 16, h);
            for (var k = 0; k < TestStages.Length; k++)
                Btn(c, TestUi, "cropcircles.test.aim " + TestStages[k], 16 + k * 62, top + 18, 59, 28, h, TestStages[k].ToString().ToUpperInvariant(), g, 9);
            Btn(c, TestUi, "cropcircles.test.aim info", 392, top + 18, 96, 28, h, "WHAT IS THIS?", g, 9);

            if (page == "buds")
            {
                top += 54f;
                Txt(c, TestUi, "MAIN BUDS", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 16, top, 400, 16, h);
                Btn(c, TestUi, "cropcircles.test.buds toggle", 16, top + 18, 76, 28, h, config.BudsEnabled ? "BUDS OFF" : "BUDS ON", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds flip", 96, top + 18, 76, 28, h, config.BudFlip ? "UNFLIP" : "FLIP", purple, 9);
                Btn(c, TestUi, "cropcircles.test.buds up", 176, top + 18, 60, 28, h, "UP 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds down", 240, top + 18, 66, 28, h, "DOWN 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds up25", 310, top + 18, 64, 28, h, "UP 25cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds down25", 378, top + 18, 72, 28, h, "DOWN 25cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds respawn", 454, top + 18, 130, 28, h, "RESPAWN ALL BUDS", g, 9);

                Btn(c, TestUi, "cropcircles.test.buds left", 16, top + 50, 70, 28, h, "LEFT 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds right", 90, top + 50, 70, 28, h, "RIGHT 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds fwd", 164, top + 50, 80, 28, h, "FORWARD 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds back", 248, top + 50, 70, 28, h, "BACK 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds turn", 322, top + 50, 70, 28, h, "TURN 45°", g, 9);
                Btn(c, TestUi, "cropcircles.test.buds centre", 396, top + 50, 188, 28, h, "RESET SIDEWAYS + TURN", g, 9);

                top += 86f;
                Txt(c, TestUi, $"TOP BUD (SMALLER) · {(config.TopBudEnabled ? "ON" : "OFF")} · height {F(config.TopBudOffset[1])} m · extra X/Z {F(config.TopBudOffset[0])}/{F(config.TopBudOffset[2])} · turn +{F(config.TopBudYaw)}° · {config.TopBudStage}{(config.TopBudFlip ? " · flipped" : "")}", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 16, top, w - 32, 16, h);
                Btn(c, TestUi, "cropcircles.test.top toggle", 16, top + 18, 70, 28, h, config.TopBudEnabled ? "TOP OFF" : "TOP ON", g, 9);
                Btn(c, TestUi, "cropcircles.test.top up", 90, top + 18, 60, 28, h, "UP 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.top down", 154, top + 18, 66, 28, h, "DOWN 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.top up25", 224, top + 18, 64, 28, h, "UP 25cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.top down25", 292, top + 18, 72, 28, h, "DOWN 25cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.top stage", 368, top + 18, 136, 28, h, "SIZE: NEXT STAGE", purple, 9);
                Btn(c, TestUi, "cropcircles.test.top flip", 508, top + 18, 76, 28, h, config.TopBudFlip ? "UNFLIP" : "FLIP", g, 9);

                Btn(c, TestUi, "cropcircles.test.top left", 16, top + 50, 70, 28, h, "LEFT 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.top right", 90, top + 50, 70, 28, h, "RIGHT 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.top fwd", 164, top + 50, 80, 28, h, "FORWARD 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.top back", 248, top + 50, 70, 28, h, "BACK 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.top turn", 322, top + 50, 70, 28, h, "TURN 45°", g, 9);
                Btn(c, TestUi, "cropcircles.test.top follow", 396, top + 50, 110, 28, h, config.TopFollowsMain ? "FOLLOW MAIN: ON" : "FOLLOW MAIN: OFF", g, 9);
                Btn(c, TestUi, "cropcircles.test.top centre", 510, top + 50, 74, 28, h, "RESET", g, 9);

                top += 86f;
                string tes;
                if (!topEditStage.TryGetValue(player.userID, out tes)) tes = "Mature";
                var tst = tes == "Fruiting" ? config.FruitingTop : config.MatureTop;
                Txt(c, TestUi, $"TOP BUD AT {tes.ToUpperInvariant()} · {(tst.Show ? "own settings" : "uses normal top bud")} · height {F(tst.Offset[1])} m · X/Z {F(tst.Offset[0])}/{F(tst.Offset[2])} · turn +{F(tst.Turn)}° · {tst.Size}{(tst.Flip ? " · flipped" : "")}", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 16, top, w - 32, 16, h);
                top += 20f;
                Btn(c, TestUi, "cropcircles.test.mtop pick Mature", 16, top, 90, 24, h, "MATURE", tes == "Mature" ? "0.61 0.89 0.23 1" : g, 9, tes == "Mature" ? ColOnGreen : ColText);
                Btn(c, TestUi, "cropcircles.test.mtop pick Fruiting", 110, top, 90, 24, h, "FRUITING", tes == "Fruiting" ? "0.61 0.89 0.23 1" : g, 9, tes == "Fruiting" ? ColOnGreen : ColText);
                Btn(c, TestUi, "cropcircles.test.mtop show", 204, top, 150, 24, h, tst.Show ? "USE NORMAL TOP BUD" : "USE OWN SETTINGS", purple, 9);
                top -= 2f;
                Btn(c, TestUi, "cropcircles.test.mtop up", 16, top + 18, 60, 28, h, "UP 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop down", 80, top + 18, 66, 28, h, "DOWN 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop up25", 150, top + 18, 64, 28, h, "UP 25cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop down25", 218, top + 18, 72, 28, h, "DOWN 25cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop stage", 294, top + 18, 120, 28, h, "SIZE: NEXT STAGE", purple, 9);
                Btn(c, TestUi, "cropcircles.test.mtop flip", 418, top + 18, 60, 28, h, tst.Flip ? "UNFLIP" : "FLIP", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop copy", 482, top + 18, 102, 28, h, "COPY FROM TOP", g, 9);

                Btn(c, TestUi, "cropcircles.test.mtop left", 16, top + 50, 70, 28, h, "LEFT 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop right", 90, top + 50, 70, 28, h, "RIGHT 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop fwd", 164, top + 50, 80, 28, h, "FORWARD 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop back", 248, top + 50, 70, 28, h, "BACK 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop turn", 322, top + 50, 70, 28, h, "TURN 45°", g, 9);
                Btn(c, TestUi, "cropcircles.test.mtop centre", 396, top + 50, 188, 28, h, "RESET SIDEWAYS + TURN", g, 9);

            }
            else
            {
                top += 54f;
                string es;
                if (!dryEditStage.TryGetValue(player.userID, out es)) es = "Sapling";
                DryStage ds;
                if (!config.DryStages.TryGetValue(es, out ds)) { ds = new DryStage(); config.DryStages[es] = ds; }
                Txt(c, TestUi, $"DRY PLANT · editing {es.ToUpperInvariant()} · {(ds.Show ? "shown" : "hidden")} · offset X/Y/Z {F(ds.Offset[0])} / {F(ds.Offset[1])} / {F(ds.Offset[2])} m · turn {F(ds.Turn)}°", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 16, top, w - 32, 16, h);
                for (var k = 0; k < DryStageNames.Length; k++)
                {
                    var on = DryStageNames[k] == es;
                    Btn(c, TestUi, "cropcircles.test.dry edit " + DryStageNames[k], 16 + k * 92, top + 18, 88, 28, h, DryStageNames[k].ToUpperInvariant(), on ? "0.61 0.89 0.23 1" : g, 9, on ? ColOnGreen : ColText);
                }
                Btn(c, TestUi, "cropcircles.test.dry show", 476, top + 18, 108, 28, h, ds.Show ? "HIDE AT STAGE" : "SHOW AT STAGE", purple, 9);

                Btn(c, TestUi, "cropcircles.test.dry up", 16, top + 50, 60, 28, h, "UP 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry down", 80, top + 50, 66, 28, h, "DOWN 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry up25", 150, top + 50, 64, 28, h, "UP 25cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry down25", 218, top + 50, 72, 28, h, "DOWN 25cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry turn", 294, top + 50, 70, 28, h, "TURN 45°", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry spawn", 368, top + 50, 216, 28, h, "SPAWN TEST PLANT AT THIS STAGE", "0.61 0.89 0.23 1", 9, ColOnGreen);

                Btn(c, TestUi, "cropcircles.test.dry left", 16, top + 82, 70, 28, h, "LEFT 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry right", 90, top + 82, 70, 28, h, "RIGHT 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry fwd", 164, top + 82, 80, 28, h, "FORWARD 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry back", 248, top + 82, 70, 28, h, "BACK 5cm", g, 9);
                Btn(c, TestUi, "cropcircles.test.dry reset", 322, top + 82, 120, 28, h, "RESET SIDEWAYS", g, 9);
                Txt(c, TestUi, "Turn DRY PLANT on for a strain above first.", 9, FontRegular, TextAnchor.MiddleLeft, ColMuted, 448, top + 82, 140, 28, h);
                top += 32f;
            }

            top += 86f;
            Txt(c, TestUi, "TEST PLANTS", 10, FontBold, TextAnchor.MiddleLeft, ColMuted, 16, top, 400, 16, h);
            Btn(c, TestUi, "cropcircles.test.buds stages", 16, top + 18, 130, 28, h, config.BudStages.Contains("Fruiting") ? "BUDS AT RIPE ONLY" : "BUDS FRUITING + RIPE", g, 9);
            Btn(c, TestUi, "cropcircles.test.freeze", 150, top + 18, 110, 28, h, config.FreezeTestPlants ? "LET THEM GROW" : "FREEZE STAGES", g, 9);
            var matureTop = config.TopOnlyStages != null && config.TopOnlyStages.Contains("Mature");
            Btn(c, TestUi, "cropcircles.test.top mature", 264, top + 18, 150, 28, h, matureTop ? "MATURE: TOP BUD ON" : "MATURE: TOP BUD OFF", purple, 9);
            Btn(c, TestUi, "cropcircles.test.clear", 454, top + 18, 130, 28, h, "REMOVE TEST PLANTS", "0.45 0.14 0.18 1", 9);
            CuiHelper.AddUi(player, c);
            openTest.Add(player.userID);
        }

        private BasePlayer AdminFrom(ConsoleSystem.Arg arg)
        {
            var player = arg.Player();
            return IsAdmin(player) ? player : null;
        }

        [ConsoleCommand("cropcircles.test.close")]
        private void CmdTestClose(ConsoleSystem.Arg arg)
        {
            var p = arg.Player();
            if (p == null) return;
            CuiHelper.DestroyUi(p, TestUi);
            openTest.Remove(p.userID);
        }

        [ConsoleCommand("cropcircles.test.give")]
        private void CmdTestGive(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            var strain = StrainByKey(arg.GetString(0));
            if (player == null || strain == null) return;
            if (!GiveClones(player, strain, config.PackSize)) { player.ChatMessage("Not enough free inventory slots."); return; }
            player.ChatMessage($"Gave {config.PackSize}x {strain.Name} Clone (genes {strain.Genes}).");
        }

        [ConsoleCommand("cropcircles.test.spawn")]
        private void CmdTestSpawn(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            var strain = StrainByKey(arg.GetString(0));
            PlantProperties.State stage;
            if (player == null || strain == null || !Enum.TryParse(arg.GetString(1), true, out stage)) return;
            SpawnTestPlant(player, strain, stage);
            DrawTest(player);
        }

        private void SpawnTestPlant(BasePlayer player, Strain strain, PlantProperties.State stage)
        {
            if (hempPrefab == null) { player.ChatMessage("Hemp prefab not found — see console."); return; }

            RaycastHit hit;
            var pos = Physics.Raycast(player.eyes.HeadRay(), out hit, 8f, LayerMask.GetMask("Terrain", "World", "Construction", "Deployed"))
                ? hit.point
                : player.transform.position + player.eyes.HeadForward() * 2f;

            var plant = GameManager.server.CreateEntity(hempPrefab, pos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f)) as GrowableEntity;
            if (plant == null) { player.ChatMessage("Could not create the plant."); return; }
            plant.Spawn();
            ApplyGenes(plant, strain);

            var id = plant.net.ID.Value;
            testPlants.Add(id);
            data.PlantStrains[id] = strain.Key;
            strainPlants[id] = plant;

            bypassStateHook = true;
            try { plant.ChangeState(stage, true); }
            finally { bypassStateHook = false; }
            plant.SendNetworkUpdate();
            UpdateBuds(plant);
            player.ChatMessage($"Spawned {strain.Name} at {stage}.");
        }

        // admins: /growall [stage] [metres]: every growing plant on the server (or within that many metres of you) jumps to
        // that stage, Ripe if none is given (seedling, sapling, crossbreed, mature, fruiting, ripe, dying)
        [ChatCommand("growall")]
        private void ChatGrowAll(BasePlayer player, string command, string[] args)
        {
            if (!IsAdmin(player)) { player.ChatMessage("You need the cropcircles.admin permission."); return; }
            var stage = PlantProperties.State.Ripe; float range = 0;
            foreach (var a in args)
            {
                PlantProperties.State st; float r;
                if (Enum.TryParse(a, true, out st)) stage = st;
                else if (float.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out r)) range = r;
                else { player.ChatMessage("Use: /growall [seedling|sapling|crossbreed|mature|fruiting|ripe|dying] [metres]"); return; }
            }
            var done = 0; var here = player.transform.position;
            foreach (var g in BaseNetworkable.serverEntities.OfType<GrowableEntity>().ToList())
            {
                if (g == null || g.IsDestroyed || g.net == null || budIds.Contains(g.net.ID.Value)) continue;   // bud bushes are decoration
                if (range > 0 && Vector3.Distance(here, g.transform.position) > range) continue;
                if (g.State == PlantProperties.State.Dying && stage != PlantProperties.State.Dying) continue;
                bypassStateHook = true;
                try { g.ChangeState(stage, true); }
                catch { continue; }
                finally { bypassStateHook = false; }
                g.SendNetworkUpdate();
                if (IsHemp(g)) UpdateBuds(g);
                done++;
            }
            player.ChatMessage($"{done} plant{(done == 1 ? "" : "s")} {(range > 0 ? $"within {range:0} m " : "")}set to {stage}.");
        }

        private GrowableEntity AimedPlant(BasePlayer player)
        {
            RaycastHit hit;
            if (!Physics.Raycast(player.eyes.HeadRay(), out hit, 6f)) return null;
            var g = hit.GetEntity() as GrowableEntity;
            if (g == null) return null;
            if (g.net != null && budIds.Contains(g.net.ID.Value)) g = g.GetParentEntity() as GrowableEntity;
            return g;
        }

        [ConsoleCommand("cropcircles.test.aim")]
        private void CmdTestAim(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            var raw = arg.GetString(0);

            RaycastHit hit;
            if (raw == "info")
            {
                if (!Physics.Raycast(player.eyes.HeadRay(), out hit, 6f)) { player.ChatMessage("Not looking at anything."); return; }
                var ent = hit.GetEntity();
                var isBud = ent?.net != null && budIds.Contains(ent.net.ID.Value);
                string key = null;
                if (ent?.net != null) data.PlantStrains.TryGetValue(ent.net.ID.Value, out key);
                player.ChatMessage(ent == null
                    ? "Looking at the world, not an entity."
                    : $"Looking at: {ent.ShortPrefabName}{(isBud ? " (a BUD bush — aim test FAILED for this angle)" : "")}{(key != null ? " · strain " + StrainByKey(key)?.Name : "")}");
                return;
            }

            PlantProperties.State stage;
            if (!Enum.TryParse(raw, true, out stage)) return;
            var plant = AimedPlant(player);
            if (plant == null) { player.ChatMessage("Look at a hemp plant first."); return; }
            bypassStateHook = true;
            try { plant.ChangeState(stage, true); }
            finally { bypassStateHook = false; }
            plant.SendNetworkUpdate();
            UpdateBuds(plant);
            player.ChatMessage($"Set plant to {stage}.");
        }


        [ConsoleCommand("cropcircles.test.buds")]
        private void CmdTestBuds(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            switch (arg.GetString(0))
            {
                case "toggle": config.BudsEnabled = !config.BudsEnabled; break;
                case "up": config.BudOffset[1] += 0.05f; break;
                case "down": config.BudOffset[1] -= 0.05f; break;
                case "up25": config.BudOffset[1] += 0.25f; break;
                case "left": config.BudOffset[0] -= 0.05f; break;
                case "right": config.BudOffset[0] += 0.05f; break;
                case "fwd": config.BudOffset[2] += 0.05f; break;
                case "back": config.BudOffset[2] -= 0.05f; break;
                case "turn": config.BudYaw = (config.BudYaw + 45f) % 360f; break;
                case "centre": config.BudOffset[0] = 0f; config.BudOffset[2] = 0f; config.BudYaw = 0f; break;
                case "down25": config.BudOffset[1] -= 0.25f; break;
                case "flip":
                    config.BudFlip = !config.BudFlip;
                    // A flipped bush hangs down from its pivot, so start it near the top of the plant.
                    config.BudOffset[1] = config.BudFlip ? 1.1f : 0.25f;
                    break;
                case "stages":
                    config.BudStages = config.BudStages.Contains("Fruiting") ? new List<string> { "Ripe" } : new List<string> { "Fruiting", "Ripe" };
                    break;
            }
            SaveConfig();
            RebuildAllBuds();
            DrawTest(player);
        }

        private static readonly string[] TopStages = { "Sapling", "Mature", "Fruiting", "Ripe" };

        [ConsoleCommand("cropcircles.test.top")]
        private void CmdTestTop(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            switch (arg.GetString(0))
            {
                case "toggle": config.TopBudEnabled = !config.TopBudEnabled; break;
                case "up": config.TopBudOffset[1] += 0.05f; break;
                case "down": config.TopBudOffset[1] -= 0.05f; break;
                case "up25": config.TopBudOffset[1] += 0.25f; break;
                case "down25": config.TopBudOffset[1] -= 0.25f; break;
                case "flip": config.TopBudFlip = !config.TopBudFlip; break;
                case "left": config.TopBudOffset[0] -= 0.05f; break;
                case "right": config.TopBudOffset[0] += 0.05f; break;
                case "fwd": config.TopBudOffset[2] += 0.05f; break;
                case "back": config.TopBudOffset[2] -= 0.05f; break;
                case "turn": config.TopBudYaw = (config.TopBudYaw + 45f) % 360f; break;
                case "follow": config.TopFollowsMain = !config.TopFollowsMain; break;
                case "mature":
                    if (config.TopOnlyStages == null) config.TopOnlyStages = new List<string>();
                    if (config.TopOnlyStages.Contains("Mature")) config.TopOnlyStages.Remove("Mature"); else config.TopOnlyStages.Add("Mature");
                    break;
                case "centre": config.TopBudOffset[0] = 0f; config.TopBudOffset[2] = 0f; config.TopBudYaw = 0f; break;
                case "stage":
                    var i = Array.FindIndex(TopStages, x => string.Equals(x, config.TopBudStage, StringComparison.OrdinalIgnoreCase));
                    config.TopBudStage = TopStages[(i + 1) % TopStages.Length];
                    break;
            }
            SaveConfig();
            RebuildAllBuds();
            DrawTest(player);
        }

        [ConsoleCommand("cropcircles.test.aimui")]
        private void CmdTestAimUi(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            switch (arg.GetString(0))
            {
                case "left": config.AimPos[0] -= 5f; break;
                case "right": config.AimPos[0] += 5f; break;
                case "up": config.AimPos[1] += 5f; break;
                case "down": config.AimPos[1] -= 5f; break;
                case "wider": config.AimSize[0] += 10f; break;
                case "narrower": config.AimSize[0] = Mathf.Max(60f, config.AimSize[0] - 10f); break;
                case "taller": config.AimSize[1] += 2f; break;
                case "shorter": config.AimSize[1] = Mathf.Max(16f, config.AimSize[1] - 2f); break;
                case "solid": config.AimSolid = !config.AimSolid; break;
            }
            SaveConfig();
            aimShowing.Clear(); // force a redraw with the new layout
            foreach (var p in BasePlayer.activePlayerList) DestroyAimLabel(p, true);
            DrawTest(player);
        }

        [ConsoleCommand("cropcircles.test.mtop")]
        private void CmdTestMatureTop(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            string tes;
            if (!topEditStage.TryGetValue(player.userID, out tes)) tes = "Mature";
            var t = tes == "Fruiting" ? config.FruitingTop : config.MatureTop;
            switch (arg.GetString(0))
            {
                case "pick":
                    topEditStage[player.userID] = arg.GetString(1) == "Fruiting" ? "Fruiting" : "Mature";
                    DrawTest(player);
                    return;
                case "show": t.Show = !t.Show; break;
                case "up": t.Offset[1] += 0.05f; break;
                case "down": t.Offset[1] -= 0.05f; break;
                case "up25": t.Offset[1] += 0.25f; break;
                case "down25": t.Offset[1] -= 0.25f; break;
                case "left": t.Offset[0] -= 0.05f; break;
                case "right": t.Offset[0] += 0.05f; break;
                case "fwd": t.Offset[2] += 0.05f; break;
                case "back": t.Offset[2] -= 0.05f; break;
                case "turn": t.Turn = (t.Turn + 45f) % 360f; break;
                case "centre": t.Offset[0] = 0f; t.Offset[2] = 0f; t.Turn = 0f; break;
                case "flip": t.Flip = !t.Flip; break;
                case "stage":
                    var i = Array.FindIndex(TopStages, x => string.Equals(x, t.Size, StringComparison.OrdinalIgnoreCase));
                    t.Size = TopStages[(i + 1) % TopStages.Length];
                    break;
                case "copy":
                    t.Offset = (float[])config.TopBudOffset.Clone();
                    t.Turn = config.TopBudYaw;
                    t.Size = config.TopBudStage;
                    t.Flip = config.TopBudFlip;
                    break;
            }
            SaveConfig();
            RebuildAllBuds();
            DrawTest(player);
        }

        [ConsoleCommand("cropcircles.test.wither")]
        private void CmdTestWither(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            var strain = StrainByKey(arg.GetString(0));
            if (player == null || strain == null) return;
            strain.DryPlant = !strain.DryPlant;
            SaveConfig();
            RebuildAllBuds();
            DrawTest(player);
        }

        [ConsoleCommand("cropcircles.test.page")]
        private void CmdTestPage(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            testPage[player.userID] = arg.GetString(0) == "dry" ? "dry" : "buds";
            DrawTest(player);
        }

        [ConsoleCommand("cropcircles.test.dry")]
        private void CmdTestDry(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            string es;
            if (!dryEditStage.TryGetValue(player.userID, out es)) es = "Sapling";
            DryStage ds;
            if (!config.DryStages.TryGetValue(es, out ds)) { ds = new DryStage(); config.DryStages[es] = ds; }

            switch (arg.GetString(0))
            {
                case "edit":
                    var pick = arg.GetString(1);
                    if (DryStageNames.Contains(pick)) dryEditStage[player.userID] = pick;
                    DrawTest(player);
                    return;
                case "show": ds.Show = !ds.Show; break;
                case "up": ds.Offset[1] += 0.05f; break;
                case "down": ds.Offset[1] -= 0.05f; break;
                case "up25": ds.Offset[1] += 0.25f; break;
                case "down25": ds.Offset[1] -= 0.25f; break;
                case "left": ds.Offset[0] -= 0.05f; break;
                case "right": ds.Offset[0] += 0.05f; break;
                case "fwd": ds.Offset[2] += 0.05f; break;
                case "back": ds.Offset[2] -= 0.05f; break;
                case "turn": ds.Turn = (ds.Turn + 45f) % 360f; break;
                case "reset": ds.Offset[0] = 0f; ds.Offset[2] = 0f; ds.Turn = 37f; break;
                case "spawn":
                {
                    var strain = config.Strains.FirstOrDefault(x => x.DryPlant);
                    if (strain == null) { player.ChatMessage("Turn DRY PLANT on for a strain first (the FRESH / DRY PLANT button on its row)."); return; }
                    SpawnTestPlant(player, strain, (PlantProperties.State)Enum.Parse(typeof(PlantProperties.State), es));
                    DrawTest(player);
                    return;
                }
            }
            SaveConfig();
            RebuildAllBuds();
            DrawTest(player);
        }

        [ConsoleCommand("cropcircles.test.freeze")]
        private void CmdTestFreeze(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            config.FreezeTestPlants = !config.FreezeTestPlants;
            SaveConfig();
            DrawTest(player);
        }

        [ConsoleCommand("cropcircles.test.clear")]
        private void CmdTestClear(ConsoleSystem.Arg arg)
        {
            var player = AdminFrom(arg);
            if (player == null) return;
            var count = 0;
            foreach (var ent in BaseNetworkable.serverEntities.OfType<GrowableEntity>().ToList())
            {
                if (ent?.net == null || !testPlants.Contains(ent.net.ID.Value)) continue;
                ent.Kill();
                count++;
            }
            testPlants.Clear();
            player.ChatMessage($"Removed {count} test plants.");
            DrawTest(player);
        }

        #endregion
    }
}

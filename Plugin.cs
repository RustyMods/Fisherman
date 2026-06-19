using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace Fisherman;

[BepInPlugin(ModGUID, ModName, ModVersion)]
public class FishermanPlugin : BaseUnityPlugin
{
    internal const string ModName = "Fisherman";
    internal const string ModVersion = "0.0.1";
    internal const string Author = "RustyMods";
    internal const string ModGUID = Author + "." + ModName;

    private readonly Harmony _harmony = new(ModGUID);
    internal static FishermanPlugin instance;

    private static ConfigEntry<Toggle> rotateTowardsWater;
    private static ConfigEntry<float> secPerProduct;
    private static ConfigEntry<Toggle> checkBiome;
    private static ConfigEntry<Toggle> allowRandomQuality;
    private static ConfigEntry<Toggle> snapToSolid;
    private static ConfigEntry<Toggle> checkHeight;
    private static ConfigEntry<string> bait;
    private static ConfigEntry<string> catchTalk;
    private static ConfigEntry<string> fishermanLabel;
    private static ConfigEntry<string> fishBarrelLabel;
    private static ConfigEntry<string> cannotFishMsg;
    private static ConfigEntry<string> noBaitMsg;

    public static string GetFishermanLabel() => fishermanLabel.Value;
    public static string GetFishBarrelLabel() => fishBarrelLabel.Value;
    public static string GetCannotFishMsg() => cannotFishMsg.Value;
    public static string GetNoBaitMsg() => noBaitMsg.Value;
    public static bool ShouldRotate() => rotateTowardsWater.Value is Toggle.On;
    public static float GetSecPerProduct() => secPerProduct.Value;
    public static bool CheckBiome() => checkBiome.Value is Toggle.On;
    public static bool AllowRandomQuality() => allowRandomQuality.Value is Toggle.On;
    public static bool SnapToSolid() => snapToSolid.Value is Toggle.On;
    public static bool CheckHeight() => checkHeight.Value is Toggle.On;
    public static List<FisherBaitData> GetExtraBait() => new FisherBait(bait.Value).list;
    public static List<string> GetRandomCatchTalk() => new StringList(catchTalk.Value).list;
    
    public void Awake()
    {
        instance = this;
        rotateTowardsWater = ConfigManager.config("Settings", "Rotate Towards Water", Toggle.On,
            "If on, when fisherman placed, will automatically rotate towards lowest point");
        secPerProduct =
            ConfigManager.config("Settings", "Sec Per Unit", 1200f, "Set conversion time from 1 bait to fish");
        checkBiome = ConfigManager.config("Settings", "Check Biome", Toggle.On,
            "If on, bait will check against fisherman's current biome, if invalid, will not convert bait to fish");
        allowRandomQuality = ConfigManager.config("Settings", "Random Quality", Toggle.On,
            "If on, caught fish will be of a random quality, else quality 1");
        snapToSolid = ConfigManager.config("Settings", "Snap To Solid", Toggle.On,
            "If on, fisherman will snap to static solid, i.e, ground or solid object, when placed");
        checkHeight = ConfigManager.config("Settings", "Check Height", Toggle.On,
            "If on, fisherman will check is height relative to world water level, if too far, will not fish.");
        
        bait = ConfigManager.config("Settings", "Bait", new FisherBait([
            new FisherBaitData
            {
                bait = "NeckTail",
                fishes = ["Fish1", "Fish2"],
                biome = Heightmap.Biome.All
            },

            new FisherBaitData
            {
                bait = "FishingBait",
                fishes = ["Fish1", "Fish2"],
                biome = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Swamp
            },
            
            new FisherBaitData
            {
                bait = "FishingBaitDeepNorth",
                fishes = ["Fish10"],
                biome = Heightmap.Biome.DeepNorth
            },
            
            new FisherBaitData
            {
                bait = "FishingBaitAshlands",
                fishes = ["Fish11"],
                biome = Heightmap.Biome.AshLands
            },
            
            new FisherBaitData
            {
                bait = "FishingBaitMistlands",
                fishes = ["Fish9", "Fish12"],
                biome = Heightmap.Biome.Mistlands
            },
            
            new FisherBaitData
            {
                bait = "FishingBaitOcean",
                fishes = ["Fish3", "Fish8"],
                biome = Heightmap.Biome.Ocean
            },
            
            new FisherBaitData
            {
                bait = "FishingBaitCave",
                fishes = ["Fish4_cave"],
                biome = Heightmap.Biome.Mountain
            },
            
            new FisherBaitData
            {
                bait = "FishingBaitForest",
                fishes = ["Fish5"],
                biome = Heightmap.Biome.BlackForest
            },
            
            new FisherBaitData
            {
                bait = "FishingBaitSwamp",
                fishes = ["Fish6"],
                biome = Heightmap.Biome.Swamp
            },
            
            new FisherBaitData
            {
                bait = "FishingBaitPlains",
                fishes = ["Fish7"],
                biome = Heightmap.Biome.Plains
            }
            
        ]).ToString(), new ConfigDescription(
            "Define items that can be used as bait. Format: BaitID:FishId1,FishId2,...:Biome1,Biome2,... " +
            "Separate multiple entries with ';'." +
            "Example: NeckTail:Fish1,Fish2:Meadows,BlackForest;GreydwarfEye:Fish3,Fish4:BlackForest", null,
            FisherBait.attributes));
        bait.SettingChanged += (_, _) =>
        {
            LogInfo("Bait settings changed");
            Fisherman.LoadBaitSettings();
        };
        catchTalk = ConfigManager.config("Texts", "Random Catch Talk", new StringList(
                "Aha! Caught us a {0}!",
                            "Another {0} for the books!",
                            "Gotcha, {0}!",
                            "Reel it in — it's a {0}!",
                            "The {0} never saw me coming.",
                            "Beauty of a {0}, that is!",
                            "Well I'll be... a {0}!",
                            "A {0}?! Not bad, not bad.",
                            "Didn't expect a {0} today!",
                            "A {0}! The waters are full of surprises.",
                            "The water provides... a {0}.",
                            "Patience always wins. Today: a {0}.",
                            "Every cast tells a story. This one's a {0}.",
                            "A {0}. Could've been worse.",
                            "{0}. Again. Fine.",
                            "Not the biggest {0}, but it'll do.",
                            "And a {0} this morning!",
                            "Like I always say — never miss a {0}.",
                            "Too easy. A {0} every time."
                ).ToString(),
            new ConfigDescription("Define random caught fish text called when fisherman catches a fish. Format: Text1;Text2;... " + 
                                  "Separate multiple entries with ';'.", null,
                StringList.attributes));
        fishermanLabel = ConfigManager.config("Texts", "Fisherman Label", "Fisherman", "Define label for fisherman", false);
        fishermanLabel.SettingChanged += (_, _) => Fisherman.build.piece.m_name = GetFishermanLabel();
        fishBarrelLabel = ConfigManager.config("Texts", "Fish Barrel Label", "Fish Barrel", "Define label for fish barrel", false);
        fishBarrelLabel.SettingChanged += (_, _) => Fisher.UpdateFishBarrelLabels();
        cannotFishMsg = ConfigManager.config("Texts", "Cannot Fish Message", "Cannot fish, too far from water",
            "Define message when fisherman is too far from water.", false);
        noBaitMsg = ConfigManager.config("Texts", "No Bait Message", "I do not have any bait to work with...",
            "Define message when fisherman has no bait", false);
        
        Assembly assembly = Assembly.GetExecutingAssembly();
        _harmony.PatchAll(assembly);
    }

    private void OnDestroy()
    {
        Config.Save();
    }

    public static void LogDebug(string msg)
    {
        instance.Logger.LogDebug(msg);
    }

    public static void LogError(string msg)
    {
        instance.Logger.LogError(msg);
    }

    public static void LogWarning(string msg)
    {
        instance.Logger.LogWarning(msg);
    }

    public static void LogInfo(string msg)
    {
        instance.Logger.LogInfo(msg);
    }

    public static void LogFatal(string msg)
    {
        instance.Logger.LogFatal(msg);
    }
}
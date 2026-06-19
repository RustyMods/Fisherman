using System.Collections.Generic;
using System.Linq;
using Fisherman.Managers;
using HarmonyLib;
using UnityEngine;

namespace Fisherman;

public static class Fisherman
{
    private static readonly Dictionary<string, FishData> map = new();

    public static BuildPiece build;
    
    [HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
    private static class ZNetScene_Awake_Patch
    {
        private static void Postfix()
        {
            LoadBaitSettings();
        }
    }

    public static void LoadBaitSettings()
    {
        if (!ZNetScene.instance) return;
        
        map.Clear();
        
        var data = FishermanPlugin.GetExtraBait();
        foreach (var d in data)
        {
            if (!PrefabManager.TryGetItemDrop(d.bait, out ItemDrop baitItem))
            {
                FishermanPlugin.LogWarning($"Missing {d.bait} prefab");
                continue;
            }

            List<ItemDrop> fishes = [];
            for (int i = 0; i < d.fishes.Count; ++i)
            {
                string fishId = d.fishes[i];
                if (!PrefabManager.TryGetItemDrop(fishId, out ItemDrop fish))
                {
                    FishermanPlugin.LogWarning($"Missing {fishId} prefab");
                    continue;
                }
                fishes.Add(fish);
            }

            if (fishes.Count <= 0)
            {
                FishermanPlugin.LogWarning($"{d.bait} has no valid fish entries, skipping.");
                continue;
            }

            map[baitItem.m_itemData.m_shared.m_name] = new FishData(fishes, d.biome, baitItem);
        }
    }

    public class FishData(List<ItemDrop> items, Heightmap.Biome biome, ItemDrop bait)
    {
        public readonly ItemDrop bait = bait;
        public readonly List<ItemDrop> items = items;
        public readonly Heightmap.Biome biome = biome;
    }

    public static bool TryGetFishData(ItemDrop.ItemData item, out FishData data)
    {
        data = map.TryGetValue(item.m_shared.m_name, out FishData list) ? 
            list : 
            null;
        return data != null;
    }
    public static void Init(FejdStartup instance)
    {
        var root = new GameObject("Fisherman.root");
        Object.DontDestroyOnLoad(root);
        root.SetActive(false);
        
        var obj = new GameObject("Fisherman_RS");
        obj.transform.SetParent(root.transform);
        var znv = obj.AddComponent<ZNetView>();
        
        znv.m_persistent = true;
        znv.m_type = ZDO.ObjectType.Default;

        var model = new GameObject("model");
        model.transform.SetParent(obj.transform);
        model.transform.localPosition = Vector3.zero;

        var player = UnityEngine.Object.Instantiate(instance.m_playerPrefab, model.transform);
        var vis = player.GetComponent<VisEquipment>();
        var visFish = player.AddComponent<VisFisher>();
        // player.AddComponent<FisherFuel>();
        player.AddComponent<FisherHover>();
        var controller = obj.AddComponent<RodController>();
        var fisher = obj.AddComponent<Fisher>();
        var visual = player.transform.Find("Visual").gameObject;

        visFish.m_rightHand = vis.m_rightHand;
        visFish.m_leftHand = vis.m_leftHand;
        visFish.m_helmet = vis.m_helmet;
        visFish.m_bodyModel = vis.m_bodyModel;
        visFish.m_visual = visual;

        player.Remove<Player>();
        player.Remove<ZNetView>();
        player.Remove<PlayerController>();
        player.Remove<FootStep>();
        player.Remove<Skills>();
        player.Remove<Rigidbody>();
        controller.m_playerCollider = player.GetComponent<CapsuleCollider>();
        player.Remove<Talker>();
        player.Remove<ZSyncTransform>();
        player.Remove<VisEquipment>();
        player.Remove<ZSyncAnimation>();
        player.transform.localPosition = Vector3.zero;
        visual.Remove<CharacterAnimEvent>();
        visual.Remove<AnimationEffect>();
        obj.AddComponent<ZSyncAnimation>();
        
        Piece piece = obj.AddComponent<Piece>();
        piece.m_icon = Helpers.RegisterSprite("fisherman_icon.png", "assets");
        WearNTear wearNTear = obj.AddComponent<WearNTear>();
        wearNTear.m_health = 200f;

        if (PrefabManager.TryGetPrefab("piece_chest_barrel", out GameObject barrelPrefab))
        {
            var barrel = UnityEngine.Object.Instantiate(barrelPrefab, model.transform);
            
            var barrelPiece = barrel.GetComponent<Piece>();
            var barrelWear = barrel.GetComponent<WearNTear>();
            piece.m_placeEffect = barrelPiece.m_placeEffect;
            wearNTear.m_destroyedEffect = barrelWear.m_destroyedEffect;
            wearNTear.m_hitEffect = barrelWear.m_hitEffect;
            wearNTear.m_switchEffect = barrelWear.m_switchEffect;
            
            barrel.Remove<ZNetView>();
            barrel.Remove<Piece>();
            barrel.Remove<WearNTear>();
            barrel.GetComponent<Container>().m_rootObjectOverride = znv;
            barrel.transform.localPosition = new Vector3(0.5f, 0, -0.5f);
            fisher.m_barrel = barrel.transform;
        }
        
        fisher.m_player = player.transform;

        if (PrefabManager.TryGetItemDrop("FishingRod", out ItemDrop FishingRod))
        {
            GameObject fishRod = visFish.AttachItem(FishingRod.gameObject, 0, visFish.m_rightHand);
            controller.m_fishingRod = FishingRod.m_itemData;
            controller.m_rodTop = Utils.FindChild(fishRod.transform, "_RodTop");
        }

        if (PrefabManager.TryGetPrefab("HelmetFishingHat", out GameObject HelmetFishingHat))
        {
            visFish.AttachItem(HelmetFishingHat, 0, visFish.m_helmet);
        }

        if (PrefabManager.TryGetPrefab("ArmorTunic3", out GameObject ArmorTunic3))
        {
            visFish.AttachArmor(ArmorTunic3);
        }

        if (PrefabManager.TryGetPrefab("ArmorBerserkerChest", out GameObject ArmorBerserkerChest))
        {
            visFish.AttachArmor(ArmorBerserkerChest);
        }

        if (PrefabManager.TryGetItemDrop("ArmorBerserkerLegs", out ItemDrop BerserkerLegs))
        {
            visFish.SetLegTex(BerserkerLegs);
        }

        if (PrefabManager.TryGetPrefab("Beard1", out GameObject Beard1))
        {
            visFish.AttachItem(Beard1, 0, visFish.m_helmet);
        }

        piece.m_name = FishermanPlugin.GetFishermanLabel();
        
        build = new BuildPiece(obj);
        build.category = Piece.PieceCategory.Crafting;
        build.AddRequirement("YmirRemains", 10);
        build.AddRequirement("SurtlingCore", 5);
        build.AddRequirement("BarrelRings", 1);
    }

    public static bool CanAddItem(this Inventory inventory, string sharedName, int quality, int stack)
    {
        ItemDrop.ItemData freeStackItem = inventory.FindFreeStackItem(sharedName, quality, stack);
        return freeStackItem != null && 
               freeStackItem.m_stack + stack <= freeStackItem.m_shared.m_maxStackSize ||
               inventory.HaveEmptySlot();
    }

    public static void Remove<T>(this GameObject go) where T : Component
    {
        if (go.TryGetComponent(out T component))
        {
            Object.Destroy(component);
        }
    }
}
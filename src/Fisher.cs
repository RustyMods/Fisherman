using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fisherman;

public class Fisher : MonoBehaviour
{
    private static readonly List<Fisher> m_allFishers = [];

    public ZNetView m_nview;
    public Container m_container;
    public RodController m_rodController;
    public Piece m_piece;
    public Transform m_player;
    public Transform m_barrel;
    public Heightmap.Biome m_currentBiome;
    public float m_secPerProduct = 10f;
    public float m_dialogHeight = 1.8f;
    public float m_hideDialogDelay = 8f;
    private string m_lastFishName = "";
    public string m_lastFishBait = "";
    public float m_lastTalkTime;
    public string m_lastTalk;
    
    public void Awake()
    {
        m_nview = GetComponent<ZNetView>();
        m_container = GetComponentInChildren<Container>();
        m_piece = GetComponent<Piece>();
        m_rodController = GetComponent<RodController>();
        if (m_nview.GetZDO() == null) return;

        m_allFishers.Add(this);

        m_container.m_name = FishermanPlugin.GetFishBarrelLabel();
        
        SetPlayerOnSolid();
        RotateTowardsLowestPoint();
        
        m_currentBiome = Heightmap.FindBiome(transform.position);
        InvokeRepeating(nameof(UpdateFishing), 0.0f, 10f);
    }

    private void SetPlayerOnSolid()
    {
        if (!FishermanPlugin.SnapToSolid()) return;
        
        ZoneSystem.instance.GetSolidHeight(m_player.position, out float height);
        m_player.position = new Vector3(m_player.position.x, height, m_player.position.z);
    }

    private void RotateTowardsLowestPoint()
    {
        if (!FishermanPlugin.ShouldRotate()) return;
        
        var lowestPoint = float.PositiveInfinity;
        var lowestPos = Vector3.zero;
        int sampleCount = 10;
        float radius = 50f;
        for (int i = 0; i < sampleCount; ++i)
        {
            float angle = (360f / sampleCount) * i;
            var offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
            var point = m_player.position + offset;
            point.y = m_player.position.y;
            ZoneSystem.instance.GetSolidHeight(point, out float h);
            if (lowestPoint > 9999f || lowestPoint > h)
            {
                lowestPoint = h;
                lowestPos = point;
            }
        }

        if (lowestPoint < 9999f)
        {
            var dir = lowestPos - m_player.position;
            m_player.transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    public void OnDestroy()
    {
        m_allFishers.Remove(this);
    }

    public bool TryGetRandomBait(out ItemDrop.ItemData bait)
    {
        List<ItemDrop.ItemData> items = m_container.GetInventory().GetAllItemsInGridOrder();
        for (int i = 0; i < items.Count; ++i)
        {
            var item = items[i];
            if (Fisherman.TryGetFishData(item, out _))
            {
                bait = item;
                return true;
            }
        }

        bait = null;
        return false;
    }
    
    public void AddFish(int stack)
    {
        List<ItemDrop.ItemData> items = m_container.GetInventory().GetAllItemsInGridOrder();
        
        for (int i = 0; i < items.Count; ++i)
        {
            if (stack <= 0) break;
            
            ItemDrop.ItemData item = items[i];
            if (!Fisherman.TryGetFishData(item, out Fisherman.FishData fishes)) continue;
            ItemDrop fish = fishes.items[UnityEngine.Random.Range(0, fishes.items.Count)];
            if (FishermanPlugin.CheckBiome() && !fishes.biome.HasFlagFast(m_currentBiome)) continue;
        
            int count = item.m_stack;
            int quality = FishermanPlugin.AllowRandomQuality()
                ? UnityEngine.Random.Range(1, fish.m_itemData.m_shared.m_maxQuality)
                : 1;
            
            if (!m_container.GetInventory().CanAddItem(fish.m_itemData.m_shared.m_name, quality, count)) continue;
            m_lastFishName = fish.m_itemData.m_shared.m_name;
            m_lastFishBait = fishes.bait.name == "NeckTail" ? "FishingBait" : fishes.bait.name;
        
            if (count >= stack)
            {
                m_container.GetInventory().RemoveItem(item, stack);
                m_container.GetInventory().AddItem(fish.name, stack, quality, 0, 0L, "");
                break;
            }
            
            m_container.GetInventory().RemoveItem(item, count);
            m_container.GetInventory().AddItem(fish.name, count, quality, 0, 0L, "");
            stack -= count;
        }
        
        m_nview.GetZDO().Set(ZDOVars.s_bait, m_lastFishBait);
    }

    public void UpdateFishing()
    {
        if (!m_nview.IsValid() || !m_nview.IsOwner()) return;

        if (FishermanPlugin.CheckHeight())
        {
            Heightmap hmap = Heightmap.FindHeightmap(m_player.position);
            hmap.WorldToVertex(m_player.position, out int x, out int y);
            float height = hmap.GetHeight(x, y);
        
            if (height - 1f > ZoneSystem.instance.m_waterLevel)
            {
                Say(FishermanPlugin.GetCannotFishMsg());
                return;
            }
        }

        if (!HasBait())
        {
            Say(FishermanPlugin.GetNoBaitMsg());
            if (!string.IsNullOrEmpty(m_lastFishBait))
            {
                m_lastFishBait = "";
                m_nview.GetZDO().Set(ZDOVars.s_bait, "");
            }
            return;
        }

        m_rodController.StartThrow();
        
        float timeSinceLastUpdate = GetTimeSinceLastUpdate();
        float num = m_nview.GetZDO().GetFloat(ZDOVars.s_product) + timeSinceLastUpdate;
        if (num > FishermanPlugin.GetSecPerProduct())
        {
            int stack = (int)(num / FishermanPlugin.GetSecPerProduct());
            AddFish(stack);
            num = 0.0f;
        }
        else
        {
            var bait = m_nview.GetZDO().GetString(ZDOVars.s_bait);
            if (string.IsNullOrEmpty(bait) && TryGetRandomBait(out ItemDrop.ItemData baitItem))
            {
                m_nview.GetZDO().Set(ZDOVars.s_bait,
                    baitItem.m_dropPrefab.name == "NeckTail" ? "FishingBait" : baitItem.m_dropPrefab.name);
            }
        }
        m_nview.GetZDO().Set(ZDOVars.s_product, num);
        
        UpdateRandomCatchTalk();
    }

    public void UpdateRandomCatchTalk()
    {
        if (string.IsNullOrEmpty(m_lastFishName)) return;
        List<string> list = FishermanPlugin.GetRandomCatchTalk();
        if (list.Count <= 0) return;
        string text = list[UnityEngine.Random.Range(0, list.Count)];
        Say(string.Format(text, m_lastFishName));
    }

    public bool HasBait()
    {
        List<ItemDrop.ItemData> items = m_container.GetInventory().GetAllItems();
        if (items.Count <= 0) return false;
        
        for (int i = 0; i < items.Count; ++i)
        {
            ItemDrop.ItemData item = items[i];
            if (Fisherman.TryGetFishData(item, out _)) return true;
        }
        return false;
    }

    public void Say(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        
        if (m_lastTalk != text || Time.time - m_lastTalkTime > 10f)
        {
            Chat.instance.SetNpcText(
                m_player.gameObject, 
                Vector3.up * m_dialogHeight, 
                20f,
                m_hideDialogDelay, 
                "" ,
                text, 
                false);
        }

        m_lastTalk = text;
        m_lastTalkTime = Time.time;
    }

    public float GetTimeSinceLastUpdate()
    {
        DateTime dateTime = new DateTime(m_nview.GetZDO().GetLong(ZDOVars.s_lastTime, ZNet.instance.GetTime().Ticks));
        DateTime time = ZNet.instance.GetTime();
        TimeSpan timeSpan = time - dateTime;
        m_nview.GetZDO().Set(ZDOVars.s_lastTime, time.Ticks);
        double timeSinceLastUpdate = timeSpan.TotalSeconds;
        if (timeSinceLastUpdate < 0.0)
        {
            timeSinceLastUpdate = 0.0;
        }
        return (float)timeSinceLastUpdate;
    }
    
    public static List<Fisher> GetAllFishers() => m_allFishers;
    public static Fisher GetFisher(long id)
    {
        foreach (var fisher in m_allFishers)
        {
            if (fisher.m_nview.GetZDO().m_uid.ID == id) return fisher;
        }
        return null;
    }

    public static Fisher GetFisher(ItemDrop.ItemData rod)
    {
        foreach (var fisher in m_allFishers)
        {
            if (fisher.m_rodController.m_fishingRod == rod) return fisher;
        }
        return null;
    }

    public static void UpdateFishBarrelLabels()
    {
        var fishers = GetAllFishers();
        for (int i = 0; i < fishers.Count; ++i)
        {
            var fisher = fishers[i];
            fisher.m_container.m_name = FishermanPlugin.GetFishBarrelLabel();
        }
    }
}
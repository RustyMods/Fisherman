using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Fisherman.Managers;

public static class PrefabManager
{
    public static ZNetScene _scene;
    public static ObjectDB _db;

    [HarmonyPatch(typeof(FejdStartup), nameof(FejdStartup.Awake))]
    private static class FejdStartup_Awake_Patch
    {
        private static void Prefix(FejdStartup __instance)
        {
            _scene = __instance.m_objectDBPrefab.GetComponent<ZNetScene>();
            _db = __instance.m_objectDBPrefab.GetComponent<ObjectDB>();
            Fisherman.Init(__instance);
            BuildPiece.Init();
        }
    }

    [HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
    private static class ZNetScene_Awake_Patch
    {
        private static void Prefix(ZNetScene __instance)
        {
            foreach (var build in BuildPiece.pieces)
            {
                if (!__instance.m_prefabs.Contains(build.prefab))
                    __instance.m_prefabs.Add(build.prefab);
            }
        }
    }

    public static void Register(GameObject prefab)
    {
        if (prefab.GetComponent<ItemDrop>())
        {
            if (!_db.m_items.Contains(prefab)) _db.m_items.Add(prefab);
        }
        if (!_scene.m_prefabs.Contains(prefab)) _scene.m_prefabs.Add(prefab);
    }

    public static bool TryGetPrefab(string name, out GameObject prefab)
    {
        prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(name) :
            _scene.m_prefabs.FirstOrDefault(x => x.name == name);
        if (prefab == null)
        {
            prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(name) : 
                _db.m_items.FirstOrDefault(x => x.name == name);
        }

        return prefab != null;
    }

    public static bool TryGetItemDrop(string name, out ItemDrop item)
    {
        item = null;
        GameObject itemPrefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(name) : 
            _db.m_items.FirstOrDefault(i => i.name == name);
        if (itemPrefab == null) return false;
        if (!itemPrefab.TryGetComponent(out item)) return false;
        return item != null;
    }
}
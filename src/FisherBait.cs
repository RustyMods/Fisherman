using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using JetBrains.Annotations;
using UnityEngine;

namespace Fisherman;

public class FisherBait
{
    public readonly List<FisherBaitData> list = [];
    public FisherBait(List<FisherBaitData> list) => this.list = list;
    public FisherBait(string cfg)
    {
        var lines = cfg.Split(';');
        for (int i = 0; i < lines.Length; ++i)
        {
            var line = lines[i];
            var parts = line.Split(':');
            if (parts.Length < 3) continue;
            var bait = parts[0];
            var fish = parts[1];
            var biomeTrim = parts[2].Trim();
            Heightmap.Biome biome;
            if (Enum.TryParse(biomeTrim, true, out Heightmap.Biome b))
            {
                biome = b;
            }
            else
            {
                biome = Heightmap.Biome.None;
                string[] biomeParts = biomeTrim.Split(',');
                foreach (string bPart in biomeParts)
                {
                    if (Enum.TryParse(bPart.Trim(), true, out Heightmap.Biome p))
                    {
                        biome = biome | p;
                    }
                }
            }
            
            list.Add(new FisherBaitData
            {
                bait = bait,
                fishes = fish.Split(',').ToList(),
                biome = biome,
            });
        }
    }

    public override string ToString()
    {
        return string.Join(";", list.Select(d => d.ToString()));
    }
    
    private static readonly Heightmap.Biome[] _individualBiomes = Enum.GetValues(typeof(Heightmap.Biome))
        .Cast<Heightmap.Biome>()
        .Where(b => b != Heightmap.Biome.None && IsPowerOfTwo((uint)b))
        .ToArray();
    private static bool IsPowerOfTwo(uint x) => x != 0 && (x & (x - 1)) == 0;

    private static int _openBiomeDropdown = -1;
    
    public static readonly ConfigManager.ConfigurationManagerAttributes attributes =
        new ConfigManager.ConfigurationManagerAttributes { CustomDrawer = DrawConfigTable };
    
    public static void DrawConfigTable(ConfigEntryBase cfg)
    {
        var locked = cfg.Description.Tags
            .Select(a =>
                a.GetType().Name == "ConfigurationManagerAttributes"
                    ? (bool?)a.GetType().GetField("ReadOnly")?.GetValue(a)
                    : null).FirstOrDefault(v => v != null) ?? false;
        List<FisherBaitData> list = new FisherBait((string)cfg.BoxedValue).list;
        if (list.Count <= 0)
        {
            list.Add(new FisherBaitData{bait = "", fishes = [], biome = Heightmap.Biome.All});
        }
        List<FisherBaitData> newList = [];
        var wasUpdated = false;

        GUILayout.BeginVertical();
        for (int i = 0; i < list.Count; ++i)
        {
            FisherBaitData dat = list[i];
            GUILayout.BeginHorizontal();

            var newBaitName = GUILayout.TextField(dat.bait, new GUIStyle(GUI.skin.textField){fixedWidth = 140});
            var baitName = locked ? dat.bait : newBaitName;
            wasUpdated = wasUpdated || baitName != dat.bait;

            var oldFish = string.Join(",", dat.fishes);
            var newFishName = GUILayout.TextField(oldFish, new GUIStyle(GUI.skin.textField));
            var fishName = locked ? oldFish : newFishName;
            wasUpdated = wasUpdated || fishName != oldFish;

            var biome = dat.biome;
            if (GUILayout.Button(biome.ToString(), new GUIStyle(GUI.skin.button) { fixedWidth = 140 }) && !locked)
                _openBiomeDropdown = _openBiomeDropdown == i ? -1 : i;

            bool removeClicked = GUILayout.Button("x", new GUIStyle(GUI.skin.button) { fixedWidth = 21 }) && !locked;
            bool addClicked = GUILayout.Button("+", new GUIStyle(GUI.skin.button) { fixedWidth = 21 }) && !locked;

            GUILayout.EndHorizontal();

            if (_openBiomeDropdown == i && !locked)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                foreach (Heightmap.Biome flag in _individualBiomes)
                {
                    bool isSet = biome.HasFlagFast(flag);
                    bool newIsSet = GUILayout.Toggle(isSet, flag.ToString());
                    if (newIsSet != isSet)
                    {
                        biome = newIsSet ? biome | flag : biome & ~flag;
                        wasUpdated = true;
                    }
                }
                GUILayout.EndVertical();
            }

            wasUpdated = wasUpdated || biome != dat.biome;

            if (removeClicked)
            {
                wasUpdated = true;
                if (_openBiomeDropdown == i) _openBiomeDropdown = -1;
            }
            else
            {
                newList.Add(new FisherBaitData{bait = baitName, fishes = fishName.Split(',').ToList(), biome = biome});
            }

            if (addClicked)
            {
                wasUpdated = true;
                newList.Add(new FisherBaitData{bait = "", fishes = [], biome = Heightmap.Biome.All});
            }
        }

        GUILayout.EndVertical();

        if (wasUpdated) cfg.BoxedValue = new FisherBait(newList).ToString();
    }
}

public struct FisherBaitData
{
    public string bait;
    public List<string> fishes;
    public Heightmap.Biome biome;

    public override string ToString()
    {
        return $"{bait}:{string.Join(",", fishes)}:{biome}";
    }
}
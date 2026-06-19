using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Fisherman.Managers;
using UnityEngine;

namespace Fisherman;

public class RequirementList
{
    public readonly List<Requirement> Reqs;

    public RequirementList()
    {
        Reqs = [];
    }

    public RequirementList(List<Requirement> reqs)
    {
        Reqs = reqs;
    }

    public RequirementList(string reqs)
    {
        Reqs = reqs.Split(',').Select(r =>
        {
            var parts = r.Split(':');
            return new Requirement
            {
                itemName = parts[0],
                amount = parts.Length > 1 && int.TryParse(parts[1], out var amount) ? amount : 1,
                recover = parts.Length <= 2 || !bool.TryParse(parts[2], out var recover) || recover
            };
        }).ToList();
    }

    public override string ToString()
    {
        return string.Join(",", Reqs.Select(r => $"{r.itemName}:{r.amount}:{r.recover}"));
    }

    public static Piece.Requirement[] ToPieceRequirements(RequirementList craft)
    {
        List<Piece.Requirement> reqs = [];
        foreach (var requirement in craft.Reqs)
        {
            if (!PrefabManager.TryGetItemDrop(requirement.itemName, out var item))
            {
                FishermanPlugin.LogWarning($"The required item '{requirement.itemName}' does not exist.");
                continue;
            }

            reqs.Add(new Piece.Requirement
            {
                m_resItem = item,
                m_amount = requirement.amount,
                m_recover = requirement.recover
            });
        }

        return reqs.ToArray();
    }

    public static readonly ConfigManager.ConfigurationManagerAttributes attributes =
        new ConfigManager.ConfigurationManagerAttributes { CustomDrawer = DrawConfigTable };
    public static void DrawConfigTable(ConfigEntryBase cfg)
    {
        var locked = cfg.Description.Tags
            .Select(a =>
                a.GetType().Name == "ConfigurationManagerAttributes"
                    ? (bool?)a.GetType().GetField("ReadOnly")?.GetValue(a)
                    : null).FirstOrDefault(v => v != null) ?? false;

        List<Requirement> newReqs = [];
        var wasUpdated = false;

        GUILayout.BeginVertical();
        foreach (var req in new RequirementList((string)cfg.BoxedValue).Reqs)
        {
            GUILayout.BeginHorizontal();

            var amount = req.amount;
            if (int.TryParse(
                    GUILayout.TextField(amount.ToString(), new GUIStyle(GUI.skin.textField) { fixedWidth = 40 }),
                    out var newAmount) && newAmount != amount && !locked)
            {
                amount = newAmount;
                wasUpdated = true;
            }

            var newItemName = GUILayout.TextField(req.itemName, new GUIStyle(GUI.skin.textField));
            var itemName = locked ? req.itemName : newItemName;
            wasUpdated = wasUpdated || itemName != req.itemName;

            var recover = req.recover;
            if (GUILayout.Toggle(req.recover, "Recover", new GUIStyle(GUI.skin.toggle) { fixedWidth = 67 }) !=
                req.recover)
            {
                recover = !recover;
                wasUpdated = true;
            }

            if (GUILayout.Button("x", new GUIStyle(GUI.skin.button) { fixedWidth = 21 }) && !locked)
                wasUpdated = true;
            else
                newReqs.Add(new Requirement { amount = amount, itemName = itemName, recover = recover });

            if (GUILayout.Button("+", new GUIStyle(GUI.skin.button) { fixedWidth = 21 }) && !locked)
            {
                wasUpdated = true;
                newReqs.Add(new Requirement { amount = 1, itemName = "", recover = false });
            }

            GUILayout.EndHorizontal();
        }

        GUILayout.EndVertical();

        if (wasUpdated) cfg.BoxedValue = new RequirementList(newReqs).ToString();
    }
}

public struct Requirement
{
    public string itemName;
    public int amount;
    public bool recover;
}
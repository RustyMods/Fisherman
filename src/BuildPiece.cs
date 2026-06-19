using System.Collections.Generic;
using BepInEx.Configuration;
using Fisherman.Managers;
using UnityEngine;

namespace Fisherman;

public class BuildPiece
{
    public static readonly List<BuildPiece> pieces = [];
    
    public readonly GameObject prefab;
    public readonly Piece piece;
    public readonly RequirementList requirements;
    public Piece.PieceCategory category = Piece.PieceCategory.Misc;

    public ConfigEntry<string> requirementConfig;
    public ConfigEntry<Piece.PieceCategory> categoryConfig;

    public BuildPiece(GameObject prefab)
    {
        this.prefab = prefab;
        piece = prefab.GetComponent<Piece>();
        requirements = new RequirementList();
        pieces.Add(this);
    }

    public void AddRequirement(string item, int amount, bool recover = true)
    {
        requirements.Reqs.Add(new Requirement { itemName = item, amount = amount, recover = recover });
    }

    public void Setup()
    {
        requirementConfig = ConfigManager.config(prefab.name, "Build Cost", requirements.ToString(),
            new ConfigDescription($"Define {prefab.name} piece requirements. Format: ItemId,Amount,Recover(True/False);... " + 
                                  "Separate each entry using ';'." +
                                  "Example: SurtlingCore,10,True;GreydwarfEye,15,True;Wood,20,False", null, RequirementList.attributes));
        requirementConfig.SettingChanged += (sender, args) => LoadRequirements();
        categoryConfig = ConfigManager.config(prefab.name, "Category", category, $"Define {prefab.name} piece build category.");
        categoryConfig.SettingChanged += (sender, args) => LoadCategory();
        if (PrefabManager.TryGetItemDrop("Hammer", out ItemDrop hammer))
        {
            if (!hammer.m_itemData.m_shared.m_buildPieces.m_pieces.Contains(prefab))
                hammer.m_itemData.m_shared.m_buildPieces.m_pieces.Add(prefab);
        }
    }

    public void LoadCategory()
    {
        piece.m_category = categoryConfig.Value;
    }

    public void LoadRequirements()
    {
        piece.m_resources = RequirementList.ToPieceRequirements(requirements);
    }
    
    public static void Init()
    {
        for (int i = 0; i < pieces.Count; ++i)
        {
            BuildPiece buildPiece = pieces[i];
            buildPiece.Setup();
            buildPiece.LoadRequirements();
            buildPiece.LoadCategory();
            PrefabManager.Register(buildPiece.prefab);
        }
    }
    
    
}
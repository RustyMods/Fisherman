using System.Collections.Generic;
using UnityEngine;

namespace Fisherman;

public class VisFisher : MonoBehaviour
{
    public SkinnedMeshRenderer m_bodyModel;
    public Transform m_rightHand;
    public Transform m_leftHand;
    public Transform m_helmet;
    public CapsuleCollider[] m_clothColliders;
    public GameObject m_visual;

    public GameObject AttachItem(
        GameObject itemPrefab,
        int variant,
        Transform joint,
        bool enableEquipEffects = true,
        bool backAttach = false)
    {
        var original = (GameObject)null;
        var offset = itemPrefab.transform.Find("equipoffset");
        var childCount = itemPrefab.transform.childCount;
        for (var index = 0; index < childCount; ++index)
        {
            var child = itemPrefab.transform.GetChild(index);
            if (backAttach && child.gameObject.name == "attach_back")
            {
                original = child.gameObject;
                break;
            }

            if (child.gameObject.name == "attach" || (!backAttach && child.gameObject.name == "attach_skin"))
            {
                original = child.gameObject;
                break;
            }
        }

        if (original == null) return null;
        var instance = Instantiate(original);
        instance.SetActive(true);
        VisEquipment.CleanupInstance(instance);
        if (enableEquipEffects)
            VisEquipment.EnableEquippedEffects(instance);
        if (original.name == "attach_skin")
        {
            instance.transform.SetParent(m_bodyModel.transform.parent);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            foreach (var componentsInChild in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                componentsInChild.rootBone = m_bodyModel.rootBone;
                componentsInChild.bones = m_bodyModel.bones;
            }
        }
        else
        {
            instance.transform.SetParent(joint);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
        }

        if (offset != null)
        {
            instance.transform.localPosition += offset.position;
            instance.transform.localRotation *= offset.rotation;
        }

        instance.GetComponentInChildren<IEquipmentVisual>()?.Setup(variant);
        return instance;
    }

    public List<GameObject> AttachArmor(GameObject itemPrefab, int variant = -1)
    {
        List<GameObject> gameObjectList = [];

        var childCount = itemPrefab.transform.childCount;
        for (var index = 0; index < childCount; ++index)
        {
            var child1 = itemPrefab.transform.GetChild(index);
            if (child1.gameObject.name.CustomStartsWith("attach_"))
            {
                var aName = child1.gameObject.name.Substring(7);
                GameObject instance;
                if (aName == "skin")
                {
                    instance = Instantiate(child1.gameObject, m_bodyModel.transform.position,
                        m_bodyModel.transform.parent.rotation, m_bodyModel.transform.parent);
                    instance.SetActive(true);
                    foreach (var componentsInChild in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        componentsInChild.rootBone = m_bodyModel.rootBone;
                        componentsInChild.bones = m_bodyModel.bones;
                    }

                    foreach (Cloth componentsInChild in instance.GetComponentsInChildren<Cloth>())
                        if (this.m_clothColliders.Length != 0)
                        {
                            if (componentsInChild.capsuleColliders.Length != 0)
                            {
                                var capsuleColliderList =
                                    new List<CapsuleCollider>((IEnumerable<CapsuleCollider>)this.m_clothColliders);
                                capsuleColliderList.AddRange(
                                    (IEnumerable<CapsuleCollider>)componentsInChild.capsuleColliders);
                                componentsInChild.capsuleColliders = capsuleColliderList.ToArray();
                            }
                            else
                            {
                                componentsInChild.capsuleColliders = this.m_clothColliders;
                            }
                        }
                }
                else
                {
                    var child2 = Utils.FindChild(this.m_visual.transform, aName);
                    if (child2 == null)
                    {
                        ZLog.LogWarning($"Missing joint {aName} in item {itemPrefab.name}");
                        continue;
                    }

                    instance = Instantiate(child1.gameObject);
                    instance.SetActive(true);
                    // ReSharper disable once Unity.InstantiateWithoutParent
                    instance.transform.SetParent(child2);
                    instance.transform.localPosition = Vector3.zero;
                    instance.transform.localRotation = Quaternion.identity;
                }

                if (variant >= 0)
                    instance.GetComponentInChildren<IEquipmentVisual>()?.Setup(variant);
                VisEquipment.CleanupInstance(instance);
                VisEquipment.EnableEquippedEffects(instance);
                gameObjectList.Add(instance);
            }
        }

        if (itemPrefab.TryGetComponent(out ItemDrop item))
        {
            switch (item.m_itemData.m_shared.m_itemType)
            {
                case ItemDrop.ItemData.ItemType.Chest:
                    SetChestTex(item);
                    break;
                case ItemDrop.ItemData.ItemType.Legs:
                    SetLegTex(item);
                    break;
            }
        }

        return gameObjectList;
    }

    public void SetChestTex(ItemDrop item)
    {
        if (!item.m_itemData.m_shared.m_armorMaterial) return;
        m_bodyModel.material.SetTexture("_ChestTex", item.m_itemData.m_shared.m_armorMaterial.GetTexture("_ChestTex"));
        m_bodyModel.material.SetTexture("_ChestBumpMap", item.m_itemData.m_shared.m_armorMaterial.GetTexture("_ChestBumpMap"));
        m_bodyModel.material.SetTexture("_ChestMetal", item.m_itemData.m_shared.m_armorMaterial.GetTexture("_ChestMetal"));
    }

    public void SetLegTex(ItemDrop item)
    {
        if (!item.m_itemData.m_shared.m_armorMaterial) return;

        m_bodyModel.material.SetTexture("_LegsTex", item.m_itemData.m_shared.m_armorMaterial.GetTexture("_LegsTex"));
        m_bodyModel.material.SetTexture("_LegsBumpMap", item.m_itemData.m_shared.m_armorMaterial.GetTexture("_LegsBumpMap"));
        m_bodyModel.material.SetTexture("_LegsMetal", item.m_itemData.m_shared.m_armorMaterial.GetTexture("_LegsMetal"));
    }
}
using System.Text;
using UnityEngine;

namespace Fisherman;

public class FisherHover : MonoBehaviour, Interactable, Hoverable
{
    public Container m_container;
    public void Awake()
    {
        m_container = transform.parent.GetComponentInChildren<Container>();
    }

    public bool Interact(Humanoid user, bool hold, bool alt) => m_container.Interact(user, hold, alt);

    public bool UseItem(Humanoid user, ItemDrop.ItemData item) => m_container.UseItem(user, item);

    public string GetHoverText()
    {
        StringBuilder sb = new StringBuilder();
        sb.Append(FishermanPlugin.GetFishermanLabel());
        if (m_container.m_checkGuardStone && !PrivateArea.CheckAccess(transform.position, flash: false))
        {
            sb.Append("\n$piece_noaccess");
            return Localization.instance.Localize(sb.ToString());
        }

        sb.Append(m_container.m_inventory.NrOfItems() != 0
            ? "\n[<color=yellow><b>$KEY_Use</b></color>] $piece_container_open $msg_stackall_hover"
            : " ( $piece_container_empty )");

        return Localization.instance.Localize(sb.ToString());
    }

    public string GetHoverName() => m_container.GetHoverName();
}
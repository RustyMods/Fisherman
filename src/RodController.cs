using HarmonyLib;
using UnityEngine;

namespace Fisherman;

public class RodController : MonoBehaviour
{ 
    private static readonly int FishingRodThrow = Animator.StringToHash("fishingrod_throw");
    private static readonly int FishingRodCharge = Animator.StringToHash("fishingrod_charge");

    public ZNetView m_nview;
    public Fisher m_fisher;
    private GameObject m_previousProjectile;
    public GameObject m_previousFloat;
    private readonly AnimationCurve m_animCurve = AnimationCurve.Linear(0.0f, 0.0f, 1f, 1f);
    public float m_caughtFishTimer;
    public Transform m_rodTop;
    public ItemDrop.ItemData m_fishingRod;
    public ZSyncAnimation m_zanim;
    public Transform m_player;
    public CapsuleCollider m_playerCollider;
    private bool m_wasReeling;
    
    public void Awake()
    {
        m_nview = GetComponent<ZNetView>();
        m_zanim = GetComponent<ZSyncAnimation>();
        m_fisher = GetComponent<Fisher>();

        if (m_nview.GetZDO() == null) return;
        m_zanim.SetFloat(Humanoid.s_statef, (float)ItemDrop.ItemData.AnimationState.FishingRod);
        m_zanim.SetInt(Humanoid.s_statei, (int)ItemDrop.ItemData.AnimationState.FishingRod);
        m_fishingRod = m_fishingRod.Clone();
        m_player = m_fisher.m_player;
    }

    public void StartThrow()
    {
        if (!m_nview.IsOwner() || m_previousFloat != null || IsInvoking(nameof(StartThrow))) return;

        m_wasReeling = false;
        m_zanim.SetBool(FishingRodCharge, true);
        Invoke(nameof(ThrowFishingRod), UnityEngine.Random.Range(1f, 2f));
    }
    
    public void ThrowFishingRod()
    {
        m_zanim.SetTrigger("fishingrod_throw");
        m_zanim.SetBool(FishingRodCharge, false);
        
        Invoke(nameof(LaunchProjectile), 0.3f);
    }

    private void LaunchProjectile()
    {
        if (m_previousFloat != null)
        {
            ZNetScene.instance.Destroy(m_previousFloat);
            m_previousFloat = null;
        }
        
        var num1 = m_fishingRod.m_shared.m_attack.m_projectileVel;
        var projectileVelMin = m_fishingRod.m_shared.m_attack.m_projectileVelMin;
        var num2 = m_fishingRod.m_shared.m_attack.m_projectileAccuracy;
        var attackHeight = m_fishingRod.m_shared.m_attack.m_attackHeight;
        var attackRange = m_fishingRod.m_shared.m_attack.m_attackRange;
        var attackOffset = m_fishingRod.m_shared.m_attack.m_attackOffset;
        var projectileAccuracyMin = m_fishingRod.m_shared.m_attack.m_projectileAccuracyMin;
        var projectileSpawnPoint = m_rodTop.position + m_player.transform.up * attackHeight + m_player.transform.forward * attackRange + m_player.transform.right * attackOffset;
        var launchAngle = m_fishingRod.m_shared.m_attack.m_launchAngle;
        var aimDir = m_player.forward;

        num2 = Mathf.Lerp(projectileAccuracyMin, num2, Mathf.Pow(1f, 0.5f));
        num1 = Mathf.Lerp(projectileVelMin, num1, m_animCurve.Evaluate(UnityEngine.Random.Range(0.5f, 1f)));
        
        aimDir = Quaternion.AngleAxis(launchAngle, Vector3.Cross(Vector3.up, aimDir)) * aimDir;
        if (m_previousProjectile != null)
        {
            ZNetScene.instance.Destroy(m_previousProjectile);
            m_previousProjectile = null;
        }

        var lhs = aimDir;
        var axis = Vector3.Cross(lhs, Vector3.up);
        Quaternion quaternion = Quaternion.AngleAxis(UnityEngine.Random.Range(-num2, num2), Vector3.up);
        Vector3 vector3 = Quaternion.AngleAxis(UnityEngine.Random.Range(-num2, num2), axis) * lhs;
        Vector3 forward = quaternion * vector3;
        GameObject go = Instantiate(
            m_fishingRod.m_shared.m_attack.m_attackProjectile,
            projectileSpawnPoint, 
            Quaternion.LookRotation(forward));
        var component = go.GetComponent<Projectile>();
        component.Setup(null, forward * num1, 0f, new HitData(), m_fishingRod, null);
        component.m_startPoint = m_playerCollider.bounds.center;
        component.m_startPoint.y = component.transform.position.y;
        component.m_haveStartPoint = true;
        if (go.TryGetComponent(out LineConnect lineConnect))
        {
            lineConnect.SetPeer(m_nview.GetZDO().m_uid);
        }
        m_previousProjectile = go;
    }
    
    public void SetupFloat(FishingFloat fishingFloat)
    {
        long userID = m_nview.GetZDO().m_uid.ID;
        fishingFloat.m_nview.GetZDO().Set(ZDOVars.s_rodOwner, userID);
        fishingFloat.m_rodLine.SetPeer(m_nview.GetZDO().m_uid);
        if (!string.IsNullOrEmpty(m_fisher.m_lastFishBait))
        {
            fishingFloat.m_nview.GetZDO().Set(ZDOVars.s_bait, m_fisher.m_lastFishBait);
        }
        fishingFloat.m_lineLength = Vector3.Distance(m_rodTop.position, fishingFloat.transform.position);

        if (m_previousFloat != null)
        {
            ZNetScene.instance.Destroy(m_previousFloat);
            m_previousFloat = null;
        }
            
        m_previousFloat = fishingFloat.gameObject;
        m_caughtFishTimer = 0.0f;
        m_wasReeling = false;
    }

    public string GetFishermanBait()
    {
        var bait = m_fisher.m_nview.GetZDO().GetString(ZDOVars.s_bait);
        if (string.IsNullOrEmpty(bait)) bait = m_fisher.m_lastFishBait;
        return bait;
    }
    
    public void UpdateFloat(FishingFloat fishingFloat)
    {
        string bait = fishingFloat.m_nview.GetZDO().GetString(ZDOVars.s_bait);
        if (string.IsNullOrEmpty(bait))
        {
            fishingFloat.m_nview.GetZDO().Set(ZDOVars.s_bait, GetFishermanBait());
        }

        Fish fish = fishingFloat.GetCatch();
        
        float magnitude = (m_rodTop.position - fishingFloat.transform.position).magnitude;

        if (fish && Random.value > 0.5f)
        {
            float pullSpeed = Mathf.Lerp(
                fishingFloat.m_pullLineSpeed, 
                fishingFloat.m_pullLineSpeedMaxSkill,
                Random.Range(0f, 1f));

            pullSpeed /= 2;
        
            fishingFloat.m_lineLength -= Time.fixedDeltaTime * pullSpeed;

            m_wasReeling = true;
        }

        fishingFloat.TryToHook();

        if (fishingFloat.m_lineLength <= 0.1f && fish)
        {
            // if fish is caught, release after 5 seconds
            m_caughtFishTimer += Time.fixedDeltaTime;
            if (m_caughtFishTimer > 5f)
            {
                fish.OnHooked(null);
                m_previousFloat = null;
                fishingFloat.m_nview.Destroy();
                m_caughtFishTimer = 0.0f;
                StartThrow();
                return;
            }
        }

        if (m_wasReeling && !fish)
        {
            // if fish was picked up while reeling
            m_previousFloat = null;
            fishingFloat.m_nview.Destroy();
            m_caughtFishTimer = 0.0f;
            StartThrow();
            return;
        }
        
        fishingFloat.m_rodLine.SetSlack((1f - Utils.LerpStep(fishingFloat.m_lineLength / 2f, fishingFloat.m_lineLength, magnitude)) * fishingFloat.m_maxLineSlack);
       
        if (magnitude - fishingFloat.m_lineLength > fishingFloat.m_breakDistance ||
            magnitude > fishingFloat.m_maxDistance)
        {
            fishingFloat.m_nview.Destroy();
            m_previousFloat = null;
            m_caughtFishTimer = 0.0f;
        }
        else
        {
            if (fish)
            {
                Utils.Pull(
                    fishingFloat.m_body, 
                    fish.transform.position, 
                    0.5f, 
                    0.3f, 
                    fishingFloat.m_moveForce,
                    0.3f);
            }

            Utils.Pull(
                fishingFloat.m_body, 
                m_rodTop.transform.position, 
                fishingFloat.m_lineLength,
                fishingFloat.m_moveForce, 
                1f, 
                0.3f);
        }
    }
    
    [HarmonyPatch(typeof(FishingFloat), nameof(FishingFloat.Setup))]
    private static class FishingFloat_Setup_Patch
    {
        private static bool Prefix(FishingFloat __instance, Character owner, ItemDrop.ItemData item)
        {
            if (owner != null || item == null) return true;

            Fisher fisher = Fisher.GetFisher(item);
            if (fisher == null) return true;
            
            fisher.m_rodController.SetupFloat(__instance);
            
            return false;
        }
    }

    [HarmonyPatch(typeof(FishingFloat), nameof(FishingFloat.FixedUpdate))]
    private static class FishingFloat_FixedUpdate_Patch
    {
        private static bool Prefix(FishingFloat __instance)
        {
            if (!__instance.m_nview.IsOwner()) return false;
            long fisherId = __instance.m_nview.GetZDO().GetLong(ZDOVars.s_rodOwner);
            Fisher fisher = Fisher.GetFisher(fisherId);
            if (fisher == null)
            {
                return true;
            }
            
            fisher.m_rodController.UpdateFloat(__instance);
            return false;
        } 
    }
}
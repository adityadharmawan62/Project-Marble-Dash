using System.Collections;
using UnityEngine;
using Photon.Pun;

[RequireComponent(typeof(MarbleBase))]
public class MarbleSkillController : MonoBehaviourPun
{
    [Header("=== PENGATURAN DASH ===")]
    [SerializeField] private float dashDuration = 3f;
    [SerializeField] private float dashMultiplier = 2f;

    [Header("=== PENGATURAN FREEZE ===")]
    [SerializeField] private float freezeDuration = 3f;

    [Header("=== PENGATURAN PROTECTION BALL ===")]
    [SerializeField] private GameObject protectionBallPrefab;
    [SerializeField] private float protectionDuration = 6f;
    [SerializeField] private float orbitRadius = 1.5f;
    [SerializeField] private float orbitSpeed = 240f;
    [SerializeField] private float protectionBounceForce = 18f;

    [Header("=== PENGATURAN BULLET ===")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private float bulletSpawnOffset = 0.9f;

    private MarbleBase marble;
    private Coroutine dashRoutine;
    private Coroutine freezeRoutine;
    private Coroutine protectionRoutine;
    private GameObject activeProtectionOrb;

    private void Awake()
    {
        marble = GetComponent<MarbleBase>();
    }

    public void ActivateSkill(SkillType type)
    {
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null)
        {
            photonView.RPC(nameof(RPC_ExecuteSkill), RpcTarget.All, (int)type);
        }
        else
        {
            ExecuteSkillLocal(type);
        }
    }

    [PunRPC]
    private void RPC_ExecuteSkill(int skillIndex)
    {
        ExecuteSkillLocal((SkillType)skillIndex);
    }

    private void ExecuteSkillLocal(SkillType type)
    {
        switch (type)
        {
            case SkillType.Dash:
                if (dashRoutine != null) StopCoroutine(dashRoutine);
                dashRoutine = StartCoroutine(DashRoutine());
                break;

            case SkillType.Freeze:
                TriggerFreezeOthers();
                break;

            case SkillType.ProtectionBall:
                if (protectionRoutine != null) StopCoroutine(protectionRoutine);
                protectionRoutine = StartCoroutine(ProtectionBallRoutine());
                break;

            case SkillType.Bullet:
                FireEightDirectionBullets();
                break;
        }
    }

    // 1. DASH: Kecepatan bertambah 2x lipat
    private IEnumerator DashRoutine()
    {
        marble.SetSpeedMultiplier(dashMultiplier);
        yield return new WaitForSeconds(dashDuration);
        marble.SetSpeedMultiplier(1f);
        dashRoutine = null;
    }

    // 2. FREEZE: Bekukan semua player/NPC lain selama 3 detik
    private void TriggerFreezeOthers()
    {
        MarbleSkillController[] allMarbles = FindObjectsByType<MarbleSkillController>(FindObjectsSortMode.None);
        foreach (MarbleSkillController otherHandler in allMarbles)
        {
            if (otherHandler != this)
            {
                otherHandler.ApplyFreeze(freezeDuration);
            }
        }
    }

    public void ApplyFreeze(float duration)
    {
        if (freezeRoutine != null) StopCoroutine(freezeRoutine);
        freezeRoutine = StartCoroutine(FreezeRoutine(duration));
    }

    private IEnumerator FreezeRoutine(float duration)
    {
        marble.SetFrozen(true);
        yield return new WaitForSeconds(duration);
        marble.SetFrozen(false);
        freezeRoutine = null;
    }

    // 3. PROTECTION BALL: 1 bola mengitari player & memantulkan lawan
    private IEnumerator ProtectionBallRoutine()
    {
        if (activeProtectionOrb != null) Destroy(activeProtectionOrb);

        if (protectionBallPrefab != null)
        {
            activeProtectionOrb = Instantiate(protectionBallPrefab, transform.position, Quaternion.identity);
            if (activeProtectionOrb.TryGetComponent(out ProtectionBall orb))
            {
                orb.Initialize(marble, orbitRadius, orbitSpeed, protectionBounceForce);
            }
        }

        yield return new WaitForSeconds(protectionDuration);

        if (activeProtectionOrb != null)
        {
            Destroy(activeProtectionOrb);
            activeProtectionOrb = null;
        }
        protectionRoutine = null;
    }

    // 4. BULLET: Tembak 8 peluru ke 8 arah horizontal (kelipatan 45 derajat)
    private void FireEightDirectionBullets()
    {
        if (bulletPrefab == null) return;

        for (int i = 0; i < 8; i++)
        {
            float angleDeg = i * 45f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)).normalized;

            Vector3 spawnPos = transform.position + dir * bulletSpawnOffset;
            GameObject bulletObj = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(dir));

            if (bulletObj.TryGetComponent(out SkillBullet bullet))
            {
                bullet.Initialize(marble, dir);
            }
        }
    }
}
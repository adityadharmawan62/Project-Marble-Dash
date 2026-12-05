using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public enum SkillType
{
    Bomb,
    Freeze,
    Missile,
    ProtectionBall,
    Bullet
}

public class MarbleSkillController : MonoBehaviour
{
    [Header("Pengaturan Alur & Cooldown")]
    [SerializeField] private float rouletteDuration = 2.0f;
    [SerializeField] private float postSkillCooldown = 3.0f;

    [Header("Prefab Skill (Taruh di folder Resources jika pakai Photon)")]
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private GameObject missilePrefab;
    [SerializeField] private GameObject protectionBallPrefab;
    [SerializeField] private GameObject bulletPrefab;

    [Header("Parameter Skill")]
    [SerializeField] private float freezeDuration = 3f;
    [SerializeField] private float protectionDuration = 6f;
    [SerializeField] private float bombSpawnOffsetBack = 1.2f;
    [SerializeField] private Transform finishLineReference; // Opsional, otomatis dicari jika kosong

    private MarbleBase marble;
    private Rigidbody rb;
    private PhotonView photonView;
    private bool isBusyOrCooldown = false;

    public bool CanPickupItem => !isBusyOrCooldown;

    private void Awake()
    {
        marble = GetComponent<MarbleBase>();
        rb = GetComponent<Rigidbody>();
        photonView = GetComponent<PhotonView>();
    }

    private void Start()
    {
        if (finishLineReference == null)
        {
            var npc = GetComponent<NPCMarbleController>();
            if (npc != null && npc.finishLine != null)
            {
                finishLineReference = npc.finishLine;
            }
            else
            {
                GameObject finishObj = GameObject.FindGameObjectWithTag("Finish");
                if (finishObj != null) finishLineReference = finishObj.transform;
            }
        }
    }

    public bool TryTriggerSkillBox()
    {
        if (!CanPickupItem) return false;
        if (!marble.IsLocallySimulated()) return false;

        StartCoroutine(SkillRoutine());
        return true;
    }

    private IEnumerator SkillRoutine()
    {
        isBusyOrCooldown = true;

        // 1. Pilih skill secara acak
        SkillType[] allSkills = (SkillType[])System.Enum.GetValues(typeof(SkillType));
        SkillType chosenSkill = allSkills[Random.Range(0, allSkills.Length)];

        // 2. Jalankan UI Roulette Mario Kart jika ini adalah Player Lokal
        bool isLocalHumanPlayer = GetComponent<PlayerMarbleController>() != null && marble.IsLocallySimulated();
        if (isLocalHumanPlayer && SkillRouletteUI.Instance != null)
        {
            yield return StartCoroutine(SkillRouletteUI.Instance.PlayRoulette(chosenSkill, rouletteDuration));
        }
        else
        {
            // NPC tetap menunggu durasi yang sama agar adil
            yield return new WaitForSeconds(rouletteDuration);
        }

        // 3. Langsung jalankan efek skill yang terpilih
        float skillActiveTime = ExecuteSkill(chosenSkill);

        // 4. Tunggu durasi efek skill selesai (jika skill bertipe durasi) + tambahan cooldown
        if (skillActiveTime > 0f)
        {
            yield return new WaitForSeconds(skillActiveTime);
        }

        yield return new WaitForSeconds(postSkillCooldown);

        // 5. Buka kunci agar bisa mengambil skill item lagi
        isBusyOrCooldown = false;
    }

    private float ExecuteSkill(SkillType skill)
    {
        switch (skill)
        {
            case SkillType.Bomb:
                SpawnBomb();
                return 0f;

            case SkillType.Freeze:
                TriggerFreezeAllOthers();
                return freezeDuration;

            case SkillType.Missile:
                SpawnMissile();
                return 0f;

            case SkillType.ProtectionBall:
                SpawnProtectionBall();
                return protectionDuration;

            case SkillType.Bullet:
                Spawn8Bullets();
                return 0f;
        }
        return 0f;
    }

    // --- IMPLEMENTASI 5 SKILL ---

    private void SpawnBomb()
    {
        Vector3 moveBackDir = rb.linearVelocity.sqrMagnitude > 0.2f
            ? -new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).normalized
            : -transform.forward;

        Vector3 spawnPos = transform.position + moveBackDir * bombSpawnOffsetBack;

        GameObject bombObj = InstantiateNetworkOrLocal(bombPrefab, spawnPos, Quaternion.identity);
        if (bombObj.TryGetComponent(out SkillBomb bomb))
        {
            bomb.Initialize(marble);
        }
    }

    private void TriggerFreezeAllOthers()
    {
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null)
        {
            photonView.RPC(nameof(RPC_ApplyFreeze), RpcTarget.Others, freezeDuration);
        }
        else
        {
            ApplyFreezeLocal(freezeDuration);
        }
    }

    [PunRPC]
    private void RPC_ApplyFreeze(float duration)
    {
        ApplyFreezeLocal(duration);
    }

    private void ApplyFreezeLocal(float duration)
    {
        foreach (MarbleBase target in MarbleBase.ActiveMarbles)
        {
            if (target != null && target != marble)
            {
                StartCoroutine(FreezeTargetCoroutine(target, duration));
            }
        }
    }

    private IEnumerator FreezeTargetCoroutine(MarbleBase target, float duration)
    {
        target.SetFrozen(true);
        yield return new WaitForSeconds(duration);
        if (target != null)
        {
            target.SetFrozen(false);
        }
    }

    private void SpawnMissile()
    {
        MarbleBase leadingEnemy = FindLeadingEnemy();
        Vector3 forwardDir = rb.linearVelocity.sqrMagnitude > 0.2f
            ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).normalized
            : transform.forward;

        Vector3 spawnPos = transform.position + forwardDir * 1.2f;
        GameObject missileObj = InstantiateNetworkOrLocal(missilePrefab, spawnPos, Quaternion.LookRotation(forwardDir));

        if (missileObj.TryGetComponent(out SkillMissile missile))
        {
            missile.Initialize(marble, leadingEnemy);
        }
    }

    private MarbleBase FindLeadingEnemy()
    {
        MarbleBase bestTarget = null;
        int highestCheckpoint = -999;
        float closestDistToFinish = float.MaxValue;

        foreach (MarbleBase candidate in MarbleBase.ActiveMarbles)
        {
            if (candidate == null || candidate == marble) continue;

            int cp = candidate.CurrentCheckpointIndex;
            float distToFinish = finishLineReference != null
                ? Vector3.Distance(candidate.transform.position, finishLineReference.position)
                : Vector3.Distance(transform.position, candidate.transform.position);

            // Prioritaskan checkpoint tertinggi; jika sama, pilih yang paling dekat ke garis finish
            if (cp > highestCheckpoint || (cp == highestCheckpoint && distToFinish < closestDistToFinish))
            {
                highestCheckpoint = cp;
                closestDistToFinish = distToFinish;
                bestTarget = candidate;
            }
        }
        return bestTarget;
    }

    private void SpawnProtectionBall()
    {
        GameObject protObj = InstantiateNetworkOrLocal(protectionBallPrefab, transform.position, Quaternion.identity);
        if (protObj.TryGetComponent(out SkillProtectionBall prot))
        {
            prot.Initialize(marble, protectionDuration);
        }
    }

    private void Spawn8Bullets()
    {
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f; // 360 / 8 = 45 derajat per arah horizontal
            Quaternion rot = Quaternion.Euler(0f, angle, 0f);
            Vector3 dir = rot * Vector3.forward;
            Vector3 spawnPos = transform.position + dir * 0.9f;

            GameObject bulletObj = InstantiateNetworkOrLocal(bulletPrefab, spawnPos, rot);
            if (bulletObj.TryGetComponent(out SkillBullet bullet))
            {
                bullet.Initialize(marble, dir);
            }
        }
    }

    private GameObject InstantiateNetworkOrLocal(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            // Pastikan prefab diletakkan di folder Assets/Resources/
            return PhotonNetwork.Instantiate(prefab.name, pos, rot);
        }
        return Instantiate(prefab, pos, rot);
    }
}
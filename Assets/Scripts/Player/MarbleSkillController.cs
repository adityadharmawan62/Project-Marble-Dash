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

public class MarbleSkillController : MonoBehaviourPun
{
    [Header("Pengaturan Alur & Cooldown")]
    [SerializeField] private float rouletteDuration = 2.0f;
    [SerializeField] private float postSkillCooldown = 3.0f;

    [Header("Prefab Skill (Wajib ada di folder Assets/Resources/)")]
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private GameObject missilePrefab;
    [SerializeField] private GameObject protectionBallPrefab;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private GameObject freezeVisualPrefab;

    [Header("Parameter Skill")]
    [SerializeField] private float freezeDuration = 3f;
    [SerializeField] private float protectionDuration = 6f;
    [SerializeField] private float bombSpawnOffsetBack = 1.2f;
    [SerializeField] private Transform finishLineReference;

    private PlayerMarbleController marble;
    private Rigidbody rb;
    private bool isBusyOrCooldown = false;

    public bool CanPickupItem => !isBusyOrCooldown;

    private void Awake()
    {
        marble = GetComponent<PlayerMarbleController>();
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        // Jika belum terisi manual, cari otomatis objek garis finish di Scene saat di-spawn
        if (finishLineReference == null)
        {
            GameObject finishObj = GameObject.FindGameObjectWithTag("Finish");
            if (finishObj != null)
            {
                finishLineReference = finishObj.transform;
            }
            else
            {
                Debug.LogWarning("[MarbleSkillController] Objek dengan tag 'Finish' tidak ditemukan di Scene!");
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

        SkillType[] allSkills = (SkillType[])System.Enum.GetValues(typeof(SkillType));
        SkillType chosenSkill = allSkills[Random.Range(0, allSkills.Length)];

        if (SkillRouletteUI.Instance != null)
        {
            yield return StartCoroutine(SkillRouletteUI.Instance.PlayRoulette(chosenSkill, rouletteDuration));
        }
        else
        {
            yield return new WaitForSeconds(rouletteDuration);
        }

        float skillActiveTime = ExecuteSkill(chosenSkill);

        if (skillActiveTime > 0f)
        {
            yield return new WaitForSeconds(skillActiveTime);
        }

        yield return new WaitForSeconds(postSkillCooldown);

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
        if (bombObj != null && bombObj.TryGetComponent(out SkillBomb bomb))
        {
            bomb.Initialize(marble);
        }
    }

    private void TriggerFreezeAllOthers()
    {
        foreach (PlayerMarbleController target in PlayerMarbleController.ActiveMarbles)
        {
            if (target == null || target == marble) continue;

            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && target.photonView != null)
            {
                // 1. Kirim RPC fisik/status beku hanya ke pemilik kelereng lawan
                target.photonView.RPC(nameof(PlayerMarbleController.RPC_ApplyFreezeDuration), target.photonView.Owner, freezeDuration);

                // 2. Kirim RPC ke SEMUA pemain (RpcTarget.All) agar visual es muncul di layar semua orang
                photonView.RPC(nameof(RPC_SpawnFreezeVisual), RpcTarget.All, target.photonView.ViewID, freezeDuration);
            }
            else
            {
                StartCoroutine(FreezeOfflineTargetCoroutine(target, freezeDuration));
            }
        }
    }

    // RPC untuk memunculkan efek visual freeze secara lokal di semua klien
    [PunRPC]
    private void RPC_SpawnFreezeVisual(int targetViewID, float duration)
    {
        PhotonView targetView = PhotonView.Find(targetViewID);
        if (targetView != null)
        {
            AttachFreezeVisual(targetView.transform, duration);

            // Putar SFX freeze hanya jika kelereng yang terkena efek adalah local player
            if (targetView.TryGetComponent(out PlayerMarbleController targetMarble) && targetMarble.IsLocalControlled)
            {
                if (AudioManager.instance != null)
                {
                    AudioManager.instance.PlaySound(SoundType.sfxFreeze);
                }
            }
        }
    }

    private IEnumerator FreezeOfflineTargetCoroutine(PlayerMarbleController target, float duration)
    {
        target.SetFrozen(true);
        AttachFreezeVisual(target.transform, duration); // Pasang visual saat offline

        // Putar SFX freeze saat offline jika target adalah local player
        if (target.IsLocalControlled && AudioManager.instance != null)
        {
            AudioManager.instance.PlaySound(SoundType.sfxFreeze);
        }

        yield return new WaitForSeconds(duration);
        if (target != null) target.SetFrozen(false);
    }

    // Fungsi pembantu untuk menempelkan visual es dari Pool & mengembalikannya setelah durasi habis
    private void AttachFreezeVisual(Transform targetTransform, float duration)
    {
        if (freezeVisualPrefab == null || targetTransform == null) return;

        GameObject iceObj = SkillPoolManager.Instance != null
            ? SkillPoolManager.Instance.SpawnLocal(freezeVisualPrefab, targetTransform.position, Quaternion.identity)
            : Instantiate(freezeVisualPrefab, targetTransform.position, Quaternion.identity);

        iceObj.transform.SetParent(targetTransform);
        iceObj.transform.localPosition = Vector3.zero;
        iceObj.transform.localRotation = Quaternion.identity;

        StartCoroutine(ReturnFreezeVisualRoutine(iceObj, duration));
    }

    private IEnumerator ReturnFreezeVisualRoutine(GameObject iceObj, float duration)
    {
        yield return new WaitForSeconds(duration);

        if (iceObj != null)
        {
            if (SkillPoolManager.Instance != null)
            {
                SkillPoolManager.Instance.DespawnLocal(iceObj);
            }
            else
            {
                Destroy(iceObj);
            }
        }
    }

    private void SpawnMissile()
    {
        PlayerMarbleController leadingEnemy = FindLeadingEnemy();
        Vector3 forwardDir = rb.linearVelocity.sqrMagnitude > 0.2f
            ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).normalized
            : transform.forward;

        Vector3 spawnPos = transform.position + forwardDir * 1.2f;
        GameObject missileObj = InstantiateNetworkOrLocal(missilePrefab, spawnPos, Quaternion.LookRotation(forwardDir));

        if (missileObj != null && missileObj.TryGetComponent(out SkillMissile missile))
        {
            missile.Initialize(marble, leadingEnemy);
        }
    }

    private PlayerMarbleController FindLeadingEnemy()
    {
        PlayerMarbleController bestTarget = null;
        int highestCheckpoint = -999;
        float closestDistToFinish = float.MaxValue;

        foreach (PlayerMarbleController candidate in PlayerMarbleController.ActiveMarbles)
        {
            // Abaikan diri sendiri dan lawan yang sudah mencapai garis finish
            if (candidate == null || candidate == marble || candidate.HasFinished) continue;

            int cp = candidate.CurrentCheckpointIndex;
            float distToFinish = finishLineReference != null
                ? Vector3.Distance(candidate.transform.position, finishLineReference.position)
                : Vector3.Distance(transform.position, candidate.transform.position);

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
        if (protObj != null && protObj.TryGetComponent(out SkillProtectionBall prot))
        {
            prot.Initialize(marble, protectionDuration);
        }
    }

    private void Spawn8Bullets()
    {
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom && photonView != null)
        {
            photonView.RPC(nameof(RPC_PlayBulletSFX), RpcTarget.All);
        }
        else
        {
            RPC_PlayBulletSFX();
        }

        int ownerID = (marble != null && marble.photonView != null) ? marble.photonView.ViewID : -1;

        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            Quaternion rot = Quaternion.Euler(0f, angle, 0f);
            Vector3 dir = rot * Vector3.forward;
            Vector3 spawnPos = transform.position + dir * 1.1f; // Perlebar sedikit jarak spawn agar tidak menyentuh collider pemilik

            if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            {
                // Kirim ownerID dan arah langsung lewat InstantiationData (anti race-condition & tanpa AllBuffered)
                object[] customData = new object[] { ownerID, dir };
                PhotonNetwork.Instantiate(bulletPrefab.name, spawnPos, rot, 0, customData);
            }
            else
            {
                GameObject bulletObj = InstantiateNetworkOrLocal(bulletPrefab, spawnPos, rot);
                if (bulletObj != null && bulletObj.TryGetComponent(out SkillBullet bullet))
                {
                    bullet.Initialize(marble, dir);
                }
            }
        }
    }

    [PunRPC]
    private void RPC_PlayBulletSFX()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.PlaySound(SoundType.sfxBullet);
        }
    }

    private GameObject InstantiateNetworkOrLocal(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        if (prefab == null) return null;

        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            // Otomatis menggunakan SkillPoolManager karena sudah didaftarkan ke PhotonNetwork.PrefabPool
            return PhotonNetwork.Instantiate(prefab.name, pos, rot);
        }

        if (SkillPoolManager.Instance != null)
        {
            return SkillPoolManager.Instance.SpawnLocal(prefab, pos, rot);
        }

        return Instantiate(prefab, pos, rot);
    }
}
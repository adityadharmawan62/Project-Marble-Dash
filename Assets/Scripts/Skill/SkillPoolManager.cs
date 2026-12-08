using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

public class SkillPoolManager : MonoBehaviour, IPunPrefabPool
{
    public static SkillPoolManager Instance { get; private set; }

    [System.Serializable]
    public class PoolConfig
    {
        public GameObject prefab;
        public int prewarmCount = 5;
    }

    [Header("Daftar Prefab untuk Object Pooling")]
    [Tooltip("Masukkan prefab Bullet, Missile, ProtectionBall, Explosion VFX, dan Freeze Visual")]
    [SerializeField] private List<PoolConfig> poolConfigs = new List<PoolConfig>();

    // Dictionary pool berdasarkan nama prefab (kompatibel dengan PhotonNetwork.Instantiate)
    private readonly Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();
    private readonly Dictionary<string, GameObject> prefabLookup = new Dictionary<string, GameObject>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializePools();

        // Daftarkan sebagai PrefabPool resmi Photon PUN 2
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.PrefabPool = this;
        }
    }

    private void OnEnable()
    {
        if (PhotonNetwork.IsConnected)
        {
            PhotonNetwork.PrefabPool = this;
        }
    }

    private void InitializePools()
    {
        foreach (PoolConfig config in poolConfigs)
        {
            if (config.prefab == null) continue;

            string key = config.prefab.name;
            if (!poolDictionary.ContainsKey(key))
            {
                poolDictionary[key] = new Queue<GameObject>();
                prefabLookup[key] = config.prefab;
            }

            for (int i = 0; i < config.prewarmCount; i++)
            {
                GameObject obj = CreateNewInstance(config.prefab);
                obj.SetActive(false);
                poolDictionary[key].Enqueue(obj);
            }
        }
    }

    private GameObject CreateNewInstance(GameObject prefab)
    {
        GameObject obj = Instantiate(prefab, transform);
        obj.name = prefab.name; // Pastikan nama tetap bersih tanpa "(Clone)" agar key pool cocok
        return obj;
    }

    // Cek apakah prefab terdaftar di daftar pool skill
    private bool IsPooledSkill(string prefabId)
    {
        string cleanId = prefabId.Replace("(Clone)", "").Trim();
        foreach (var config in poolConfigs)
        {
            if (config.prefab != null && config.prefab.name == cleanId)
                return true;
        }
        return false;
    }

    public GameObject Instantiate(string prefabId, Vector3 position, Quaternion rotation)
    {
        // Jika BUKAN skill yang terdaftar di pool (misal: Prefab Player), spawn normal seperti default Photon
        if (!IsPooledSkill(prefabId))
        {
            GameObject resPrefab = Resources.Load<GameObject>(prefabId);
            if (resPrefab == null)
            {
                Debug.LogError($"[SkillPoolManager] Prefab '{prefabId}' tidak ditemukan di Resources!");
                return null;
            }
            GameObject normalObj = Object.Instantiate(resPrefab, position, rotation);
            normalObj.SetActive(false); // Tetap wajib false sesuai aturan IPunPrefabPool Photon
            return normalObj;
        }

        GameObject obj = GetFromPool(prefabId, position, rotation);
        obj.SetActive(false);
        return obj;
    }

    public void Destroy(GameObject gameObject)
    {
        if (gameObject == null) return;

        // Jika bukan skill yang di-pool (misal: Player disconnect), hancurkan permanen
        if (!IsPooledSkill(gameObject.name))
        {
            Object.Destroy(gameObject);
            return;
        }

        ReturnToPool(gameObject);
    }

    // --- FUNGSI POOL UNTUK MODE OFFLINE & EFEK VISUAL LOKAL ---
    public GameObject SpawnLocal(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        if (!prefabLookup.ContainsKey(prefab.name))
        {
            prefabLookup[prefab.name] = prefab;
            poolDictionary[prefab.name] = new Queue<GameObject>();
        }

        GameObject obj = GetFromPool(prefab.name, position, rotation);
        obj.SetActive(true);
        return obj;
    }

    public void DespawnLocal(GameObject obj)
    {
        ReturnToPool(obj);
    }

    // Spawn efek visual lokal dan otomatis kembalikan ke pool setelah durasi selesai
    // Aman meskipun objek pemanggilnya langsung di-Destroy / SetActive(false)
    public GameObject SpawnLocalTimed(GameObject prefab, Vector3 position, Quaternion rotation, float duration)
    {
        GameObject obj = SpawnLocal(prefab, position, rotation);
        if (obj == null) return null;

        // Restart semua ParticleSystem (termasuk child) dan pastikan tidak looping
        ParticleSystem[] particles = obj.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem ps in particles)
        {
            var main = ps.main;
            main.loop = false;
            ps.Clear(true);
            ps.Play(true);
        }

        StartCoroutine(DespawnAfterDelay(obj, duration));
        return obj;
    }

    private System.Collections.IEnumerator DespawnAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (obj != null && obj.activeInHierarchy)
        {
            DespawnLocal(obj);
        }
    }

    private GameObject GetFromPool(string prefabId, Vector3 position, Quaternion rotation)
    {
        if (!poolDictionary.ContainsKey(prefabId))
        {
            poolDictionary[prefabId] = new Queue<GameObject>();
        }

        GameObject obj = null;
        Queue<GameObject> queue = poolDictionary[prefabId];

        while (queue.Count > 0 && obj == null)
        {
            obj = queue.Dequeue();
        }

        if (obj == null)
        {
            GameObject sourcePrefab = prefabLookup.ContainsKey(prefabId)
                ? prefabLookup[prefabId]
                : Resources.Load<GameObject>(prefabId);

            if (sourcePrefab == null)
            {
                Debug.LogError($"[SkillPoolManager] Prefab '{prefabId}' tidak ditemukan di Pool maupun Resources!");
                return null;
            }

            prefabLookup[prefabId] = sourcePrefab;
            obj = CreateNewInstance(sourcePrefab);
        }

        obj.transform.SetParent(transform);
        obj.transform.SetPositionAndRotation(position, rotation);
        return obj;
    }

    private void ReturnToPool(GameObject obj)
    {
        if (obj == null) return;

        obj.SetActive(false);
        obj.transform.SetParent(transform);

        string key = obj.name.Replace("(Clone)", "").Trim();
        if (!poolDictionary.ContainsKey(key))
        {
            poolDictionary[key] = new Queue<GameObject>();
        }

        if (!poolDictionary[key].Contains(obj))
        {
            poolDictionary[key].Enqueue(obj);
        }
    }
}
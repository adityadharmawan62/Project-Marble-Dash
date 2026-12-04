using System.Collections;
using UnityEngine;

public enum SkillType
{
    Dash,
    Freeze,
    ProtectionBall,
    Bullet
}

public class SkillPickup : MonoBehaviour
{
    [Header("Konfigurasi Skill")]
    public SkillType skillType;
    [Tooltip("Waktu muncul kembali setelah diambil (detik)")]
    public float respawnDelay = 5f;
    public float rotateSpeed = 90f;

    private Collider col;
    private Renderer[] renderers;
    private bool isAvailable = true;

    private void Awake()
    {
        col = GetComponent<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
    }

    private void Update()
    {
        if (isAvailable)
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isAvailable) return;

        if (other.TryGetComponent(out MarbleSkillController skillHandler))
        {
            // Di mode online, hanya klien pemilik kelereng yang memicu pengambilan
            if (other.TryGetComponent(out PlayerMarbleController player) && !player.IsLocalControlled)
                return;

            skillHandler.ActivateSkill(skillType);
            StartCoroutine(RespawnRoutine());
        }
    }

    private IEnumerator RespawnRoutine()
    {
        isAvailable = false;
        if (col != null) col.enabled = false;
        foreach (var r in renderers) r.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        isAvailable = true;
        if (col != null) col.enabled = true;
        foreach (var r in renderers) r.enabled = true;
    }
}
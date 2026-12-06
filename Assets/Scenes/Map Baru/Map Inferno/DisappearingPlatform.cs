using System.Collections;
using UnityEngine;

public class DisappearingPlatform : MonoBehaviour
{
    [Header("Pengaturan Hilang")]
    [Tooltip("Waktu penundaan (detik) sebelum platform menghilang setelah diinjak")]
    public float disappearDelay = 2.0f;

    [Header("Pengaturan Respawn (Opsional)")]
    [Tooltip("Apakah platform akan muncul kembali setelah menghilang?")]
    public bool canRespawn = true;

    [Tooltip("Waktu penundaan (detik) sebelum platform muncul kembali")]
    public float respawnDelay = 3.0f;

    private MeshRenderer meshRenderer;
    private Collider platformCollider;
    private bool isStepped = false;

    void Start()
    {
        // Mengambil komponen visual dan fisik dari platform
        meshRenderer = GetComponent<MeshRenderer>();
        platformCollider = GetComponent<Collider>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Cek jika objek yang menyentuh platform ber-tag "Player" dan belum diinjak
        if (collision.gameObject.CompareTag("Player") && !isStepped)
        {
            StartCoroutine(StartDisappearProcess());
        }
    }

    private IEnumerator StartDisappearProcess()
    {
        isStepped = true;

        // Menunggu selama 2 detik (sesuai nilai disappearDelay)
        yield return new WaitForSeconds(disappearDelay);

        // Mematikan tampilan visual dan collider (fisik) platform
        TogglePlatform(false);

        // Jika fitur respawn diaktifkan, tunggu lalu hidupkan kembali
        if (canRespawn)
        {
            yield return new WaitForSeconds(respawnDelay);
            TogglePlatform(true);
            isStepped = false; // Reset status agar bisa diinjak kembali
        }
    }

    void TogglePlatform(bool state)
    {
        if (meshRenderer != null) meshRenderer.enabled = state;
        if (platformCollider != null) platformCollider.enabled = state;

        // Memastikan child object (jika ada hiasan/detail di platform) ikut tersembunyi
        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(state);
        }
    }
}
using System.Collections;
using UnityEngine;

public class DisappearingPlatform : MonoBehaviour
{
    [Header("Pengaturan Hilang")]
    public float disappearDelay = 2.0f;

    [Header("Pengaturan Respawn Platform")]
    public bool canRespawn = true;
    public float respawnDelay = 3.0f;

    private MeshRenderer meshRenderer;
    private Collider platformCollider;
    private bool isStepped = false;

    private void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        platformCollider = GetComponent<Collider>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Deteksi apakah yang menginjak adalah bola pemain
        if (collision.gameObject.TryGetComponent(out PlayerMarbleController player) && !isStepped)
        {
            StartCoroutine(StartDisappearProcess());
        }
    }

    private IEnumerator StartDisappearProcess()
    {
        isStepped = true;

        yield return new WaitForSeconds(disappearDelay);

        TogglePlatform(false);

        if (canRespawn)
        {
            yield return new WaitForSeconds(respawnDelay);
            TogglePlatform(true);
            isStepped = false;
        }
    }

    private void TogglePlatform(bool state)
    {
        if (meshRenderer != null) meshRenderer.enabled = state;
        if (platformCollider != null) platformCollider.enabled = state;

        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(state);
        }
    }
}
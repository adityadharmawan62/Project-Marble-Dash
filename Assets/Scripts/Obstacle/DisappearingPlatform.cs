using UnityEngine;
using Photon.Pun;

public class DisappearingPlatform : MonoBehaviour
{
    [Header("Pengaturan Waktu")]
    public float startDelay = 0f;
    public float visibleDuration = 3.0f;
    public float disappearDuration = 2.0f;

    [Header("Pengaturan Peringatan Berkedip")]
    [Tooltip("Durasi kedip sebelum platform benar-benar menghilang (detik)")]
    public float warningDuration = 1.0f;
    [Tooltip("Kecepatan kedip visual saat peringatan aktif (detik)")]
    public float blinkInterval = 0.15f;

    private Renderer[] allRenderers;
    private Collider platformCollider;
    private bool isDisappeared = false;
    private bool currentVisualState = true;
    private bool hasInitialized = false;
    private float respawnCooldown = 0f;

    private void Start()
    {
        allRenderers = GetComponentsInChildren<Renderer>(true);
        platformCollider = GetComponent<Collider>();

        UpdatePlatformCycle();
    }

    private void Update()
    {
        UpdatePlatformCycle();
    }

    private void UpdatePlatformCycle()
    {
        double totalCycle = visibleDuration + disappearDuration;
        if (totalCycle <= 0.0) return;

        double currentTime = (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
            ? PhotonNetwork.Time
            : Time.timeAsDouble;

        double shiftedTime = currentTime - startDelay;
        double cyclePosition = ((shiftedTime % totalCycle) + totalCycle) % totalCycle;

        bool shouldBeVisible = cyclePosition < visibleDuration;

        if (!hasInitialized || shouldBeVisible == isDisappeared)
        {
            hasInitialized = true;
            SetPlatformState(shouldBeVisible);
        }

        if (shouldBeVisible)
        {
            double timeUntilDisappear = visibleDuration - cyclePosition;
            double effectiveWarning = Mathf.Min(warningDuration, visibleDuration);
            bool showVisual = true;

            if (effectiveWarning > 0.0 && timeUntilDisappear <= effectiveWarning)
            {
                double warningElapsed = effectiveWarning - timeUntilDisappear;
                double safeInterval = Mathf.Max(0.02f, blinkInterval);
                int blinkStep = (int)(warningElapsed / safeInterval);

                showVisual = (blinkStep % 2) == 1;
            }

            if (showVisual != currentVisualState)
            {
                SetVisualsVisible(showVisual);
            }
        }
    }

    private void SetPlatformState(bool isVisible)
    {
        isDisappeared = !isVisible;
        SetVisualsVisible(isVisible);

        if (platformCollider != null)
        {
            // Refresh singkat saat mulai menghilang agar bola yang diam di atasnya langsung terdeteksi
            if (isDisappeared)
            {
                platformCollider.enabled = false;
            }
            platformCollider.enabled = true;
        }

        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(isVisible);
        }
    }

    private void SetVisualsVisible(bool visible)
    {
        currentVisualState = visible;

        if (allRenderers == null) return;
        for (int i = 0; i < allRenderers.Length; i++)
        {
            if (allRenderers[i] != null)
            {
                allRenderers[i].enabled = visible;
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isDisappeared) CheckPlayerDeath(collision.gameObject);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (isDisappeared) CheckPlayerDeath(collision.gameObject);
    }

    private void CheckPlayerDeath(GameObject hitObject)
    {
        if (Time.time < respawnCooldown) return;

        PlayerMarbleController marble = hitObject.GetComponent<PlayerMarbleController>();

        if (marble != null)
        {
            if (!marble.IsLocalControlled) return;

            respawnCooldown = Time.time + 0.5f;
            marble.Respawn();
        }
    }
}
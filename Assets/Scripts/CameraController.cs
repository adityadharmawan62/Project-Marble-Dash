using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("Target Follow")]
    public Transform target; // Akan terisi otomatis oleh Player Lokal saat spawn

    [Header("Pengaturan Jarak & Mouse")]
    public float distance = 5f;
    public float sensitivity = 2f;
    
    [Header("Batas Putaran Kamera (Y)")]
    public float minYAngle = -20f;
    public float maxYAngle = 80f;

    private float currentX = 0f;
    private float currentY = 20f;

    private PlayerMarbleController playerController;

    private void Start()
    {
        LockCursor();

        if (target != null)
        {
            SetTarget(target);
        }
        else
        {
            FindLocalPlayer();
        }
    }

    private void LateUpdate()
    {
        // Jika target belum ditemukan (misal jaringan Photon sedikit terlambat spawn), cari terus
        if (target == null || playerController == null)
        {
            FindLocalPlayer();
            return;
        }

        // Hentikan rotasi kamera jika kursor sedang terbuka (misal saat panel Finish muncul)
        if (Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 mouseDelta = playerController.lookInput;

        currentX += mouseDelta.x * sensitivity * 0.1f;
        currentY -= mouseDelta.y * sensitivity * 0.1f;
        currentY = Mathf.Clamp(currentY, minYAngle, maxYAngle);

        Vector3 dir = new Vector3(0, 0, -distance);
        Quaternion rotation = Quaternion.Euler(currentY, currentX, 0);

        transform.position = target.position + rotation * dir;
        transform.LookAt(target.position);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        playerController = target.GetComponent<PlayerMarbleController>();
        
        // Samakan sudut awal kamera dengan arah hadap titik spawn
        currentX = target.eulerAngles.y;
    }

    private void FindLocalPlayer()
    {
        PlayerMarbleController[] allPlayers = FindObjectsByType<PlayerMarbleController>(FindObjectsSortMode.None);
        foreach (PlayerMarbleController player in allPlayers)
        {
            if (player.IsLocalControlled)
            {
                SetTarget(player.transform);
                break;
            }
        }
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
using UnityEngine;

public class SwingingAxe : MonoBehaviour
{
    [Header("Pengaturan Ayunan")]
    public float swingSpeed = 2.0f;
    public float maxAngle = 45.0f;
    public Vector3 swingAxis = Vector3.forward;

    private Quaternion startRotation;

    private void Start()
    {
        startRotation = transform.localRotation;
    }

    private void Update()
    {
        float angle = Mathf.Sin(Time.time * swingSpeed) * maxAngle;
        transform.localRotation = startRotation * Quaternion.AngleAxis(angle, swingAxis);
    }

    private void OnCollisionEnter(Collision collision)
    {
        CheckAndKillPlayer(collision.gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        CheckAndKillPlayer(other.gameObject);
    }

    private void CheckAndKillPlayer(GameObject target)
    {
        if (target.TryGetComponent(out PlayerMarbleController player))
        {
            // Hanya respawn jika dikontrol lokal dan sedang tidak dalam status perisai (IsProtected)
            if (player.IsLocalControlled && !player.IsProtected)
            {
                target.transform.SetParent(null); // Lepas dari platform jika sedang di atas platform
                player.Respawn();
            }
        }
    }
}
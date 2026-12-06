using UnityEngine;

public class RotatingObstacle : MonoBehaviour
{
    [Header("Pengaturan Rotasi")]
    public float rotationSpeed = 100f;
    public Vector3 rotationAxis = Vector3.up;
    public Space spaceType = Space.Self;

    private void Update()
    {
        transform.Rotate(rotationAxis * rotationSpeed * Time.deltaTime, spaceType);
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
            // Memanggil fitur Respawn resmi bawaan PlayerMarbleController
            if (player.IsLocalControlled && !player.IsProtected)
            {
                target.transform.SetParent(null);
                player.Respawn();
            }
        }
    }
}
using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    [Header("Pengaturan Gerakan")]
    [Tooltip("Jarak pergerakan platform dari titik awal (X, Y, Z)")]
    public Vector3 moveOffset = new Vector3(5f, 0f, 0f);
    public float speed = 1.5f;

    private Vector3 startPos;
    private Vector3 targetPos;
    private bool movingToTarget = true;

    private void Start()
    {
        startPos = transform.position;
        targetPos = startPos + moveOffset;
    }

    private void Update()
    {
        Vector3 destination = movingToTarget ? targetPos : startPos;
        transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, destination) < 0.01f)
        {
            movingToTarget = !movingToTarget;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.TryGetComponent(out PlayerMarbleController player))
        {
            // Hanya tempelkan jika ini adalah player lokal
            if (player.IsLocalControlled)
            {
                collision.gameObject.transform.SetParent(transform);
            }
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.TryGetComponent(out PlayerMarbleController player))
        {
            if (player.IsLocalControlled)
            {
                collision.gameObject.transform.SetParent(null);
            }
        }
    }
}
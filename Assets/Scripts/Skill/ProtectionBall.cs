using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ProtectionBall : MonoBehaviour
{
    private MarbleBase owner;
    private float orbitRadius;
    private float orbitSpeed;
    private float bounceForce;
    private float currentAngle;

    public void Initialize(MarbleBase ownerMarble, float radius, float speed, float knockbackForce)
    {
        owner = ownerMarble;
        orbitRadius = radius;
        orbitSpeed = speed;
        bounceForce = knockbackForce;

        Collider col = GetComponent<Collider>();
        col.isTrigger = true; // Tembus tembok & objek statis
    }

    private void Update()
    {
        if (owner == null)
        {
            Destroy(gameObject);
            return;
        }

        currentAngle += orbitSpeed * Time.deltaTime;
        float rad = currentAngle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * orbitRadius;
        transform.position = owner.transform.position + offset;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (owner == null) return;

        // Hanya bertabrakan dengan Player / NPC lain (abaikan pemiliknya sendiri dan tembok)
        if (other.TryGetComponent(out MarbleBase targetMarble) && targetMarble != owner)
        {
            Vector3 pushDir = (targetMarble.transform.position - owner.transform.position);
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 0.001f) pushDir = transform.forward;
            pushDir.Normalize();

            // Tambahkan sedikit dorongan ke atas agar pantulan terasa natural
            Vector3 finalBounce = (pushDir + Vector3.up * 0.25f).normalized * bounceForce;
            targetMarble.ApplyExternalKnockback(finalBounce);
        }
    }
}
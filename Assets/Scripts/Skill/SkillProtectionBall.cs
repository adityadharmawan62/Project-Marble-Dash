using UnityEngine;
using Photon.Pun;

public class SkillProtectionBall : MonoBehaviour
{
    [SerializeField] private float orbitRadius = 1.6f;
    [SerializeField] private float orbitSpeed = 240f; // Derajat per detik
    [SerializeField] private float knockbackForce = 16f;
    [SerializeField] private float upwardLift = 4f;

    private PlayerMarbleController owner;
    private float currentAngle;

    public void Initialize(PlayerMarbleController ownerMarble, float duration)
    {
        owner = ownerMarble;
        Destroy(gameObject, duration);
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
        // Karena IsTrigger = true, objek ini otomatis tembus tembok dan hanya bereaksi pada PlayerMarbleController
        PlayerMarbleController hitMarble = other.GetComponentInParent<PlayerMarbleController>();
        if (hitMarble != null && hitMarble != owner)
        {
            Vector3 pushDir = (hitMarble.transform.position - owner.transform.position);
            pushDir.y = 0f;
            pushDir.Normalize();

            hitMarble.ApplyExternalKnockback(pushDir * knockbackForce + Vector3.up * upwardLift);
        }
    }
}
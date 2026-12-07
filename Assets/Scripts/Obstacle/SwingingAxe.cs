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
}
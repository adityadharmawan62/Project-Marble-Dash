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
}
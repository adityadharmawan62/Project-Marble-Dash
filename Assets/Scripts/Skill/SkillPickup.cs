using System.Collections;
using UnityEngine;

public class SkillPickup : MonoBehaviour
{
    [SerializeField] private float respawnTime = 5f;
    [SerializeField] private float rotateSpeed = 90f;

    private Collider col;
    private MeshRenderer[] renderers;
    private bool isAvailable = true;

    private void Awake()
    {
        col = GetComponent<Collider>();
        renderers = GetComponentsInChildren<MeshRenderer>();
    }

    private void Update()
    {
        if (isAvailable)
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isAvailable) return;

        MarbleSkillController skillCtrl = other.GetComponentInParent<MarbleSkillController>();
        if (skillCtrl != null && skillCtrl.TryTriggerSkillBox())
        {
            StartCoroutine(RespawnBoxRoutine());
        }
    }

    private IEnumerator RespawnBoxRoutine()
    {
        isAvailable = false;
        col.enabled = false;
        foreach (var r in renderers) r.enabled = false;

        yield return new WaitForSeconds(respawnTime);

        isAvailable = true;
        col.enabled = true;
        foreach (var r in renderers) r.enabled = true;
    }
}

using System.Collections;
using UnityEngine;

public class FlockManager : MonoBehaviour
{
    public GameObject prefabIkan;
    public int jumlahIkan = 20;
    public GameObject[] allFish;
    public Vector3 Swimlimit = new Vector3( 2,2,2 );  // sesuaikan dengan ukuran ikan
    [Header("setting ikan")]
    [Range(0.0f, 5.0f)]
    public float minSpeed;

    [Range(0.0f, 50.0f)]
    public float maxSpeed;

    [Range(0.0f, 50.0f)]
    public float NeighDistance;

    [Range(0.0f, 5.0f)]
    public float RotationSpeed;
    public Vector3 goalpos;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        allFish = new GameObject[jumlahIkan];
        for (int i = 0; i < jumlahIkan; i++)
        {
            Vector3 pos = this.transform.position +
                new Vector3(
                    Random.Range(-Swimlimit.x, Swimlimit.x),
                    Random.Range(-Swimlimit.y, Swimlimit.y),
                    Random.Range(-Swimlimit.z, Swimlimit.z)
                    );
            allFish[i]= Instantiate( prefabIkan, pos, Quaternion.identity );
            allFish[i].GetComponent<FlockPrefab>().mymanager = this;

        }
        goalpos = this.transform.position;
    }

    // Update is called once per frame
    void Update()
    {
        goalpos = this.transform.position;
    }
}

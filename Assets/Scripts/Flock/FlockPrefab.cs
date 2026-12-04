using UnityEngine;

public class FlockPrefab : MonoBehaviour
{
    public FlockManager mymanager;
    public float speed;
    bool belok = false;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        speed = Random.Range(mymanager.minSpeed, mymanager.maxSpeed);
    }

    // Update is called once per frame
    void Update()
    {
       // AturanFlock();
       // transform.Translate(0,0,speed*Time.deltaTime);
       Bounds b = new Bounds(mymanager.transform.position, mymanager.Swimlimit*2);
        RaycastHit hit = new RaycastHit();

        Vector3 arah = Vector3.zero;

        if (!b.Contains(transform.position))
        {
            belok = true;
            arah = mymanager.transform.position - transform.position;
        }

        else if (Physics.Raycast(transform.position, this.transform.forward * 50, out hit))
        {
            belok = true;
            Debug.DrawRay(this.transform.position, this.transform.forward * 50, Color.red);
            arah = Vector3.Reflect(this.transform.forward, hit.normal);
            Debug.DrawRay(hit.point, arah * 50, Color.green);
        }

        else
        {
            belok = false;
        }

        if (belok)
        {
            //belok ke titik pusat baru sesuai arah
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(arah),
                mymanager.RotationSpeed * Time.deltaTime
                );
        }
        else
        {
            //   if (Random.Range(0, 100) < 10)
            //   {
            //        speed = Random.Range(mymanager.minSpeed, mymanager.maxSpeed);

            //   }
            //    if (Random.Range(0, 100) < 20)
            //   {

            //      AturanFlock();
            //   }

           
            AturanFlock();
        }
        transform.Translate(0, 0, speed * Time.deltaTime);
    }

    void AturanFlock()
    {
        Vector3 ratacenter = Vector3.zero;
        Vector3 rataavoidance= Vector3.zero;

        float neighbourdistance;
        int jumlahtetangga = 0;
        float groupspeed = 0.01f;
        foreach (GameObject go in mymanager.allFish)
        {
            if (go != this.gameObject)
            {
                neighbourdistance = Vector3.Distance(
                    go.transform.position, this.transform.position
                    );

                if (neighbourdistance < mymanager.NeighDistance)
                {
                ratacenter += go.transform.position;
                    jumlahtetangga++;  
                    
                    if(neighbourdistance < 5.0f)
                    {
                        rataavoidance += this.transform.position - go.transform.position;
                    }

                    FlockPrefab anotherflock = go.GetComponent< FlockPrefab >();
                    groupspeed = groupspeed + anotherflock.speed;
                
                }
            }


        }
        if (jumlahtetangga > 0) {
            ratacenter = ratacenter / jumlahtetangga + (mymanager.goalpos-this.transform.position);
            groupspeed = groupspeed / jumlahtetangga;

            Vector3 direction = (ratacenter + rataavoidance) - transform.position;
            if(direction != Vector3.zero)
            {
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, Quaternion.LookRotation(direction),
                    mymanager.RotationSpeed * Time.deltaTime
                    );
            }
        
        }

    }
}

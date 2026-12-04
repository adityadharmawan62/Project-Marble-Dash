// using System;
// using UnityEngine;

// public class SkillItem : MonoBehaviour
// {
//     [SerializeField] private ItemName itemName;

//     private void OnTriggerEnter(Collider other)
//     {
//         if (other.tag == "Marble")
//         {
//             Destroy(gameObject);

//             if (itemName == ItemName.Dash)
//             {
//                 other.GetComponent<MarbleController>().moveForce *= 2;
//                 other.GetComponent<MarbleController>().maxSpeed *= 2;
//             }

//             else if (itemName == ItemName.Freeze)
//             {
                
//             }
//         }
//     }
// }

// public enum ItemName
// {
//     Dash,
//     Bomb,
//     Freeze,
//     Missile,
//     Protection,
//     Bullet
// }

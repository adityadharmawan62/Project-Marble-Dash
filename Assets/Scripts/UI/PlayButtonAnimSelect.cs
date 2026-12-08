using UnityEngine;

public class PlayButtonAnimSelect : MonoBehaviour
{
    Animator anim;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        anim = this.GetComponent<Animator>();
    }

    public void Play()
    {
        if (anim != null)
        {
            anim.SetTrigger("Play");
        }
        else
        {
            Debug.LogError("Animator belum ditemukan!");
        }
    }
}
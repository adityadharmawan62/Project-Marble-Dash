using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource[] soundAudios;

    private float currentSoundVolume = 1f;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Mengambil nilai volume awal dari AudioSource pertama jika ada
        if (soundAudios.Length > 0 && soundAudios[0] != null)
            currentSoundVolume = soundAudios[0].volume;
    }

    // Fungsi mengubah volume BGM
    public void SetSoundVolume(float volume)
    {
        currentSoundVolume = volume;
        foreach (AudioSource bgm in soundAudios)
        {
            if (bgm != null)
                bgm.volume = volume;
        }
    }

    public float GetBGMVolume() => currentSoundVolume;

    // Fungsi pemutar SFX
    public void PlaySound(SoundType type, bool loop = false)
    {
        int index = (int)type;
        if (index >= 0 && index < soundAudios.Length)
        {
            soundAudios[index].loop = loop;
            soundAudios[index].Play();
        }
        else
        {
            Debug.LogWarning("SFX index tidak ditemukan!");
        }
    }

    public void StopSound(SoundType type)
    {
        int index = (int)type;
        if (index >= 0 && index < soundAudios.Length)
        {
            soundAudios[index].Stop();
        }
    }
}

public enum SoundType
{
    bgm = 0,
    sfxClick = 1
}

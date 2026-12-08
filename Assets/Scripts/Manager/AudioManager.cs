using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource[] soundAudios;

    [Header("Pengaturan Nama Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string map1SceneName = "Map1";
    [SerializeField] private string map2SceneName = "Map2";
    [SerializeField] private string map3SceneName = "Map3";

    private float currentSoundVolume = 1f;

    // Daftar semua enum BGM agar mudah dihentikan sekaligus
    private readonly SoundType[] allBgms = new SoundType[]
    {
        SoundType.bgm,
        SoundType.bgmMap1,
        SoundType.bgmMap2,
        SoundType.bgmMap3
    };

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

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        if (soundAudios.Length > 0 && soundAudios[0] != null)
            currentSoundVolume = soundAudios[0].volume;

        // Pastikan BGM awal diputar pada scene pertama kali dibuka
        PlayBgmForScene(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayBgmForScene(scene.name);
    }

    private void PlayBgmForScene(string sceneName)
    {
        if (sceneName == mainMenuSceneName)
        {
            PlayBGM(SoundType.bgm);
        }
        else if (sceneName == map1SceneName)
        {
            PlayBGM(SoundType.bgmMap1);
        }
        else if (sceneName == map2SceneName)
        {
            PlayBGM(SoundType.bgmMap2);
        }
        else if (sceneName == map3SceneName)
        {
            PlayBGM(SoundType.bgmMap3);
        }
    }

    public void PlayBGM(SoundType targetBgm)
    {
        int targetIndex = (int)targetBgm;

        // Jika BGM target sudah sedang diputar, jangan di-restart dari awal
        if (targetIndex >= 0 && targetIndex < soundAudios.Length && soundAudios[targetIndex].isPlaying)
        {
            return;
        }

        // Hentikan semua BGM lainnya terlebih dahulu
        StopAllBGM();

        // Putar BGM yang dituju dengan loop = true
        PlaySound(targetBgm, true);
    }

    public void StopAllBGM()
    {
        foreach (SoundType bgm in allBgms)
        {
            StopSound(bgm);
        }
    }

    public void SetSoundVolume(float volume)
    {
        currentSoundVolume = volume;
        foreach (AudioSource audio in soundAudios)
        {
            if (audio != null)
                audio.volume = volume;
        }
    }

    public float GetAudioVolume() => currentSoundVolume;

    // Fungsi pemutar SFX & BGM
    public void PlaySound(SoundType type, bool loop = false)
    {
        int index = (int)type;
        if (index >= 0 && index < soundAudios.Length && soundAudios[index] != null)
        {
            soundAudios[index].loop = loop;
            soundAudios[index].Play();
        }
        else
        {
            Debug.LogWarning($"AudioSource untuk {type} (index {index}) tidak ditemukan!");
        }
    }

    public void StopSound(SoundType type)
    {
        int index = (int)type;
        if (index >= 0 && index < soundAudios.Length && soundAudios[index] != null)
        {
            soundAudios[index].Stop();
        }
    }
}

public enum SoundType
{
    bgm = 0,
    bgmMap1 = 1,
    bgmMap2 = 2,
    bgmMap3 = 3,
    sfxExplosion = 4,
    sfxBullet = 5,
    sfxProtection = 6,
    sfxFreeze = 7
}
using UnityEngine;

public enum Sound
{
    ElfSpawn,
    ElfHurt,
    ElfAttack,
    BarrierHit,
    PenguinHurt,
    Santa,
    Throw,
}

// Plays the game's sound effects. Created automatically the first time a sound plays.
// Clips are loaded from Assets/Resources/Audio by file name; to swap a sound, replace
// that file (same name) or drag a clip into the slot on the "Game Audio" object.
public class GameAudio : MonoBehaviour
{
    [System.Serializable]
    public class SoundSettings
    {
        public Sound sound;
        public string fileName;
        public AudioClip clip;
        [Range(0f, 1f)]
        public float volume = 1f;
        [Tooltip("Random pitch change each time it plays, so repeats sound less robotic.")]
        [Range(0f, 0.5f)]
        public float pitchVariation = 0.08f;
        [Tooltip("Minimum seconds between two plays of this sound (stops machine-gun spam).")]
        public float minInterval = 0.05f;

        [System.NonSerialized] public float lastPlayed = -100f;
    }

    private static GameAudio instance;
    private static bool quitting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        quitting = false;
    }

    [Range(0f, 1f)]
    public float masterVolume = 0.8f;

    public SoundSettings[] sounds =
    {
        new SoundSettings { sound = Sound.ElfSpawn, fileName = "elf_spawn", volume = 0.5f, minInterval = 0.12f },
        new SoundSettings { sound = Sound.ElfHurt, fileName = "elf_hurt", volume = 0.7f, minInterval = 0.06f },
        new SoundSettings { sound = Sound.ElfAttack, fileName = "elf_attack", volume = 0.6f, minInterval = 0.15f },
        new SoundSettings { sound = Sound.BarrierHit, fileName = "barrier_hit", volume = 0.6f, minInterval = 0.4f },
        new SoundSettings { sound = Sound.PenguinHurt, fileName = "penguin_hurt", volume = 0.9f, minInterval = 0.2f },
        new SoundSettings { sound = Sound.Santa, fileName = "santa", volume = 1f, pitchVariation = 0f, minInterval = 1f },
        new SoundSettings { sound = Sound.Throw, fileName = "throw", volume = 0.15f, pitchVariation = 0.12f, minInterval = 0.07f },
    };

    [Header("Footsteps (loops while the penguin walks)")]
    public string footstepsFileName = "penguin_steps";
    public AudioClip footstepsClip;
    [Range(0f, 1f)]
    public float footstepsVolume = 0.5f;

    private AudioSource[] pool;
    private int nextSource;
    private AudioSource footsteps;

    public static GameAudio Instance
    {
        get
        {
            if (instance == null && !quitting && Application.isPlaying)
            {
                instance = FindAnyObjectByType<GameAudio>();
                if (instance == null)
                {
                    instance = new GameObject("Game Audio").AddComponent<GameAudio>();
                }
            }

            return instance;
        }
    }

    public static void Play(Sound sound, float volumeScale = 1f)
    {
        GameAudio audio = Instance;
        if (audio != null)
        {
            audio.PlaySound(sound, volumeScale);
        }
    }

    public static void SetFootsteps(bool walking)
    {
        GameAudio audio = Instance;
        if (audio == null || audio.footsteps == null || audio.footsteps.clip == null)
        {
            return;
        }

        if (walking && !audio.footsteps.isPlaying)
        {
            audio.footsteps.Play();
        }
        else if (!walking && audio.footsteps.isPlaying)
        {
            audio.footsteps.Pause();
        }
    }

    void Awake()
    {
        instance = this;

        pool = new AudioSource[12];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }

        foreach (SoundSettings settings in sounds)
        {
            if (settings.clip == null && !string.IsNullOrEmpty(settings.fileName))
            {
                settings.clip = Resources.Load<AudioClip>("Audio/" + settings.fileName);
            }
        }

        if (footstepsClip == null && !string.IsNullOrEmpty(footstepsFileName))
        {
            footstepsClip = Resources.Load<AudioClip>("Audio/" + footstepsFileName);
        }

        footsteps = gameObject.AddComponent<AudioSource>();
        footsteps.playOnAwake = false;
        footsteps.loop = true;
        footsteps.clip = footstepsClip;
        footsteps.volume = footstepsVolume * masterVolume;
    }

    void OnApplicationQuit()
    {
        quitting = true;
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void PlaySound(Sound sound, float volumeScale)
    {
        SoundSettings settings = System.Array.Find(sounds, s => s.sound == sound);
        if (settings == null || settings.clip == null)
        {
            return;
        }

        // Unscaled time, so menus (which pause the game) don't block sounds.
        float now = Time.unscaledTime;
        if (now - settings.lastPlayed < settings.minInterval)
        {
            return;
        }

        settings.lastPlayed = now;
        AudioSource source = pool[nextSource];
        nextSource = (nextSource + 1) % pool.Length;
        source.pitch = 1f + Random.Range(-settings.pitchVariation, settings.pitchVariation);
        source.PlayOneShot(settings.clip, settings.volume * volumeScale * masterVolume);
    }
}

using UnityEngine;

// Pemutar suara global: musik (loop), ambience (loop), dan SFX (sekali bunyi).
// Tidak tahu apa-apa soal gameplay. Sistem lain cukup memanggil AudioManager.Instance.PlaySfx(clip).
// Klip kosong (null) diabaikan, jadi game tetap jalan walau file audio belum ada.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Sumber Suara (AudioSource di objek ini)")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Volume (0 sampai 1)")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;

    private void Awake()
    {
        Instance = this;
        musicSource.loop = true;
        ambienceSource.loop = true;
        ApplyVolumes();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    // Ganti musik. Kalau musiknya sama dan sedang diputar, tidak diulang dari awal.
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        if (musicSource.clip == clip && musicSource.isPlaying) return;
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic() => musicSource.Stop();

    public void PlayAmbience(AudioClip clip)
    {
        if (clip == null) return;
        if (ambienceSource.clip == clip && ambienceSource.isPlaying) return;
        ambienceSource.clip = clip;
        ambienceSource.Play();
    }

    public void StopAmbience() => ambienceSource.Stop();

    // Untuk slider volume di menu settings nanti.
    public void SetMusicVolume(float value) { musicVolume = Mathf.Clamp01(value); ApplyVolumes(); }
    public void SetSfxVolume(float value) { sfxVolume = Mathf.Clamp01(value); ApplyVolumes(); }

    private void ApplyVolumes()
    {
        musicSource.volume = musicVolume;
        ambienceSource.volume = ambienceVolume * musicVolume; // ambience ikut slider musik
        sfxSource.volume = sfxVolume;
    }
}

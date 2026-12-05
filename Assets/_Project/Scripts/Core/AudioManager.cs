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
    [Tooltip("Volume keseluruhan game (dikali ke semua suara)")]
    [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;

    private void Awake()
    {
        Instance = this;
        musicSource.loop = true;
        ambienceSource.loop = true;
        LoadVolumes();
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

    // Dipanggil slider di menu Pengaturan.
    public void SetMasterVolume(float value) { masterVolume = Mathf.Clamp01(value); ApplyVolumes(); }
    public void SetMusicVolume(float value) { musicVolume = Mathf.Clamp01(value); ApplyVolumes(); }
    public void SetSfxVolume(float value) { sfxVolume = Mathf.Clamp01(value); ApplyVolumes(); }

    // Simpan volume supaya tetap sama saat game dibuka lagi (PlayerPrefs juga jalan di WebGL).
    public void SaveVolumes()
    {
        PlayerPrefs.SetFloat(MasterKey, masterVolume);
        PlayerPrefs.SetFloat(MusicKey, musicVolume);
        PlayerPrefs.SetFloat(SfxKey, sfxVolume);
        PlayerPrefs.Save();
    }

    private const string MasterKey = "vol_master";
    private const string MusicKey = "vol_music";
    private const string SfxKey = "vol_sfx";

    // Kalau belum pernah disimpan, pakai nilai dari Inspector.
    private void LoadVolumes()
    {
        masterVolume = PlayerPrefs.GetFloat(MasterKey, masterVolume);
        musicVolume = PlayerPrefs.GetFloat(MusicKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxKey, sfxVolume);
    }

    private void ApplyVolumes()
    {
        AudioListener.volume = masterVolume; // volume keseluruhan
        musicSource.volume = musicVolume;
        ambienceSource.volume = ambienceVolume * musicVolume; // ambience ikut slider musik
        sfxSource.volume = sfxVolume;
    }
}

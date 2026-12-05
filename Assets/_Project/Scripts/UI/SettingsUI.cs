using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Panel Pengaturan (volume Master, Musik, SFX). Dipakai bersama oleh Menu Utama dan menu Istirahat (pause).
// Pasang script ini di panel Pengaturan itu sendiri. Panel boleh nonaktif di awal: Open() yang menyalakannya.
// Volume langsung berubah saat slider digeser, dan disimpan saat panel ditutup.
public class SettingsUI : MonoBehaviour
{
    [Header("Slider Volume (Min 0, Max 1)")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Angka 0-100 di samping slider (boleh kosong)")]
    [SerializeField] private Text masterValueText;
    [SerializeField] private Text musicValueText;
    [SerializeField] private Text sfxValueText;

    [Header("Tombol")]
    [Tooltip("Tombol Kembali. Esc juga menutup panel")]
    [SerializeField] private Button backButton;

    // Dikirim setelah panel ditutup (supaya menu yang membuka bisa tampil lagi).
    public event Action OnClosed;

    public bool IsOpen => gameObject.activeSelf;

    private void Awake()
    {
        masterSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v); RefreshValueTexts(); });
        musicSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v); RefreshValueTexts(); });
        sfxSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v); RefreshValueTexts(); });
        backButton.onClick.AddListener(Close);
    }

    private void Update()
    {
        // Saat game di-pause, Esc diurus PauseMenu (lalu PauseMenuUI menutup panel ini).
        // Di Menu Utama tidak ada pause, jadi panel ini menutup sendiri.
        if (PauseMenu.IsPaused) return;
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
    }

    public void Open()
    {
        LoadSliders();
        gameObject.SetActive(true);
        transform.DOKill();
        transform.localScale = Vector3.one * 0.9f;
        transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
    }

    public void Close()
    {
        if (!gameObject.activeSelf) return;
        if (AudioManager.Instance != null) AudioManager.Instance.SaveVolumes();
        gameObject.SetActive(false);
        OnClosed?.Invoke();
    }

    // Isi slider dengan volume sekarang tanpa memicu onValueChanged.
    private void LoadSliders()
    {
        AudioManager audio = AudioManager.Instance;
        if (audio != null)
        {
            masterSlider.SetValueWithoutNotify(audio.MasterVolume);
            musicSlider.SetValueWithoutNotify(audio.MusicVolume);
            sfxSlider.SetValueWithoutNotify(audio.SfxVolume);
        }
        RefreshValueTexts();
    }

    private void RefreshValueTexts()
    {
        SetPercent(masterValueText, masterSlider.value);
        SetPercent(musicValueText, musicSlider.value);
        SetPercent(sfxValueText, sfxSlider.value);
    }

    private static void SetPercent(Text text, float value)
    {
        if (text != null) text.text = Mathf.RoundToInt(value * 100f).ToString();
    }
}

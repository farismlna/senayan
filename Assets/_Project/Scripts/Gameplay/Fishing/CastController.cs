using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

// Mengatur alur lempar pancing:
// tahan Spasi -> power bar naik turun -> lepas Spasi -> pelampung terbang ke air.
// Makin besar power, makin jauh pelampung jatuh (tampak samping: makin ke kanan = makin dalam).
// Batas kedalaman ditentukan level Joran.
public class CastController : MonoBehaviour
{
    // Urutan keadaan saat memancing. Nanti ditambah state gigitan dan minigame.
    public enum CastState { Idle, Charging, Flying, Waiting, Reeling }

    [Header("Referensi")]
    [Tooltip("Pelampung yang dilempar")]
    [SerializeField] private Bobber bobber;
    [Tooltip("Ujung joran, titik awal pelampung dan senar")]
    [SerializeField] private Transform rodTip;
    [Tooltip("(Opsional) Titik putar joran, untuk animasi ancang-ancang")]
    [SerializeField] private Transform rodPivot;

    [Header("Titik di Air")]
    [Tooltip("Titik air paling dekat = paling dangkal (kedalaman 0)")]
    [SerializeField] private Transform nearWaterPoint;
    [Tooltip("Titik air paling jauh = paling dalam (kedalaman 1)")]
    [SerializeField] private Transform farWaterPoint;

    [Header("Power Bar")]
    [Tooltip("Kecepatan power bar naik/turun. 1 = penuh dalam 1 detik")]
    [SerializeField] private float chargeSpeed = 1.2f;

    [Header("Joran")]
    [Tooltip("Level Joran pemain sekarang (nanti diubah oleh toko)")]
    [SerializeField, Range(1, 3)] private int joranLevel = 1;
    [Tooltip("Kedalaman maksimal (0 sampai 1) untuk tiap level Joran. Elemen 0 = level 1")]
    [SerializeField] private float[] maxDepthPerLevel = { 0.4f, 0.8f, 1f };

    [Header("Kedalaman Laut")]
    [Tooltip("Kedalaman 1 = sekian meter. Hanya untuk tampilan meter di UI")]
    [SerializeField] private float seaDepthMeters = 25f;

    [Header("Animasi")]
    [Tooltip("Lama pelampung terbang ke air (detik)")]
    [SerializeField] private float flyDuration = 0.6f;
    [Tooltip("Tinggi lengkungan lemparan")]
    [SerializeField] private float jumpPower = 1.5f;
    [Tooltip("Lama pelampung digulung kembali (detik)")]
    [SerializeField] private float reelDuration = 0.4f;
    [Tooltip("Sudut joran saat ancang-ancang penuh (tampak samping menghadap kanan: positif = ke belakang)")]
    [SerializeField] private float rodBackAngle = -35f;
    [Tooltip("Sudut joran saat dikibaskan ke depan waktu melempar")]
    [SerializeField] private float rodFlickAngle = 15f;

    // Dibaca oleh UI dan sistem lain (read-only dari luar).
    public CastState State { get; private set; } = CastState.Idle;
    public float Power { get; private set; }         // 0 sampai 1, posisi power bar
    public float CurrentDepth { get; private set; }  // 0 sampai 1, kedalaman pelampung sekarang
    public float MaxDepth => maxDepthPerLevel[Mathf.Clamp(joranLevel - 1, 0, maxDepthPerLevel.Length - 1)];
    public float SeaDepthMeters => seaDepthMeters;
    // Dimatikan saat berlayar atau di dermaga, supaya tidak bisa melempar.
    public bool CanCast { get; set; } = true;
    // Dinyalakan saat menu (box es) terbuka, supaya Spasi tidak ikut melempar.
    public bool BlockedByMenu { get; set; }

    // Event untuk sistem berikutnya (gigitan ikan, SFX, UI).
    public event Action OnCast;                 // Spasi dilepas, joran mengibas
    public event Action<float> OnBobberLanded;  // kirim kedalaman 0..1
    public event Action OnReeledIn;

    private float chargeTime;

    private void Update()
    {
        if (PauseMenu.IsPaused || Tutorial.IsFreezing) return; // saat pause / dialog tutorial, input diabaikan
        if (Tutorial.ConsumeSpaceFrame == Time.frameCount) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return; // tidak ada keyboard terpasang

        switch (State)
        {
            case CastState.Idle:
                if (CanCast && !BlockedByMenu && kb.spaceKey.wasPressedThisFrame) StartCharging();
                break;

            case CastState.Charging:
                chargeTime += Time.deltaTime;
                // PingPong membuat nilai naik 0 -> 1 lalu turun lagi 1 -> 0, terus berulang.
                Power = Mathf.PingPong(chargeTime * chargeSpeed, 1f);
                if (rodPivot != null)
                    rodPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, rodBackAngle, Power));

                if (kb.spaceKey.wasReleasedThisFrame) Cast();
                break;

            // State Waiting: input diurus BiteSystem (kait ikan atau gulung kembali).
        }
    }

    private void StartCharging()
    {
        State = CastState.Charging;
        chargeTime = 0f;
        Power = 0f;
    }

    private void Cast()
    {
        State = CastState.Flying;
        CurrentDepth = Power * MaxDepth;
        OnCast?.Invoke();

        // Kibaskan joran ke depan lalu kembali tegak.
        if (rodPivot != null)
        {
            rodPivot.DOKill();
            DOTween.Sequence()
                .Append(rodPivot.DOLocalRotate(new Vector3(0f, 0f, rodFlickAngle), 0.1f).SetEase(Ease.OutQuad))
                .Append(rodPivot.DOLocalRotate(Vector3.zero, 0.25f).SetEase(Ease.OutBack))
                .SetTarget(rodPivot)
                .SetLink(rodPivot.gameObject);
        }

        // Titik jatuh: di antara titik dekat dan titik jauh, sesuai kedalaman.
        Vector3 target = Vector3.Lerp(nearWaterPoint.position, farWaterPoint.position, CurrentDepth);
        bobber.FlyTo(rodTip.position, target, CurrentDepth, flyDuration, jumpPower, OnLanded);
    }

    private void OnLanded()
    {
        State = CastState.Waiting;
        Debug.Log($"Pelampung jatuh di kedalaman {CurrentDepth:0.00} (maks Joran {MaxDepth:0.00})");
        OnBobberLanded?.Invoke(CurrentDepth);
    }

    // Public supaya nanti bisa dipanggil sistem lain (misalnya setelah minigame selesai).
    public void ReelIn()
    {
        if (State != CastState.Waiting) return;

        State = CastState.Reeling;
        bobber.ReturnTo(rodTip.position, reelDuration, () =>
        {
            State = CastState.Idle;
            Power = 0f;
            OnReeledIn?.Invoke();
        });
    }

    // Dipanggil toko saat upgrade Joran.
    public void SetJoranLevel(int level)
    {
        joranLevel = Mathf.Clamp(level, 1, maxDepthPerLevel.Length);
    }
}

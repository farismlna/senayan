using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// HUD saat memancing: jumlah uang, isi box es, dan tombol "ke dermaga".
// Hanya MEMBACA dan MENDENGAR Wallet, IceBox, dan LocationController.
public class HudUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private Wallet wallet;
    [SerializeField] private IceBox iceBox;
    [SerializeField] private LocationController location;

    [Header("Tampilan")]
    [SerializeField] private Text moneyText;
    [SerializeField] private Text boxText;
    [Tooltip("Tombol untuk berlayar ke dermaga")]
    [SerializeField] private Button goDockButton;

    [Header("Pindah Zona")]
    [SerializeField] private Button zoneButton;
    [SerializeField] private Text zoneLabel;
    [Tooltip("Teks tombol (placeholder, boleh diganti tim)")]
    [SerializeField] private string toLautText = "Ke Zona Laut";
    [SerializeField] private string toPantaiText = "Ke Zona Pantai";
    [SerializeField] private string lautLockedText = "Zona Laut terkunci";

    [Header("Minimum Setor (opsional)")]
    [SerializeField] private DayCycle dayCycle;
    [Tooltip("Teks target setor malam ini, supaya pemain tahu batasnya sebelum magrib")]
    [SerializeField] private Text minimumText;
    [Tooltip("{0} = minimum setor hari ini (placeholder, boleh diganti tim)")]
    [SerializeField] private string minimumFormat = "Wajib Lunas Hari Ini: {0}";
    [Tooltip("Teks saat hari 1-2 tanpa minimum setor wajib (bebas strategi)")]
    [SerializeField] private string freeDayText = "Setoran Hari Ini: Bebas (Lunas Hari 3)";

    [Header("Efek")]
    [Tooltip("Lama angka uang berhitung naik (detik)")]
    [SerializeField] private float moneyCountDuration = 0.6f;
    [Tooltip("Warna teks box es saat ikan ditolak karena penuh")]
    [SerializeField] private Color boxFullColor = new Color(0.9f, 0.2f, 0.15f, 1f);

    private int shownMoney;      // angka uang yang sedang tampil (bisa tertinggal saat animasi)
    private Tween moneyTween;
    private Color boxNormalColor;
    private Text goDockLabel;
    private string defaultGoDockText = "KE DERMAGA";

    private void Awake()
    {
        boxNormalColor = boxText.color;
        if (goDockButton != null)
        {
            goDockLabel = goDockButton.GetComponentInChildren<Text>(true);
            if (goDockLabel != null && !string.IsNullOrWhiteSpace(goDockLabel.text))
                defaultGoDockText = goDockLabel.text;
        }
    }

    private void OnEnable()
    {
        wallet.OnMoneyChanged += HandleMoneyChanged;
        iceBox.OnChanged += HandleBoxChanged;
        iceBox.OnFishRejected += HandleFishRejected;
        goDockButton.onClick.AddListener(location.GoToDock);
        zoneButton.onClick.AddListener(location.SwitchZone);
    }

    private void OnDisable()
    {
        wallet.OnMoneyChanged -= HandleMoneyChanged;
        iceBox.OnChanged -= HandleBoxChanged;
        iceBox.OnFishRejected -= HandleFishRejected;
        goDockButton.onClick.RemoveListener(location.GoToDock);
        zoneButton.onClick.RemoveListener(location.SwitchZone);
    }

    private void Start()
    {
        // Isi awal tanpa animasi.
        shownMoney = wallet.Money;
        moneyText.text = MoneyFormat.ToRupiah(shownMoney);
        boxText.text = BoxString();
    }

    private void Update()
    {
        // Tombol hanya tampil di laut, dan hanya bisa diklik saat kail tidak di air & belum mau magrib.
        goDockButton.gameObject.SetActive(location.Current == LocationController.Place.Sea);
        goDockButton.interactable = location.CanGoToDock;
        if (goDockLabel != null)
            goDockLabel.text = location.BlockedByMagrib ? "SUDAH MAU MAGRIB" : defaultGoDockText;

        // Tombol pindah zona hanya di laut, dan disembunyikan kalau zona dikunci oleh level.
        zoneButton.gameObject.SetActive(location.Current == LocationController.Place.Sea && !location.ZoneLocked);
        zoneButton.interactable = location.CanSwitchZone;
        if (location.CurrentZone == FishData.Zone.Laut) zoneLabel.text = toPantaiText;
        else zoneLabel.text = location.LautUnlocked ? toLautText : lautLockedText;

        if (dayCycle != null && minimumText != null && dayCycle.Day > 0)
            minimumText.text = dayCycle.Minimum <= 0
                ? freeDayText
                : string.Format(minimumFormat, MoneyFormat.ToRupiah(dayCycle.Minimum));
    }

    private void HandleMoneyChanged(int newMoney)
    {
        // Angka uang "berhitung" dari nilai lama ke nilai baru.
        moneyTween?.Kill();
        moneyTween = DOTween.To(() => shownMoney, x =>
            {
                shownMoney = x;
                moneyText.text = MoneyFormat.ToRupiah(x);
            }, newMoney, moneyCountDuration)
            .SetEase(Ease.OutQuad)
            .SetLink(gameObject);

        Pop(moneyText.transform);
    }

    private void HandleBoxChanged()
    {
        boxText.text = BoxString();
        Pop(boxText.transform);
    }

    private void HandleFishRejected(CaughtFish fish)
    {
        // Box es penuh: teks box berkedip merah lalu kembali.
        boxText.DOKill();
        boxText.color = boxFullColor;
        boxText.DOColor(boxNormalColor, 0.8f).SetLink(gameObject);
        Pop(boxText.transform);
    }

    private string BoxString()
    {
        return $"{iceBox.UsedSlots}/{iceBox.Capacity}";
    }

    private void Pop(Transform target)
    {
        target.DOKill(true);
        target.DOPunchScale(Vector3.one * 0.2f, 0.25f, 6).SetLink(target.gameObject);
    }
}

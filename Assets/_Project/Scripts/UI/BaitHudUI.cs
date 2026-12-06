using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// HUD umpan dan set pancing: 3 tombol umpan (Tanpa / Merah / Kuning) dengan jumlahnya,
// umpan terpilih tampil lebih besar, dan sisa stok set pancing.
// Hanya MEMBACA BaitBag/TackleStock dan memanggil BaitBag.Select lewat tombol.
public class BaitHudUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private BaitBag baitBag;
    [SerializeField] private TackleStock tackle;
    [Tooltip("(Opsional, otomatis dicari) Untuk menampilkan indikator stack buff Umpan Hidup di slot ke-3")]
    [SerializeField] private BiteSystem bite;

    [Header("Tombol Umpan (0 = Tanpa, 1 = Merah, 2 = Indikator Buff Umpan Hidup)")]
    [SerializeField] private Button[] baitButtons;
    [SerializeField] private Text[] baitLabels;
    [Tooltip("Nama tiap slot di HUD")]
    [SerializeField] private string[] baitNames = { "Tanpa", "Merah", "Buff" };
    [Tooltip("Ukuran tombol umpan yang sedang dipilih")]
    [SerializeField] private float selectedScale = 1.15f;

    [Header("Set Pancing")]
    [SerializeField] private Text tackleText;
    [Tooltip("Teks sebelum angka stok (placeholder)")]
    [SerializeField] private string tackleLabel = "Set pancing";

    private BaitBag.BaitType shownSelected = (BaitBag.BaitType)(-1);
    private int shownLiveBaitTier = -1;
    private static readonly Color ColBuffActiveBg = new Color(0.965f, 0.788f, 0.431f, 1f);   // #F6C96E emas menyala
    private static readonly Color ColBuffIdleBg   = new Color(0.141f, 0.196f, 0.282f, 0.9f); // #243248 navy redup
    private static readonly Color ColBuffActiveFg = new Color(0.231f, 0.169f, 0.137f, 1f);   // #3B2B23 cokelat tajam
    private static readonly Color ColBuffIdleFg   = new Color(0.75f, 0.78f, 0.84f, 0.85f);
    private static readonly Color ColSelectedBg   = new Color(0.965f, 0.937f, 0.886f, 1f);   // #F6EFE2 krem terang
    private static readonly Color ColUnselectedBg = new Color(0.18f, 0.24f, 0.34f, 0.92f);
    private static readonly Color ColSelectedFg   = new Color(0.231f, 0.169f, 0.137f, 1f);
    private static readonly Color ColUnselectedFg = new Color(0.85f, 0.87f, 0.90f, 0.9f);

    private void Awake()
    {
        if (bite == null) bite = FindFirstObjectByType<BiteSystem>();
        // Slot ke-3 adalah indikator status buff (bukan tombol): matikan Button agar warna emas menyala tidak pudar jadi abu-abu!
        if (baitButtons != null && baitButtons.Length > 2 && baitButtons[2] != null)
        {
            baitButtons[2].transition = Selectable.Transition.None;
            baitButtons[2].enabled = false;
        }
    }

    private void OnEnable()
    {
        // Hanya slot 0 (Tanpa) & 1 (Merah) yang jadi tombol pilih umpan; slot 2 = indikator buff Umpan Hidup!
        for (int i = 0; i < baitButtons.Length; i++)
        {
            BaitBag.BaitType type = (BaitBag.BaitType)i;
            if (type == BaitBag.BaitType.Kuning) continue;
            baitButtons[i].onClick.AddListener(() => baitBag.Select(type));
        }
        tackle.OnChanged += HandleTackleChanged;
    }

    private void OnDisable()
    {
        foreach (Button b in baitButtons) b.onClick.RemoveAllListeners();
        tackle.OnChanged -= HandleTackleChanged;
    }

    private void Start()
    {
        tackleText.text = TackleString();
    }

    private void Update()
    {
        int liveTier = bite != null ? bite.LiveBaitTier : 0;

        for (int i = 0; i < baitButtons.Length; i++)
        {
            var type = (BaitBag.BaitType)i;
            if (type == BaitBag.BaitType.Kuning)
            {
                // Slot ke-3 = Indikator Stack Buff Umpan Hidup (tetap bertulis "Kuning x0 / x1 / x2 / x3", bukan tombol beli/pilih!)
                bool active = liveTier > 0;
                int stackLevel = Mathf.Max(0, liveTier - 1); // T2 = x1, T3 = x2, T4 = x3!
                baitButtons[i].interactable = false;
                baitLabels[i].text = $"Kuning x{stackLevel}";
                baitLabels[i].color = active ? ColBuffActiveFg : ColBuffIdleFg;
                Image bg = baitButtons[i].GetComponent<Image>();
                if (bg != null) bg.color = active ? ColBuffActiveBg : ColBuffIdleBg;
                continue;
            }

            int count = baitBag.Count(type);
            bool isSelected = baitBag.Selected == type;
            baitLabels[i].text = type == BaitBag.BaitType.None ? baitNames[i] : $"{baitNames[i]} x{count}";
            baitLabels[i].color = isSelected ? ColSelectedFg : ColUnselectedFg;
            Image btnBg = baitButtons[i].GetComponent<Image>();
            if (btnBg != null) btnBg.color = isSelected ? ColSelectedBg : ColUnselectedBg;
            baitButtons[i].interactable = baitBag.CanChange && (type == BaitBag.BaitType.None || count > 0);
        }

        // Animasi pop saat stack buff Umpan Hidup berubah!
        if (liveTier != shownLiveBaitTier && baitButtons.Length > 2)
        {
            shownLiveBaitTier = liveTier;
            Transform bt = baitButtons[2].transform;
            bt.DOKill();
            bt.DOScale(liveTier > 0 ? 1.08f : 1f, 0.2f).SetEase(Ease.OutBack).SetLink(bt.gameObject);
            if (liveTier > 0)
                bt.DOPunchScale(Vector3.one * 0.14f, 0.3f, 5).SetLink(bt.gameObject);
        }

        // Umpan terpilih berubah: tombolnya membesar, yang lain kembali normal (khusus Tanpa & Merah).
        if (baitBag.Selected != shownSelected)
        {
            shownSelected = baitBag.Selected;
            for (int i = 0; i < baitButtons.Length; i++)
            {
                if ((BaitBag.BaitType)i == BaitBag.BaitType.Kuning) continue;
                Transform t = baitButtons[i].transform;
                float scale = i == (int)shownSelected ? selectedScale : 1f;
                t.DOKill();
                t.DOScale(scale, 0.15f).SetEase(Ease.OutBack).SetLink(t.gameObject);
            }
        }
    }

    private void HandleTackleChanged()
    {
        tackleText.text = TackleString();
        tackleText.transform.DOKill(true);
        tackleText.transform.DOPunchScale(Vector3.one * 0.25f, 0.3f, 6).SetLink(tackleText.gameObject);
    }

    private string TackleString() => $"{tackleLabel} {tackle.Count}/{tackle.Max}";
}

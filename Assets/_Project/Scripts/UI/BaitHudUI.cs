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

    [Header("Tombol Umpan (urutan: Tanpa, Merah, Kuning)")]
    [SerializeField] private Button[] baitButtons;
    [SerializeField] private Text[] baitLabels;
    [Tooltip("Nama tiap umpan di tombol (placeholder, boleh diganti tim)")]
    [SerializeField] private string[] baitNames = { "Tanpa", "Merah", "Kuning" };
    [Tooltip("Ukuran tombol umpan yang sedang dipilih")]
    [SerializeField] private float selectedScale = 1.15f;

    [Header("Set Pancing")]
    [SerializeField] private Text tackleText;
    [Tooltip("Teks sebelum angka stok (placeholder)")]
    [SerializeField] private string tackleLabel = "Set pancing";

    private BaitBag.BaitType shownSelected = (BaitBag.BaitType)(-1);

    private void OnEnable()
    {
        // Tombol ke-i memilih umpan ke-i (urutan sama dengan enum BaitType).
        for (int i = 0; i < baitButtons.Length; i++)
        {
            BaitBag.BaitType type = (BaitBag.BaitType)i;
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
        for (int i = 0; i < baitButtons.Length; i++)
        {
            var type = (BaitBag.BaitType)i;
            int count = baitBag.Count(type);
            baitLabels[i].text = type == BaitBag.BaitType.None ? baitNames[i] : $"{baitNames[i]} x{count}";
            baitButtons[i].interactable = baitBag.CanChange && (type == BaitBag.BaitType.None || count > 0);
        }

        // Umpan terpilih berubah: tombolnya membesar, yang lain kembali normal.
        if (baitBag.Selected != shownSelected)
        {
            shownSelected = baitBag.Selected;
            for (int i = 0; i < baitButtons.Length; i++)
            {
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

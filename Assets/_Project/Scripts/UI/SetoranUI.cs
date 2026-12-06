using UnityEngine;
using UnityEngine.UI;

// Layar setoran saat magrib: pilih jumlah setor (minimal = cicilan minimum), lalu setor.
// Sisa uang dibawa ke hari berikutnya untuk upgrade.
public class SetoranUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;
    [SerializeField] private Debt debt;
    [SerializeField] private Wallet wallet;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Info: uang, sisa utang, minimum, bunga")]
    [SerializeField] private Text infoText;
    [Tooltip("Jumlah yang akan disetor")]
    [SerializeField] private Text amountText;

    [Header("Tombol")]
    [SerializeField] private Button minusButton;
    [SerializeField] private Button plusButton;
    [SerializeField] private Button minButton;
    [SerializeField] private Button maxButton;
    [SerializeField] private Button payButton;

    [Header("Angka")]
    [Tooltip("Besar langkah tombol - dan +")]
    [SerializeField] private int step = 10000;

    private int amount;

    private void OnEnable()
    {
        dayCycle.OnMagrib += HandleMagrib;
        minusButton.onClick.AddListener(Minus);
        plusButton.onClick.AddListener(Plus);
        minButton.onClick.AddListener(SetMin);
        maxButton.onClick.AddListener(SetMax);
        payButton.onClick.AddListener(Pay);
    }

    private void OnDisable()
    {
        dayCycle.OnMagrib -= HandleMagrib;
        minusButton.onClick.RemoveListener(Minus);
        plusButton.onClick.RemoveListener(Plus);
        minButton.onClick.RemoveListener(SetMin);
        maxButton.onClick.RemoveListener(SetMax);
        payButton.onClick.RemoveListener(Pay);
    }

    private void Update()
    {
        bool visible = dayCycle.Current == DayCycle.Phase.Setoran;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
        if (!visible) return;

        // Bunga 0 (dimatikan) = baris bunga tidak ditampilkan.
        string minLine = dayCycle.Minimum <= 0
            ? "Minimum setor: Bebas (boleh Rp0 untuk simpan modal)"
            : !dayCycle.HasInterestTonight
                ? $"Wajib lunas hari ini: {MoneyFormat.ToRupiah(dayCycle.Minimum)}"
                : $"Minimum setor: {MoneyFormat.ToRupiah(dayCycle.Minimum)}";
        string interest = !dayCycle.HasInterestTonight ? "Hari terakhir: wajib lunas"
            : debt.InterestRate > 0f ? $"Bunga malam ini {Mathf.RoundToInt(debt.InterestRate * 100)}% dari sisa utang"
            : "Tanpa bunga — atur sendiri cicilan atau simpan untuk upgrade";
        infoText.text =
            $"Magrib hari {dayCycle.Day}\n" +
            $"Uang: {MoneyFormat.ToRupiah(wallet.Money)}\n" +
            $"Sisa utang: {MoneyFormat.ToRupiah(debt.Remaining)}\n" +
            $"{minLine}\n" +
            interest;
        amountText.text = MoneyFormat.ToRupiah(amount);

        minusButton.interactable = amount > MinAmount;
        plusButton.interactable = amount < MaxAmount;
    }

    // Batas bawah = minimum, batas atas = uang pemain atau sisa utang (mana yang lebih kecil).
    private int MinAmount => dayCycle.Minimum;
    private int MaxAmount => Mathf.Min(wallet.Money, debt.Remaining);

    private void HandleMagrib() => SetMin();
    private void Minus() => amount = Mathf.Clamp(amount - step, MinAmount, MaxAmount);
    private void Plus() => amount = Mathf.Clamp(amount + step, MinAmount, MaxAmount);
    private void SetMin() => amount = MinAmount;
    private void SetMax() => amount = MaxAmount;
    private void Pay() => dayCycle.Deposit(amount);
}

using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Tampilan minigame tarik ikan. Hanya MEMBACA dan MENDENGAR ReelMinigame.
// Bar tarik (vertikal), kotak tombol yang harus ditekan + sisa waktunya,
// dan titik-titik ketegangan senar (penuh merah = senar hampir putus).
public class ReelMinigameUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private ReelMinigame minigame;

    [Header("Panel")]
    [Tooltip("CanvasGroup di panel minigame, untuk menyembunyikan panel saat tidak menarik ikan")]
    [SerializeField] private CanvasGroup group;

    [Header("Bar Tarik (Pivot Y harus 0)")]
    [SerializeField] private RectTransform barFill;

    [Header("Kotak Tombol")]
    [SerializeField] private RectTransform keyBox;
    [SerializeField] private Text keyLabel;
    [Tooltip("Garis sisa waktu di bawah kotak tombol (Pivot X harus 0)")]
    [SerializeField] private RectTransform keyTimer;

    [Header("Ketegangan Senar")]
    [Tooltip("Titik-titik senar, urut dari kiri. Jumlahnya minimal sama dengan salah maksimal Senar level tertinggi")]
    [SerializeField] private Image[] strainPips;
    [SerializeField] private Color pipSafeColor = new Color(1f, 1f, 1f, 0.8f);
    [SerializeField] private Color pipUsedColor = new Color(0.9f, 0.2f, 0.15f, 1f);

    private Key shownKey = Key.None;

    private void OnEnable()
    {
        minigame.OnKeyResult += HandleKeyResult;
    }

    private void OnDisable()
    {
        minigame.OnKeyResult -= HandleKeyResult;
    }

    private void Update()
    {
        group.alpha = minigame.IsActive ? 1f : 0f;
        if (!minigame.IsActive)
        {
            shownKey = Key.None;
            return;
        }

        barFill.localScale = new Vector3(1f, minigame.Bar, 1f);

        // Kotak tombol baru muncul setelah jeda awal.
        keyBox.gameObject.SetActive(minigame.IsReady);
        keyTimer.localScale = new Vector3(minigame.KeyTimeLeft01, 1f, 1f);
        if (minigame.IsReady && minigame.CurrentKey != shownKey)
        {
            shownKey = minigame.CurrentKey;
            keyLabel.text = KeyName(shownKey);
            keyBox.DOKill(true);
            keyBox.DOPunchScale(Vector3.one * 0.25f, 0.2f, 6).SetLink(keyBox.gameObject);
        }

        // Titik senar: hanya sebanyak batas Senar sekarang yang tampil.
        for (int i = 0; i < strainPips.Length; i++)
        {
            strainPips[i].gameObject.SetActive(i < minigame.MaxWrong);
            strainPips[i].color = i < minigame.WrongCount ? pipUsedColor : pipSafeColor;
        }
    }

    private void HandleKeyResult(bool correct)
    {
        if (correct) return; // tombol benar sudah dapat efek "pop" saat tombol berganti

        // Salah/terlambat: seluruh panel bergetar (kotak tombol sendiri sedang di-"pop").
        RectTransform panel = (RectTransform)group.transform;
        panel.DOKill(true);
        panel.DOShakeAnchorPos(0.25f, 12f, 20).SetLink(panel.gameObject);
    }

    // Nama tombol yang tampil di kotak.
    private static string KeyName(Key key)
    {
        return key == Key.Space ? "SPACE" : key.ToString();
    }
}

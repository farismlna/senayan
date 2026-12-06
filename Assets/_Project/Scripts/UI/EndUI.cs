using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Layar akhir: Lunas (menang) atau Gagal (uang kurang dari minimum).
// Saat gagal, pemain bisa "Ulangi hari ini" (uang, utang, dan upgrade kembali seperti awal hari).
public class EndUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private DayCycle dayCycle;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Text titleText;
    [SerializeField] private Button retryDayButton;
    [SerializeField] private Button restartButton;

    [Tooltip("(Opsional) Alasan gagal, misalnya uang kurang dari minimum setor")]
    [SerializeField] private Text reasonText;
    [Tooltip("(Opsional) Tombol lanjut ke level berikutnya / akhir cerita. Tampil saat lunas")]
    [SerializeField] private Button nextLevelButton;
    [Tooltip("(Opsional) Sistem cutscene untuk cerita setelah lunas & saat gagal")]
    [SerializeField] private CutsceneUI cutscene;
    [Tooltip("(Opsional) Layar Credit Scene setelah Ending Lunas Level 2, lalu kembali ke Menu Utama")]
    [SerializeField] private CreditsUI credits;

    [Header("Teks (placeholder, boleh diganti tim)")]
    [SerializeField] private string wonTitle = "LUNAS!";
    [Tooltip("Judul saat lunas tapi masih ada level berikutnya (judul pendek supaya muat)")]
    [SerializeField] private string levelClearTitle = "LUNAS!";
    [Tooltip("Keterangan di bawah judul saat lunas dan masih ada level berikutnya")]
    [SerializeField] private string levelClearReason = "Utang Pantai lunas! Tekan Lanjut untuk melanjutkan cerita.";
    [Tooltip("Keterangan di bawah judul saat lunas di level terakhir sebelum Ending & Credit")]
    [SerializeField] private string finalWonReason = "Semua utang lunas! Tekan Lanjut untuk melihat akhir cerita.";
    [SerializeField] private string lostTitle = "GAGAL";
    [Tooltip("{0} = uang pemain, {1} = sisa utang yang harus dilunasi")]
    [SerializeField] private string lostReasonFormat = "Uang {0}, target lunas {1}";

    private void OnEnable()
    {
        dayCycle.OnWon += HandleWon;
        dayCycle.OnLost += HandleLost;
        retryDayButton.onClick.AddListener(dayCycle.RetryDay);
        restartButton.onClick.AddListener(dayCycle.RestartGame);
        if (nextLevelButton != null) nextLevelButton.onClick.AddListener(HandleNextClicked);
    }

    private void OnDisable()
    {
        dayCycle.OnWon -= HandleWon;
        dayCycle.OnLost -= HandleLost;
        retryDayButton.onClick.RemoveListener(dayCycle.RetryDay);
        restartButton.onClick.RemoveListener(dayCycle.RestartGame);
        if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(HandleNextClicked);
    }

    private void Update()
    {
        bool visible = (dayCycle.Current == DayCycle.Phase.Won || dayCycle.Current == DayCycle.Phase.Lost)
                       && !CutsceneUI.IsPlaying
                       && !CreditsUI.IsPlaying;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private void HandleWon() => Show(dayCycle.HasNextLevel ? levelClearTitle : wonTitle, false);

    private void HandleLost()
    {
        Show(lostTitle, true);
        // Putar Cutscene Gagal (Lose to Win: bawa pulang ikan & makan bersama keluarga) dulu,
        // setelah selesai EndPanel otomatis muncul menawarkan Ulangi Hari Ini / Main Lagi!
        if (cutscene != null)
            cutscene.Play(CutsceneUI.StoryId.Lost, null);
    }

    private void HandleNextClicked()
    {
        if (CutsceneUI.IsPlaying || CreditsUI.IsPlaying) return;

        if (dayCycle.HasNextLevel)
        {
            // Level 1 lunas: putar Cutscene 2 (bayar sekolah anak & rencana usaha Ibu) -> masuk Level 2!
            if (cutscene != null)
                cutscene.Play(CutsceneUI.StoryId.Level1Clear, () => dayCycle.NextLevel());
            else
                dayCycle.NextLevel();
            return;
        }

        // Level 2 (terakhir) lunas: putar Cutscene 3 (berhasil membiayai usaha Ibu) -> Credit Scene -> Menu Utama!
        Action finishFinale = () =>
        {
            if (credits != null)
                credits.Play(() => dayCycle.RestartGame());
            else
                dayCycle.RestartGame();
        };

        if (cutscene != null)
            cutscene.Play(CutsceneUI.StoryId.Level2Won, finishFinale);
        else
            finishFinale();
    }

    private void Show(string title, bool canRetry)
    {
        titleText.text = title;
        retryDayButton.gameObject.SetActive(canRetry);
        // Tampilkan tombol Lanjut saat lunas: baik ke Level 2 maupun ke Ending + Credits di Level terakhir!
        bool hasFinaleFlow = cutscene != null || credits != null;
        bool showNext = !canRetry && nextLevelButton != null && (dayCycle.HasNextLevel || hasFinaleFlow);
        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(showNext);
        restartButton.gameObject.SetActive(!showNext);
        if (reasonText != null)
        {
            reasonText.text = canRetry
                ? string.Format(lostReasonFormat, MoneyFormat.ToRupiah(dayCycle.Money), MoneyFormat.ToRupiah(dayCycle.Minimum))
                : dayCycle.HasNextLevel ? levelClearReason : finalWonReason;
        }

        titleText.transform.DOKill(true);
        titleText.transform.localScale = Vector3.zero;
        titleText.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(titleText.gameObject);
    }
}

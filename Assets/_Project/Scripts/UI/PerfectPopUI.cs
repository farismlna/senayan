using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Tulisan "PAS! 18 m" yang muncul membal saat lemparan tepat di titik ramai (PerfectCast).
// Pasang script ini di objek yang SELALU aktif (misalnya Canvas atau HUD), lalu isi Popup dengan anak objeknya.
// Hanya MENDENGAR PerfectCast.
public class PerfectPopUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private PerfectCast perfectCast;

    [Header("Tampilan")]
    [Tooltip("Objek popup (anak objek). Disembunyikan otomatis saat mulai")]
    [SerializeField] private RectTransform popup;
    [Tooltip("(Opsional) Teks di dalam popup")]
    [SerializeField] private Text label;

    [Header("Teks (placeholder, boleh diganti tim)")]
    [Tooltip("{0} = kedalaman dalam meter")]
    [SerializeField] private string format = "PAS! {0:0} m";

    [Header("Waktu")]
    [SerializeField] private float showDuration = 1f;

    private void OnEnable()
    {
        perfectCast.OnPerfect += Show;
    }

    private void OnDisable()
    {
        perfectCast.OnPerfect -= Show;
    }

    private void Start()
    {
        popup.gameObject.SetActive(false);
    }

    private void Show(float meters)
    {
        if (label != null) label.text = string.Format(format, meters);

        popup.DOKill();
        popup.gameObject.SetActive(true);
        popup.localScale = Vector3.zero;
        DOTween.Sequence()
            .Append(popup.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
            .AppendInterval(showDuration)
            .Append(popup.DOScale(0f, 0.2f).SetEase(Ease.InBack))
            .OnComplete(() => popup.gameObject.SetActive(false))
            .SetTarget(popup)
            .SetLink(popup.gameObject);
    }
}

using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Tampilan fase rhythm: jalur horizontal, not meluncur dari kanan ke lingkaran target di kiri.
// Hanya MEMBACA dan MENDENGAR RhythmFinish.
public class RhythmUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private RhythmFinish rhythm;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Lingkaran target (tempat not harus ditekan)")]
    [SerializeField] private RectTransform target;
    [SerializeField] private Image targetImage;
    [Tooltip("Posisi X awal not (ujung kanan jalur), relatif ke panel")]
    [SerializeField] private float startX = 330f;

    [Header("Not")]
    [Tooltip("Gambar not. Otomatis diperluas saat runtime jika pola Zona Laut lebih dari 7 not")]
    [SerializeField] private Image[] noteImages;
    [SerializeField] private Color pendingColor = Color.white;
    [SerializeField] private Color burstColor = new Color(0.965f, 0.788f, 0.431f, 1f);
    [SerializeField] private Color missedColor = new Color(0.9f, 0.2f, 0.15f, 1f);

    [Header("Info")]
    [Tooltip("Teks jumlah meleset, misalnya \"Meleset 0/1\"")]
    [SerializeField] private Text missText;
    [Tooltip("Teks sebelum angka meleset (placeholder, boleh diganti tim)")]
    [SerializeField] private string missLabel = "Meleset";

    private Color targetNormalColor;
    private Vector2 targetPos; // posisi asli lingkaran (target bisa bergetar saat meleset)

    private void Awake()
    {
        targetNormalColor = targetImage.color;
        targetPos = target.anchoredPosition;
        EnsureNotePool(12);
    }

    // Pastikan pool not cukup untuk pola cepat Zona Laut (hingga 12 not) tanpa perlu setup manual berulang.
    private void EnsureNotePool(int minCount)
    {
        if (noteImages == null || noteImages.Length == 0 || noteImages.Length >= minCount) return;
        Image template = noteImages[noteImages.Length - 1];
        Image[] expanded = new Image[minCount];
        for (int i = 0; i < noteImages.Length; i++) expanded[i] = noteImages[i];
        for (int i = noteImages.Length; i < minCount; i++)
        {
            Image clone = Instantiate(template, template.transform.parent);
            clone.name = $"Note_{i + 1}";
            clone.enabled = false;
            expanded[i] = clone;
        }
        noteImages = expanded;
    }

    private void OnEnable()
    {
        rhythm.OnStarted += HandleStarted;
        rhythm.OnNoteResult += HandleNoteResult;
    }

    private void OnDisable()
    {
        rhythm.OnStarted -= HandleStarted;
        rhythm.OnNoteResult -= HandleNoteResult;
    }

    private void Update()
    {
        group.alpha = rhythm.IsActive ? 1f : 0f;
        if (!rhythm.IsActive) return;

        missText.text = $"{missLabel} {rhythm.Misses}/{rhythm.MaxMisses}";
        float targetX = targetPos.x;

        for (int i = 0; i < noteImages.Length; i++)
        {
            Image img = noteImages[i];
            if (i >= rhythm.Notes.Length || rhythm.Notes[i].state == RhythmFinish.NoteState.Hit)
            {
                img.enabled = false;
                continue;
            }

            RhythmFinish.Note note = rhythm.Notes[i];
            // 1 = baru muncul di ujung kanan, 0 = tepat di lingkaran, minus = sudah lewat.
            float t = (note.time - rhythm.Clock) / rhythm.TravelTime;
            float x = Mathf.LerpUnclamped(targetX, startX, t);

            // Sembunyikan yang belum masuk jalur atau sudah jauh lewat lingkaran.
            img.enabled = t <= 1f && x > targetX - 120f;
            img.rectTransform.anchoredPosition = new Vector2(x, targetPos.y);
            img.color = note.state == RhythmFinish.NoteState.Missed
                ? missedColor
                : (note.isBurst ? burstColor : pendingColor);
        }
    }

    private void HandleStarted()
    {
        // Panel muncul dengan membal.
        transform.DOKill(true);
        transform.localScale = Vector3.one * 0.8f;
        transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    private void HandleNoteResult(bool hit)
    {
        target.DOKill(true);
        targetImage.DOKill();
        if (hit)
        {
            target.DOPunchScale(Vector3.one * 0.35f, 0.2f, 6).SetLink(target.gameObject);
        }
        else
        {
            targetImage.color = missedColor;
            targetImage.DOColor(targetNormalColor, 0.3f).SetLink(target.gameObject);
            target.DOShakeAnchorPos(0.2f, 10f, 20).SetLink(target.gameObject);
        }
    }
}

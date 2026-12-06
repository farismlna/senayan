using DG.Tweening;
using UnityEngine;

// Tanda ekspresi ala komik di dekat kepala nelayan (gambar diam dari artist):
// Tegang saat ikan menyambar / senar hampir putus, Sedih saat ikan lepas / senar putus / dapat sampah,
// Senang saat dapat ikan. Muncul membal, bergoyang, lalu memudar.
// Hanya MENDENGAR/MEMBACA BiteSystem dan ReelMinigame. Gambar yang kosong dilewati.
public class FishermanExpression : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private BiteSystem bite;
    [SerializeField] private ReelMinigame minigame;
    [SerializeField] private CastController cast;

    [Header("Tampilan")]
    [Tooltip("SpriteRenderer di dekat kepala nelayan (anak objek nelayan). Sorting Order di atas badan")]
    [SerializeField] private SpriteRenderer overlay;

    [Header("Gambar Ekspresi (Char_Nelayan_Ekspresi...)")]
    [SerializeField] private Sprite tense;   // EkspresiTegang
    [SerializeField] private Sprite sad;     // EkspresiSedih
    [SerializeField] private Sprite happy;   // EkspresiSenang
    [Tooltip("(Opsional) Tanda saat lemparan pas, misalnya bintang")]
    [SerializeField] private Sprite perfect;
    [Tooltip("(Opsional) Isi supaya tanda Lempar Pas muncul")]
    [SerializeField] private PerfectCast perfectCast;

    [Header("Pengaturan")]
    [Tooltip("Lama ekspresi tampil sebelum memudar (detik)")]
    [SerializeField] private float showTime = 1.2f;
    [Tooltip("Tegangan senar (0-1) yang memunculkan ekspresi Tegang saat menarik")]
    [SerializeField, Range(0f, 1f)] private float tenseTension = 0.8f;
    [Tooltip("Senang hanya untuk ikan tier ini ke atas (1 = semua ikan)")]
    [SerializeField, Range(1, 4)] private int happyMinTier = 1;

    private Vector3 baseScale;
    private bool tenseShownThisPull; // supaya Tegang karena tegangan tidak muncul berulang dalam satu tarikan

    private void Awake()
    {
        if (cast == null) cast = FindFirstObjectByType<CastController>();
        baseScale = overlay.transform.localScale;
        overlay.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        bite.OnFishBite += HandleBite;
        bite.OnFishHooked += HandleHooked;
        bite.OnFishCaught += HandleCaught;
        bite.OnFishEscaped += HandleEscaped;
        bite.OnLineSnapped += HandleSad;
        bite.OnFishMissed += HandleSad;
        if (cast != null) cast.OnCast += HandleCast;
    }

    private void OnDisable()
    {
        bite.OnFishBite -= HandleBite;
        bite.OnFishHooked -= HandleHooked;
        bite.OnFishCaught -= HandleCaught;
        bite.OnFishEscaped -= HandleEscaped;
        bite.OnLineSnapped -= HandleSad;
        bite.OnFishMissed -= HandleSad;
        if (cast != null) cast.OnCast -= HandleCast;
    }

    private void Update()
    {
        if (!tenseShownThisPull && minigame.IsActive && minigame.Tension >= tenseTension)
        {
            tenseShownThisPull = true;
            Show(tense);
        }
    }

    private void HandleBite() => Show(tense);
    private void HandleHooked(FishData fish, float weight) => tenseShownThisPull = false;

    private void HandleCaught(FishData fish, float weight)
    {
        if (fish.isJunk) Show(sad);
        else if (fish.tier >= happyMinTier) Show(happy);
    }

    private void HandleEscaped(FishData fish) => Show(sad);
    private void HandleSad() => Show(sad);

    // Emoji bintang muncul saat pemain melempar kail dengan buff Umpan Hidup (pelampung kuning) aktif!
    private void HandleCast()
    {
        if (bite != null && bite.LiveBaitTier > 0)
            Show(perfect);
    }

    // Muncul membal -> goyang -> diam sebentar -> memudar.
    private void Show(Sprite sprite)
    {
        if (sprite == null) return;

        Transform t = overlay.transform;
        t.DOKill();
        overlay.DOKill();
        overlay.sprite = sprite;
        overlay.color = Color.white;
        overlay.gameObject.SetActive(true);
        t.localScale = Vector3.zero;
        t.localRotation = Quaternion.identity;

        DOTween.Sequence()
            .Append(t.DOScale(baseScale, 0.25f).SetEase(Ease.OutBack))
            .Append(t.DOPunchRotation(new Vector3(0f, 0f, 15f), 0.35f, 8))
            .AppendInterval(showTime)
            .Append(overlay.DOFade(0f, 0.3f))
            .OnComplete(() => overlay.gameObject.SetActive(false))
            .SetTarget(t)
            .SetLink(overlay.gameObject);
    }
}

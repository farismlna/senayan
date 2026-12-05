using DG.Tweening;
using UnityEngine;

// Mengganti gambar badan nelayan sesuai keadaan memancing (pose diam dari artist, bukan animasi frame).
// Gerak tambahan lewat kode: napas pelan saat diam, dan membal kecil (squash) tiap ganti pose.
// Hanya MENDENGAR/MEMBACA CastController, BiteSystem, ReelMinigame, RhythmFinish. Tidak mengubah gameplay.
// Kalau gambar pose Siaga masih kosong, script ini tidak melakukan apa-apa (aman dipasang sebelum gambar datang).
public class FishermanPose : MonoBehaviour
{
    [System.Serializable]
    public class Pose
    {
        [Tooltip("Gambar pose. Kosong = pakai gambar Siaga")]
        public Sprite sprite;
        [Tooltip("Posisi pegangan joran (local position RodMount) di pose ini. Hanya dipakai kalau Rod Mount diisi")]
        public Vector2 rodPosition;
    }

    [Header("Sumber Data")]
    [SerializeField] private CastController cast;
    [SerializeField] private BiteSystem bite;
    [SerializeField] private ReelMinigame minigame;
    [SerializeField] private RhythmFinish rhythm;

    [Header("Tampilan")]
    [Tooltip("SpriteRenderer badan nelayan yang gambarnya diganti")]
    [SerializeField] private SpriteRenderer body;
    [Tooltip("(Opsional) Induk joran yang ikut pindah ke tangan tiap pose (misal RodMount). Kosong = joran tidak dipindah")]
    [SerializeField] private Transform rodMount;

    [Header("Pose (gambar diam dari artist)")]
    [Tooltip("Siaga / menunggu. WAJIB diisi supaya script aktif")]
    [SerializeField] private Pose idle = new Pose();
    [Tooltip("Ancang-ancang: selama Spasi ditahan sebelum melempar")]
    [SerializeField] private Pose windUp = new Pose();
    [Tooltip("Sesaat setelah melempar (opsional)")]
    [SerializeField] private Pose castRelease = new Pose();
    [Tooltip("Menarik ikan (minigame dan ritme). Kosong = Siaga")]
    [SerializeField] private Pose reeling = new Pose();
    [Tooltip("Kesal: ikan lepas, senar putus, terlalu cepat menarik, atau dapat sampah")]
    [SerializeField] private Pose annoyed = new Pose();
    [Tooltip("Menaruh ikan ke peti es setelah dapat ikan")]
    [SerializeField] private Pose putInBox = new Pose();

    [Header("Lama Pose Sementara (detik)")]
    [SerializeField] private float castReleaseTime = 0.4f;
    [SerializeField] private float annoyedTime = 1.5f;
    [SerializeField] private float putInBoxTime = 1.2f;

    [Header("Gerak")]
    [Tooltip("Besar napas saat diam (0 = mati)")]
    [SerializeField] private float breathAmount = 0.015f;
    [SerializeField] private float breathSpeed = 2.5f;
    [Tooltip("Besar membal saat ganti pose (0 = mati)")]
    [SerializeField] private float popAmount = 0.1f;

    private Pose current;
    private Pose tempPose;      // pose sementara (kesal, taruh ke peti, lepas joran)
    private float tempUntil;
    private Vector3 baseScale;
    private float pop = 1f;     // 1 = normal, >1 = sedang membal

    private bool Enabled => body != null && idle.sprite != null;

    private void Awake()
    {
        if (body != null) baseScale = body.transform.localScale;
    }

    private void OnEnable()
    {
        cast.OnCast += HandleCast;
        bite.OnFishCaught += HandleCaught;
        bite.OnFishEscaped += HandleEscaped;
        bite.OnLineSnapped += HandleBad;
        bite.OnFishMissed += HandleBad;
    }

    private void OnDisable()
    {
        cast.OnCast -= HandleCast;
        bite.OnFishCaught -= HandleCaught;
        bite.OnFishEscaped -= HandleEscaped;
        bite.OnLineSnapped -= HandleBad;
        bite.OnFishMissed -= HandleBad;
    }

    private void Update()
    {
        if (!Enabled) return;

        Pose want = Time.time < tempUntil ? tempPose : StatePose();
        if (want != current) Apply(want);

        // Napas pelan (hanya saat siaga) dikali efek membal.
        float breath = current == idle ? Mathf.Sin(Time.time * breathSpeed) * breathAmount : 0f;
        body.transform.localScale = new Vector3(baseScale.x * pop, baseScale.y * (2f - pop + breath), baseScale.z);
    }

    // Pose menurut keadaan memancing sekarang.
    private Pose StatePose()
    {
        if (cast.State == CastController.CastState.Charging) return windUp;
        if (minigame.IsActive || rhythm.IsActive) return reeling;
        return idle;
    }

    private void Apply(Pose pose)
    {
        current = pose;
        body.sprite = pose.sprite != null ? pose.sprite : idle.sprite;
        if (rodMount != null)
        {
            Vector2 p = pose.sprite != null ? pose.rodPosition : idle.rodPosition;
            rodMount.localPosition = new Vector3(p.x, p.y, rodMount.localPosition.z);
        }

        // Membal kecil: melebar sebentar lalu kembali.
        if (popAmount <= 0f) return;
        DOTween.Kill(this);
        pop = 1f + popAmount;
        DOTween.To(() => pop, x => pop = x, 1f, 0.25f).SetEase(Ease.OutBack).SetTarget(this).SetLink(gameObject);
    }

    private void ShowFor(Pose pose, float seconds)
    {
        tempPose = pose;
        tempUntil = Time.time + seconds;
    }

    private void HandleCast()
    {
        if (castRelease.sprite != null) ShowFor(castRelease, castReleaseTime);
    }

    private void HandleCaught(FishData fish, float weight)
    {
        if (fish.isJunk) ShowFor(annoyed, annoyedTime);
        else ShowFor(putInBox, putInBoxTime);
    }

    private void HandleEscaped(FishData fish) => ShowFor(annoyed, annoyedTime);
    private void HandleBad() => ShowFor(annoyed, annoyedTime);
}

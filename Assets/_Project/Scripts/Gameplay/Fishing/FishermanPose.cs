using DG.Tweening;
using UnityEngine;

// Mengganti pose nelayan sesuai keadaan memancing (gambar diam dari artist, bukan animasi frame).
// Satu pose = satu "set lapisan": GameObject berisi Body, Rod, ArmReel, HandGrip (dan Simbol/Icebox).
// Script ini menyalakan set pose yang sedang dipakai dan mematikan set lainnya.
// Gerak tambahan lewat kode: napas pelan saat diam, dan membal kecil (squash) tiap ganti pose.
// Hanya MENDENGAR/MEMBACA CastController, BiteSystem, ReelMinigame, RhythmFinish. Tidak mengubah gameplay.
// Kalau pose Siaga masih kosong, script ini tidak melakukan apa-apa (aman dipasang sebelum gambar datang).
public class FishermanPose : MonoBehaviour
{
    [System.Serializable]
    public class Pose
    {
        [Tooltip("Set lapisan pose ini (anak objek berisi Body, Rod, dll). Kosong = pakai set Siaga")]
        public GameObject layers;
        [Tooltip("(Cara lama) Satu gambar badan, dipakai kalau Layers kosong. Boleh dibiarkan kosong")]
        public Sprite sprite;
        [Tooltip("Posisi ujung joran (local position RodMount) di pose ini. Senar ditarik dari titik ini")]
        public Vector2 rodPosition;
        [Tooltip("(Opsional) Objek yang disembunyikan selama pose ini, misal peti es diam saat pose Taruh Ikan punya peti sendiri")]
        public GameObject[] hide;

        public bool HasArt => layers != null || sprite != null;
    }

    [Header("Sumber Data")]
    [SerializeField] private CastController cast;
    [SerializeField] private BiteSystem bite;
    [SerializeField] private ReelMinigame minigame;
    [SerializeField] private RhythmFinish rhythm;

    [Header("Tampilan")]
    [Tooltip("Induk semua set pose. Dipakai untuk napas dan membal, jadi pivot-nya taruh di kaki nelayan")]
    [SerializeField] private Transform visualRoot;
    [Tooltip("(Cara lama) SpriteRenderer badan yang gambarnya diganti. Kosongkan kalau memakai set lapisan")]
    [SerializeField] private SpriteRenderer body;
    [Tooltip("(Opsional) Induk ujung joran (RodMount) yang dipindah ke ujung joran gambar tiap pose")]
    [SerializeField] private Transform rodMount;

    [Header("Pose (gambar diam dari artist)")]
    [Tooltip("Siaga / menunggu. WAJIB diisi supaya script aktif")]
    [SerializeField] private Pose idle = new Pose();
    [Tooltip("Ancang-ancang: selama Spasi ditahan sebelum melempar")]
    [SerializeField] private Pose windUp = new Pose();
    [Tooltip("Sesaat setelah melempar (opsional). Kosong = langsung Siaga")]
    [SerializeField] private Pose castRelease = new Pose();
    [Tooltip("Menarik ikan (minigame dan ritme). Kosong = Siaga")]
    [SerializeField] private Pose reeling = new Pose();
    [Tooltip("(Opsional) Pose menarik kedua. Kalau diisi, bergantian dengan Reeling supaya terlihat menggulung")]
    [SerializeField] private Pose reelingAlt = new Pose();
    [Tooltip("Kesal: kail disentak terlalu cepat, atau dapat sampah")]
    [SerializeField] private Pose annoyed = new Pose();
    [Tooltip("Sedih: ikan lepas atau senar putus. Kosong = pakai Kesal")]
    [SerializeField] private Pose sad = new Pose();
    [Tooltip("Senang: sesaat setelah dapat ikan, sebelum menaruh ke peti es. Kosong = langsung taruh")]
    [SerializeField] private Pose happy = new Pose();
    [Tooltip("Menaruh ikan ke peti es setelah dapat ikan")]
    [SerializeField] private Pose putInBox = new Pose();
    [Tooltip("Tegang: sesaat saat ikan menyambar umpan. Kosong = tidak berganti pose")]
    [SerializeField] private Pose tense = new Pose();

    [Header("Lama Pose Sementara (detik)")]
    [SerializeField] private float castReleaseTime = 0.4f;
    [SerializeField] private float tenseTime = 0.8f;
    [SerializeField] private float annoyedTime = 1.5f;
    [SerializeField] private float happyTime = 0.9f;
    [SerializeField] private float putInBoxTime = 1.2f;
    [Tooltip("Jeda ganti antara Reeling dan Reeling Alt (detik)")]
    [SerializeField] private float reelSwapTime = 0.2f;

    [Header("Gerak")]
    [Tooltip("Besar napas saat diam (0 = mati)")]
    [SerializeField] private float breathAmount = 0.015f;
    [SerializeField] private float breathSpeed = 2.5f;
    [Tooltip("Besar membal saat ganti pose (0 = mati)")]
    [SerializeField] private float popAmount = 0.1f;

    private Pose current;
    private Pose tempPose;      // pose sementara (kesal, senang, taruh ke peti, lepas joran)
    private float tempUntil;
    private Pose nextPose;      // pose sementara berikutnya (misal: Senang lalu Taruh ke peti)
    private float nextTime;
    private Transform scaleTarget;
    private Vector3 baseScale;
    private float pop = 1f;     // 1 = normal, >1 = sedang membal

    private bool Enabled => scaleTarget != null && idle.HasArt;

    private void Awake()
    {
        scaleTarget = visualRoot != null ? visualRoot : (body != null ? body.transform : null);
        if (scaleTarget != null) baseScale = scaleTarget.localScale;
    }

    private void OnEnable()
    {
        cast.OnCast += HandleCast;
        bite.OnFishCaught += HandleCaught;
        bite.OnFishEscaped += HandleEscaped;
        bite.OnLineSnapped += HandleSnapped;
        bite.OnFishMissed += HandleMissed;
        bite.OnFishBite += HandleBite;
    }

    private void OnDisable()
    {
        cast.OnCast -= HandleCast;
        bite.OnFishCaught -= HandleCaught;
        bite.OnFishEscaped -= HandleEscaped;
        bite.OnLineSnapped -= HandleSnapped;
        bite.OnFishMissed -= HandleMissed;
        bite.OnFishBite -= HandleBite;
    }

    private void Update()
    {
        if (!Enabled) return;

        // Pose sementara habis: lanjut ke pose antrean (kalau ada).
        if (Time.time >= tempUntil && nextPose != null)
        {
            ShowFor(nextPose, nextTime);
            nextPose = null;
        }

        Pose want = Time.time < tempUntil ? tempPose : StatePose();
        if (want != current) Apply(want);

        // Napas pelan (hanya saat siaga) dikali efek membal.
        float breath = current == idle ? Mathf.Sin(Time.time * breathSpeed) * breathAmount : 0f;
        scaleTarget.localScale = new Vector3(baseScale.x * pop, baseScale.y * (2f - pop + breath), baseScale.z);
    }

    // Pose menurut keadaan memancing sekarang.
    private Pose StatePose()
    {
        if (cast.State == CastController.CastState.Charging) return windUp;
        if (minigame.IsActive || rhythm.IsActive)
        {
            // Dua pose menarik bergantian supaya terlihat menggulung.
            bool alt = reelingAlt.HasArt && Mathf.FloorToInt(Time.time / reelSwapTime) % 2 == 1;
            return alt ? reelingAlt : reeling;
        }
        return idle;
    }

    private void Apply(Pose pose)
    {
        bool reelSwap = (current == reeling && pose == reelingAlt) || (current == reelingAlt && pose == reeling);
        current = pose;
        Pose shown = pose.HasArt ? pose : idle;

        // Set lapisan: nyalakan set pose ini, matikan yang lain.
        foreach (Pose p in AllPoses())
            if (p.layers != null) p.layers.SetActive(p.layers == shown.layers);
        if (body != null && shown.sprite != null) body.sprite = shown.sprite;

        // Objek yang disembunyikan pose lain dimunculkan lagi, lalu sembunyikan milik pose ini.
        foreach (Pose p in AllPoses())
            if (p.hide != null)
                foreach (GameObject h in p.hide)
                    if (h != null) h.SetActive(true);
        if (shown.hide != null)
            foreach (GameObject h in shown.hide)
                if (h != null) h.SetActive(false);

        if (rodMount != null)
            rodMount.localPosition = new Vector3(shown.rodPosition.x, shown.rodPosition.y, rodMount.localPosition.z);

        // Membal kecil: melebar sebentar lalu kembali. Tidak membal saat bergantian menggulung.
        if (popAmount <= 0f || reelSwap) return;
        DOTween.Kill(this);
        pop = 1f + popAmount;
        DOTween.To(() => pop, x => pop = x, 1f, 0.25f).SetEase(Ease.OutBack).SetTarget(this).SetLink(gameObject);
    }

    private Pose[] AllPoses()
    {
        return new[] { idle, windUp, castRelease, reeling, reelingAlt, annoyed, sad, happy, putInBox, tense };
    }

    private void ShowFor(Pose pose, float seconds)
    {
        tempPose = pose;
        tempUntil = Time.time + seconds;
        nextPose = null;
    }

    private void HandleCast()
    {
        if (castRelease.HasArt) ShowFor(castRelease, castReleaseTime);
    }

    private void HandleCaught(FishData fish, float weight)
    {
        if (fish.isJunk)
        {
            ShowFor(annoyed, annoyedTime);
            return;
        }
        // Dapat ikan: senang dulu, lalu taruh ke peti es.
        if (happy.HasArt)
        {
            ShowFor(happy, happyTime);
            nextPose = putInBox;
            nextTime = putInBoxTime;
        }
        else ShowFor(putInBox, putInBoxTime);
    }

    private void HandleEscaped(FishData fish) => ShowSad();
    private void HandleSnapped() => ShowSad();
    private void HandleMissed() => ShowFor(annoyed, annoyedTime);

    // Ikan menyambar: tegang sebentar (artist: pakai gambar yang sama dengan Senang).
    private void HandleBite()
    {
        if (tense.HasArt) ShowFor(tense, tenseTime);
    }

    private void ShowSad()
    {
        ShowFor(sad.HasArt ? sad : annoyed, annoyedTime);
    }
}

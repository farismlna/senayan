using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// Mengatur fase menunggu setelah pelampung jatuh di air:
// tunggu beberapa detik -> (belum tentu) ada ikan menyambar -> pelampung tenggelam sebentar
// -> pemain harus menekan Spasi tepat waktu untuk mengait ikan.
// Menekan Spasi saat belum ada sambaran = gulung kembali (batal).
public class BiteSystem : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private CastController cast;
    [SerializeField] private Bobber bobber;
    [SerializeField] private ReelMinigame minigame;

    [Header("Data Ikan")]
    [Tooltip("Zona tempat pemain memancing sekarang")]
    [SerializeField] private FishData.Zone currentZone = FishData.Zone.Pantai;
    [Tooltip("Semua ikan (kedua zona). Ikan dipilih sesuai zona dan kedalaman")]
    [SerializeField] private FishData[] fishList;
    [Tooltip("Sampah yang bisa tersangkut kalau melempar tanpa umpan")]
    [SerializeField] private FishData[] junkList;

    [Header("Umpan")]
    [Tooltip("Tas umpan. Dengan umpan, sampah tidak akan tersangkut")]
    [SerializeField] private BaitBag baitBag;
    [Tooltip("Peluang sampah tersangkut kalau tanpa umpan")]
    [SerializeField, Range(0f, 1f)] private float junkChance = 0.2f;

    [Header("Waktu")]
    [Tooltip("Waktu tunggu paling cepat sebelum ada kemungkinan sambaran (detik)")]
    [SerializeField] private float minWait = 2f;
    [Tooltip("Waktu tunggu paling lama (detik)")]
    [SerializeField] private float maxWait = 6f;
    [Tooltip("Peluang ada sambaran setiap kali waktu tunggu habis. Kalau gagal, tunggu lagi")]
    [SerializeField, Range(0f, 1f)] private float biteChance = 0.8f;
    [Tooltip("Batas waktu menekan Spasi setelah pelampung tenggelam (detik)")]
    [SerializeField] private float hookWindow = 0.8f;

    [Header("Umpan Hidup")]
    [Tooltip("Waktu tunggu paling cepat sampai ikan besar menyambar umpan hidup (detik)")]
    [SerializeField] private float liveBaitMinWait = 1f;
    [Tooltip("Waktu tunggu paling lama untuk umpan hidup (detik)")]
    [SerializeField] private float liveBaitMaxWait = 2.5f;

    [Header("Lempar Pas (PerfectCast)")]
    [Tooltip("Waktu tunggu paling cepat setelah lemparan pas (detik). Sambaran pertama pasti datang")]
    [SerializeField] private float perfectMinWait = 0.5f;
    [Tooltip("Waktu tunggu paling lama setelah lemparan pas (detik)")]
    [SerializeField] private float perfectMaxWait = 1.5f;

    // Dipanggil PerfectCast setiap lemparan: true = lemparan pas di titik ramai, sambaran pertama lebih cepat dan pasti.
    public void SetFastBite(bool fast) => fastBite = fast;

    // Dipanggil LocationController saat pindah zona.
    public void SetZone(FishData.Zone zone) => currentZone = zone;

    // Dipanggil Tutorial pada lemparan pertama: paksa ikan Tier 1 (bukan sampah) & cepat menyambar.
    public bool TutorialForceTier1 { get; set; }

    public bool IsBiting { get; private set; }
    // Tier ikan yang akan menyambar umpan hidup. 0 = tidak ada umpan hidup.
    public int LiveBaitTier { get; private set; }
    // True jika tangkapan terakhir dipancing menggunakan buff Umpan Hidup (dibaca Tutorial untuk pengingat 3x).
    public bool LastCatchUsedLiveBait { get; private set; }

    // Dikirim saat ikan berhasil dikait (sebelum minigame).
    // Pelampung tenggelam: ada ikan menyambar (belum dikait).
    public event Action OnFishBite;
    public event Action<FishData, float> OnFishHooked;
    // Dikirim saat pemain terlambat menekan Spasi.
    public event Action OnFishMissed;
    // Dikirim saat ikan/sampah benar-benar didapat. Nanti box es mendengarkan ini.
    public event Action<FishData, float> OnFishCaught;
    // Dikirim saat senar putus (nanti mengurangi stok Set pancing).
    public event Action OnLineSnapped;
    // Dikirim saat ikan kecil yang kalah berubah jadi umpan hidup.
    public event Action<FishData> OnLiveBait;
    // Dikirim saat ikan lepas biasa (bar habis, tidak jadi umpan hidup).
    public event Action<FishData> OnFishEscaped;

    private FishData bitingFish;
    private float bitingWeight;
    private bool bitingUsedLiveBait;
    private Coroutine waitRoutine;
    private BaitBag.BaitType activeBait; // umpan yang terpasang di lemparan ini
    private bool fastBite;               // lemparan ini pas: tunggu pertama dipercepat

    private void OnEnable()
    {
        cast.OnBobberLanded += HandleBobberLanded;
        minigame.OnCaught += HandleCaught;
        minigame.OnEscaped += HandleEscaped;
        minigame.OnLineSnapped += HandleLineSnapped;
    }

    private void OnDisable()
    {
        cast.OnBobberLanded -= HandleBobberLanded;
        minigame.OnCaught -= HandleCaught;
        minigame.OnEscaped -= HandleEscaped;
        minigame.OnLineSnapped -= HandleLineSnapped;
        StopWaiting();
    }

    private void Update()
    {
        // Input hanya diurus di sini selama pelampung di air dan minigame tidak berjalan.
        if (cast.State != CastController.CastState.Waiting) return;
        if (minigame.IsActive) return;
        if (PauseMenu.IsPaused || Tutorial.IsFreezing) return; // saat pause / dialog tutorial, input diabaikan

        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.spaceKey.wasPressedThisFrame) return;

        if (IsBiting)
        {
            Hook();
        }
        else
        {
            // Terlalu cepat: belum ada yang menyambar, kail digulung kembali (umpan hidup ikut hilang).
            CancelAndReelIn();
        }
    }

    // Dipanggil Tutorial saat pemain menekan Spasi/Lanjut di freeze-frame sambaran: langsung kait ikan!
    public void TutorialHookNow()
    {
        if (IsBiting) Hook();
    }

    // Batalkan penantian dan gulung kail. Dipakai saat pemain menekan Spasi terlalu cepat,
    // dan oleh DayCycle saat magrib. Tidak berpengaruh kalau minigame sedang berjalan.
    public void CancelAndReelIn()
    {
        if (cast.State != CastController.CastState.Waiting || minigame.IsActive) return;

        if (IsBiting) bobber.StopBite();
        StopWaiting();
        SetLiveBaitTier(0);
        cast.ReelIn();
    }

    private void HandleBobberLanded(float depth)
    {
        if (LiveBaitTier > 0)
        {
            // Lemparan ulang dengan umpan hidup: ikan kecil tadi jadi umpannya, umpan di tas tidak terpakai.
            activeBait = BaitBag.BaitType.None;
            StartWaiting();
            return;
        }
        activeBait = baitBag != null ? baitBag.UseSelected() : BaitBag.BaitType.None;
        if (activeBait != BaitBag.BaitType.None) Debug.Log($"Pakai umpan {activeBait}");
        StartWaiting();
    }

    private void StartWaiting()
    {
        StopWaiting();
        waitRoutine = StartCoroutine(WaitForBite());
    }

    private IEnumerator WaitForBite()
    {
        // Ulangi terus sampai ikan dikait atau kail digulung.
        while (true)
        {
            if (LiveBaitTier > 0)
            {
                // Umpan hidup: ikan besar pasti datang, dan lebih cepat.
                yield return new WaitForSeconds(Random.Range(liveBaitMinWait, liveBaitMaxWait));
            }
            else if (TutorialForceTier1)
            {
                // Lemparan pertama tutorial: cepat datang & pasti menyambar ikan Tier 1.
                yield return new WaitForSeconds(Random.Range(0.7f, 1.3f));
            }
            else if (fastBite)
            {
                // Lempar pas: ikan cepat datang dan pasti menyambar (sekali saja).
                fastBite = false;
                yield return new WaitForSeconds(Random.Range(perfectMinWait, perfectMaxWait));
            }
            else
            {
                yield return new WaitForSeconds(Random.Range(minWait, maxWait));
                if (Random.value > biteChance) continue; // belum ada yang tertarik, tunggu lagi
            }

            bool fromLiveBait = LiveBaitTier > 0;
            FishData fish = PickFish(cast.CurrentDepth);
            // Umpan hidup habis dimakan begitu ada yang menyambar. Warna pelampung tetap kuning
            // sampai tarikan selesai (dikembalikan di RefreshBobberColor), supaya pemain tahu ini ikan besar.
            LiveBaitTier = 0;
            if (fish == null) { RefreshBobberColor(); continue; } // tidak ada ikan di kedalaman ini

            // Ada yang menyambar!
            bitingFish = fish;
            bitingWeight = fish.RandomWeight();
            bitingUsedLiveBait = fromLiveBait;
            IsBiting = true;
            bobber.PlayBite();
            OnFishBite?.Invoke();

            yield return new WaitForSeconds(hookWindow);

            // Kalau sampai di sini, pemain terlambat. Ikan pergi, pelampung mengapung lagi.
            IsBiting = false;
            bobber.StopBite();
            Debug.Log("Terlambat! Ikan lepas.");
            RefreshBobberColor();
            OnFishMissed?.Invoke();
        }
    }

    private void Hook()
    {
        StopWaiting();
        OnFishHooked?.Invoke(bitingFish, bitingWeight);

        if (bitingFish.isJunk)
        {
            // Sampah tidak melawan: langsung didapat tanpa minigame.
            bobber.StopBite();
            HandleCaught(bitingFish, bitingWeight);
            return;
        }

        // Ikan: pelampung tetap bergetar selama minigame tarik ikan.
        minigame.Begin(bitingFish, bitingWeight);
    }

    private void HandleCaught(FishData fish, float weight)
    {
        LastCatchUsedLiveBait = bitingUsedLiveBait;
        Debug.Log($"Dapat {fish.fishName} {weight:0.0} kg, harga Rp{fish.GetPrice(weight)}");
        RefreshBobberColor();
        OnFishCaught?.Invoke(fish, weight);
        cast.ReelIn();
    }

    private void HandleEscaped(FishData fish, float weight)
    {
        // LOSE TO WIN: ikan kecil yang kalah jadi umpan hidup untuk ikan satu tier di atasnya.
        int nextTier = fish.tier + 1;
        if (HasFishOfTier(nextTier))
        {
            SetLiveBaitTier(nextTier);
            Debug.Log($"{fish.fishName} lepas tapi terluka, jadi umpan hidup! Tunggu ikan tier {nextTier}...");
            OnLiveBait?.Invoke(fish);
            bobber.StopBite();
            // Kail digulung dulu; pemain harus melempar ulang. Pelampung tetap kuning sampai umpan hidup dipakai.
            cast.ReelIn();
            return;
        }

        Debug.Log($"{fish.fishName} lepas.");
        RefreshBobberColor();
        OnFishEscaped?.Invoke(fish);
        cast.ReelIn();
    }

    private void HandleLineSnapped(FishData fish)
    {
        Debug.Log($"Senar putus! {fish.fishName} kabur membawa kail.");
        RefreshBobberColor();
        OnLineSnapped?.Invoke();
        cast.ReelIn();
    }

    // Samakan warna pelampung dengan umpan hidup sekarang (dipakai setelah tarikan ikan umpan hidup selesai).
    private void RefreshBobberColor() => bobber.SetLiveBait(LiveBaitTier > 0);

    // Hapus umpan hidup yang belum terpakai (dipakai DayCycle saat hari baru dimulai).
    public void ClearLiveBait() => SetLiveBaitTier(0);

    // Ubah umpan hidup sekaligus warna pelampung, supaya pemain tahu ada umpan hidup.
    private void SetLiveBaitTier(int tier)
    {
        LiveBaitTier = tier;
        bobber.SetLiveBait(tier > 0);
    }

    private bool HasFishOfTier(int tier)
    {
        foreach (FishData fish in fishList)
        {
            if (fish.zone == currentZone && fish.tier == tier) return true;
        }
        return false;
    }

    private void StopWaiting()
    {
        if (waitRoutine != null) StopCoroutine(waitRoutine);
        waitRoutine = null;
        IsBiting = false;
    }

    // Pilih acak satu ikan yang hidup di zona dan kedalaman ini.
    // Tanpa umpan, ada peluang sampah yang tersangkut.
    // Dengan umpan hidup, yang datang pasti ikan tier tersebut (tidak peduli kedalaman).
    private FishData PickFish(float depth)
    {
        List<FishData> candidates = new List<FishData>();

        if (LiveBaitTier > 0)
        {
            foreach (FishData fish in fishList)
            {
                if (fish.zone == currentZone && fish.tier == LiveBaitTier)
                    candidates.Add(fish);
            }
            return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
        }

        if (TutorialForceTier1)
        {
            // Tutorial lemparan pertama: wajib ikan Tier 1 (bukan sampah) agar pasti bisa berubah jadi Umpan Hidup.
            foreach (FishData fish in fishList)
            {
                if (fish.zone == currentZone && fish.tier == 1 && !fish.isJunk)
                    candidates.Add(fish);
            }
            if (candidates.Count > 0) return candidates[Random.Range(0, candidates.Count)];
        }

        bool hasBait = activeBait != BaitBag.BaitType.None;
        if (!hasBait && junkList.Length > 0 && Random.value < junkChance)
            return junkList[Random.Range(0, junkList.Length)];

        // Ikan di zona dan kedalaman ini. Kalau pakai umpan, hanya tier yang tertarik umpan itu.
        foreach (FishData fish in fishList)
        {
            if (fish.zone == currentZone && fish.CanBiteAt(depth) && (!hasBait || baitBag.Attracts(activeBait, fish.tier)))
                candidates.Add(fish);
        }

        // Umpan tidak cocok dengan ikan di kedalaman ini: ikan biasa tetap datang (umpannya sia-sia).
        if (candidates.Count == 0 && hasBait)
        {
            foreach (FishData fish in fishList)
            {
                if (fish.zone == currentZone && fish.CanBiteAt(depth))
                    candidates.Add(fish);
            }
        }

        if (candidates.Count == 0) return null;
        return candidates[Random.Range(0, candidates.Count)];
    }
}

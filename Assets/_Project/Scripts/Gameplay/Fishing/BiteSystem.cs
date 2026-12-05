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

    [Header("Data Ikan")]
    [Tooltip("Zona tempat pemain memancing sekarang")]
    [SerializeField] private FishData.Zone currentZone = FishData.Zone.Pantai;
    [Tooltip("Semua ikan (kedua zona). Ikan dipilih sesuai zona dan kedalaman")]
    [SerializeField] private FishData[] fishList;
    [Tooltip("Sampah yang bisa tersangkut kalau melempar tanpa umpan")]
    [SerializeField] private FishData[] junkList;

    [Header("Umpan (sementara, sebelum ada sistem umpan)")]
    [Tooltip("Dengan umpan, sampah tidak akan tersangkut")]
    [SerializeField] private bool hasBait = false;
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

    public bool IsBiting { get; private set; }

    // Dikirim saat ikan berhasil dikait: data ikan + beratnya (kg).
    // Nanti minigame tarik ikan mendengarkan event ini.
    public event Action<FishData, float> OnFishHooked;
    // Dikirim saat pemain terlambat menekan Spasi.
    public event Action OnFishMissed;

    private FishData bitingFish;
    private float bitingWeight;
    private Coroutine waitRoutine;

    private void OnEnable()
    {
        cast.OnBobberLanded += HandleBobberLanded;
    }

    private void OnDisable()
    {
        cast.OnBobberLanded -= HandleBobberLanded;
        StopWaiting();
    }

    private void Update()
    {
        // Input hanya diurus di sini selama pelampung di air.
        if (cast.State != CastController.CastState.Waiting) return;

        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.spaceKey.wasPressedThisFrame) return;

        if (IsBiting)
        {
            Hook();
        }
        else
        {
            // Terlalu cepat: belum ada yang menyambar, kail digulung kembali.
            StopWaiting();
            cast.ReelIn();
        }
    }

    private void HandleBobberLanded(float depth)
    {
        StopWaiting();
        waitRoutine = StartCoroutine(WaitForBite());
    }

    private IEnumerator WaitForBite()
    {
        // Ulangi terus sampai ikan dikait atau kail digulung.
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minWait, maxWait));

            if (Random.value > biteChance) continue; // belum ada yang tertarik, tunggu lagi

            FishData fish = PickFish(cast.CurrentDepth);
            if (fish == null) continue; // tidak ada ikan di kedalaman ini

            // Ada yang menyambar!
            bitingFish = fish;
            bitingWeight = fish.RandomWeight();
            IsBiting = true;
            bobber.PlayBite();

            yield return new WaitForSeconds(hookWindow);

            // Kalau sampai di sini, pemain terlambat. Ikan pergi, pelampung mengapung lagi.
            IsBiting = false;
            bobber.StopBite();
            Debug.Log("Terlambat! Ikan lepas.");
            OnFishMissed?.Invoke();
        }
    }

    private void Hook()
    {
        StopWaiting();
        bobber.StopBite();

        int price = bitingFish.GetPrice(bitingWeight);
        Debug.Log($"Kena! {bitingFish.fishName} {bitingWeight:0.0} kg, harga Rp{price}");
        OnFishHooked?.Invoke(bitingFish, bitingWeight);

        // Sementara: langsung gulung. Nanti diganti minigame tarik ikan.
        cast.ReelIn();
    }

    private void StopWaiting()
    {
        if (waitRoutine != null) StopCoroutine(waitRoutine);
        waitRoutine = null;
        IsBiting = false;
    }

    // Pilih acak satu ikan yang hidup di zona dan kedalaman ini.
    // Tanpa umpan, ada peluang sampah yang tersangkut.
    private FishData PickFish(float depth)
    {
        if (!hasBait && junkList.Length > 0 && Random.value < junkChance)
            return junkList[Random.Range(0, junkList.Length)];

        List<FishData> candidates = new List<FishData>();
        foreach (FishData fish in fishList)
        {
            if (fish.zone == currentZone && fish.CanBiteAt(depth))
                candidates.Add(fish);
        }

        if (candidates.Count == 0) return null;
        return candidates[Random.Range(0, candidates.Count)];
    }
}

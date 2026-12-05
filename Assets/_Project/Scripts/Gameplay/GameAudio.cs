using UnityEngine;

// Menghubungkan kejadian di game dengan suara. Hanya MENDENGAR event, lalu meminta AudioManager memutar klip.
// Nama klip mengikuti daftar audio di tab ASSETS. Slot yang kosong dilewati tanpa error.
public class GameAudio : MonoBehaviour
{
    [Header("Sumber Event")]
    [SerializeField] private DayCycle dayCycle;
    [SerializeField] private CastController cast;
    [SerializeField] private BiteSystem bite;
    [SerializeField] private ReelMinigame minigame;
    [SerializeField] private RhythmFinish rhythm;
    [SerializeField] private FishMarket market;
    [SerializeField] private Shop shop;
    [SerializeField] private LocationController location;

    [Header("Musik dan Ambience")]
    [Tooltip("Music_Mancing: diputar selama hari berjalan")]
    [SerializeField] private AudioClip musicFishing;
    [Tooltip("Music_Judul: layar judul (boleh kosong, nanti pakai musik mancing)")]
    [SerializeField] private AudioClip musicTitle;
    [Tooltip("Ambience_Ombak: latar selama di laut")]
    [SerializeField] private AudioClip ambienceWaves;

    [Header("SFX Memancing")]
    [SerializeField] private AudioClip sfxCast;          // SFX_Lempar
    [SerializeField] private AudioClip sfxSplashSmall;   // SFX_CipratanKecil
    [SerializeField] private AudioClip sfxBite;          // SFX_Sambaran
    [SerializeField] private AudioClip sfxReelIn;        // SFX_Gulung (P2)
    [SerializeField] private AudioClip sfxBarFull;       // tulisan AMBIL!
    [SerializeField] private AudioClip sfxNoteHit;       // SFX_NotKena
    [SerializeField] private AudioClip sfxNoteMiss;      // SFX_NotMeleset
    [SerializeField] private AudioClip sfxFishCaught;    // SFX_IkanDidapat
    [SerializeField] private AudioClip sfxJunk;          // SFX_Sampah (P2, kosong = pakai SFX_IkanDidapat)
    [SerializeField] private AudioClip sfxFishEscaped;   // SFX_IkanLepas (P2)
    [SerializeField] private AudioClip sfxLiveBait;      // SFX_UmpanHidup
    [SerializeField] private AudioClip sfxLineSnapped;   // SFX_SenarPutus

    [Header("SFX Ekonomi dan Hari")]
    [SerializeField] private AudioClip sfxCashier;       // SFX_Kasir (jual dan beli)
    [SerializeField] private AudioClip sfxBoat;          // SFX_Perahu (P2)
    [SerializeField] private AudioClip sfxMagrib;        // SFX_Magrib
    [SerializeField] private AudioClip sfxWin;           // SFX_Menang
    [SerializeField] private AudioClip sfxLose;          // SFX_Gagal

    private void OnEnable()
    {
        dayCycle.OnDayStarted += HandleDayStarted;
        dayCycle.OnMagrib += HandleMagrib;
        dayCycle.OnWon += HandleWon;
        dayCycle.OnLost += HandleLost;

        cast.OnCast += HandleCast;
        cast.OnBobberLanded += HandleBobberLanded;
        cast.OnReeledIn += HandleReeledIn;

        bite.OnFishBite += HandleBite;
        bite.OnFishCaught += HandleCaught;
        bite.OnFishEscaped += HandleEscaped;
        bite.OnLiveBait += HandleLiveBait;
        bite.OnLineSnapped += HandleSnapped;

        minigame.OnBarFull += HandleBarFull;
        rhythm.OnNoteResult += HandleNote;

        market.OnSold += HandleSold;
        shop.OnUpgraded += HandleUpgraded;
        shop.OnItemBought += HandleItemBought;
        location.OnPlaceChanged += HandlePlaceChanged;
    }

    private void OnDisable()
    {
        dayCycle.OnDayStarted -= HandleDayStarted;
        dayCycle.OnMagrib -= HandleMagrib;
        dayCycle.OnWon -= HandleWon;
        dayCycle.OnLost -= HandleLost;

        cast.OnCast -= HandleCast;
        cast.OnBobberLanded -= HandleBobberLanded;
        cast.OnReeledIn -= HandleReeledIn;

        bite.OnFishBite -= HandleBite;
        bite.OnFishCaught -= HandleCaught;
        bite.OnFishEscaped -= HandleEscaped;
        bite.OnLiveBait -= HandleLiveBait;
        bite.OnLineSnapped -= HandleSnapped;

        minigame.OnBarFull -= HandleBarFull;
        rhythm.OnNoteResult -= HandleNote;

        market.OnSold -= HandleSold;
        shop.OnUpgraded -= HandleUpgraded;
        shop.OnItemBought -= HandleItemBought;
        location.OnPlaceChanged -= HandlePlaceChanged;
    }

    private void Start()
    {
        // Layar judul: musik judul (atau musik mancing kalau belum ada).
        if (dayCycle.ShowsTitle) Music(musicTitle != null ? musicTitle : musicFishing);
    }

    // Singkatan supaya tiap handler cukup satu baris.
    private static void Sfx(AudioClip clip)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(clip);
    }

    private static void Music(AudioClip clip)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(clip);
    }

    private void HandleDayStarted(int day)
    {
        Music(musicFishing);
        UpdateAmbience();
    }

    private void HandleMagrib() => Sfx(sfxMagrib);

    private void HandleWon()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.StopMusic();
        Sfx(sfxWin);
    }

    private void HandleLost()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.StopMusic();
        Sfx(sfxLose);
    }

    private void HandleCast() => Sfx(sfxCast);
    private void HandleBobberLanded(float depth) => Sfx(sfxSplashSmall);
    private void HandleReeledIn() => Sfx(sfxReelIn);
    private void HandleBite() => Sfx(sfxBite);
    private void HandleBarFull() => Sfx(sfxBarFull);
    private void HandleNote(bool hit) => Sfx(hit ? sfxNoteHit : sfxNoteMiss);

    private void HandleCaught(FishData fish, float weight)
    {
        Sfx(fish.isJunk && sfxJunk != null ? sfxJunk : sfxFishCaught);
    }

    private void HandleEscaped(FishData fish) => Sfx(sfxFishEscaped);
    private void HandleLiveBait(FishData fish) => Sfx(sfxLiveBait);
    private void HandleSnapped() => Sfx(sfxLineSnapped);

    private void HandleSold(int count, int total)
    {
        if (count > 0) Sfx(sfxCashier);
    }

    private void HandleUpgraded(Shop.UpgradeType type, int level) => Sfx(sfxCashier);
    private void HandleItemBought(Shop.ItemType type) => Sfx(sfxCashier);

    private void HandlePlaceChanged(LocationController.Place place)
    {
        if (place == LocationController.Place.Traveling) Sfx(sfxBoat);
        UpdateAmbience();
    }

    // Ombak hanya terdengar saat di laut atau berlayar.
    private void UpdateAmbience()
    {
        if (AudioManager.Instance == null) return;
        if (location.Current == LocationController.Place.Dock) AudioManager.Instance.StopAmbience();
        else AudioManager.Instance.PlayAmbience(ambienceWaves);
    }
}

using UnityEngine;
using UnityEngine.UI;

// Panel kedalaman (tampak samping): pengukur vertikal 0 m (atas) sampai dasar laut (bawah).
// Area terang = jangkauan Joran sekarang. Penanda = kedalaman kail.
// Saat mengisi power, penanda menunjukkan kedalaman yang didapat kalau Spasi dilepas sekarang.
// Hanya MEMBACA CastController, BiteSystem, dan ReelMinigame.
public class DepthPanelUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private CastController cast;
    [SerializeField] private BiteSystem bite;
    [SerializeField] private ReelMinigame minigame;

    [Header("Panel")]
    [Tooltip("CanvasGroup panel, untuk menyembunyikan panel saat tidak sedang melempar/menunggu")]
    [SerializeField] private CanvasGroup group;
    [Tooltip("Centang: panel hanya tampil saat mengatur power (Spasi ditahan), lalu sembunyi setelah kail dilempar supaya pelampung tidak tertutup")]
    [SerializeField] private bool onlyWhileCharging = true;

    [Header("Pengukur")]
    [Tooltip("Batang pengukur. Pivot Y = 1 (atas)")]
    [SerializeField] private RectTransform gauge;
    [Tooltip("Area jangkauan Joran. Anchor atas-melebar, Pivot Y = 1")]
    [SerializeField] private RectTransform reachArea;
    [Tooltip("Penanda kedalaman kail. Anchor atas-tengah")]
    [SerializeField] private RectTransform marker;

    [Header("Titik Ramai (opsional, Lempar Pas)")]
    [SerializeField] private PerfectCast perfectCast;
    [Tooltip("Penanda titik ramai. Anchor atas-melebar, Pivot Y = 0.5. Tingginya diatur otomatis sesuai lebar titik ramai")]
    [SerializeField] private RectTransform sweetSpotMarker;

    [Header("Teks")]
    [SerializeField] private Text statusText;
    [SerializeField] private Text depthText;
    [Tooltip("Label di bawah pengukur (kedalaman dasar laut)")]
    [SerializeField] private Text bottomLabel;
    [SerializeField] private Text hintText;

    [Header("Label (placeholder, boleh diganti tim)")]
    [SerializeField] private string chargingLabel = "LEMPAR";
    [SerializeField] private string waitingLabel = "MENUNGGU";
    [SerializeField] private string bitingLabel = "DISAMBAR!";
    [SerializeField] private string liveBaitLabel = "UMPAN HIDUP";
    [SerializeField] private string chargingHint = "Lepas SPASI";
    [SerializeField] private string waitingHint = "SPASI = gulung";
    [SerializeField] private string bitingHint = "Tekan SPASI!";
    [SerializeField] private string liveBaitHint = "Ikan besar datang!";

    private void Start()
    {
        bottomLabel.text = $"{cast.SeaDepthMeters:0} m";
    }

    private void Update()
    {
        CastController.CastState state = cast.State;
        bool charging = state == CastController.CastState.Charging;
        bool afterCast = state == CastController.CastState.Flying || state == CastController.CastState.Waiting;
        bool show = (charging || (!onlyWhileCharging && afterCast)) && !minigame.IsActive;
        group.alpha = show ? 1f : 0f;
        if (!show) return;

        // Kedalaman 0..1: saat mengisi power = perkiraan, setelah dilempar = kedalaman kail.
        float depth = charging ? cast.Power * cast.MaxDepth : cast.CurrentDepth;

        reachArea.localScale = new Vector3(1f, cast.MaxDepth, 1f);
        marker.anchoredPosition = new Vector2(marker.anchoredPosition.x, -depth * gauge.rect.height);
        depthText.text = $"{depth * cast.SeaDepthMeters:0} m";

        if (perfectCast != null && sweetSpotMarker != null)
        {
            float h = gauge.rect.height;
            sweetSpotMarker.anchoredPosition = new Vector2(sweetSpotMarker.anchoredPosition.x, -perfectCast.SweetSpot01 * h);
            sweetSpotMarker.sizeDelta = new Vector2(sweetSpotMarker.sizeDelta.x, perfectCast.Tolerance01 * 2f * h);
        }

        if (charging)
        {
            statusText.text = chargingLabel;
            hintText.text = chargingHint;
        }
        else if (bite.IsBiting)
        {
            statusText.text = bitingLabel;
            hintText.text = bitingHint;
        }
        else if (bite.LiveBaitTier > 0)
        {
            statusText.text = liveBaitLabel;
            hintText.text = liveBaitHint;
        }
        else
        {
            statusText.text = waitingLabel;
            hintText.text = waitingHint;
        }
    }
}

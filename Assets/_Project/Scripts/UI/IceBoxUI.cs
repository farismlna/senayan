using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Tampilan box es grid (mengikuti panel BOX ES di Figma).
// Klik kiri ikan = ambil, klik kiri di grid = taruh. Q atau klik kanan = putar ikan yang dipegang.
// Tombol: Atur Otomatis, Buang (ikan yang dipegang), Tutup.
// Hanya MEMBACA IceBox dan memanggil aksinya; aturan muat/tidak tetap di IceBox.
public class IceBoxUI : MonoBehaviour
{
    [Header("Sumber Data")]
    [SerializeField] private IceBox iceBox;

    [Header("Panel")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Text titleText;
    [SerializeField] private Text valueText;

    [Header("Grid")]
    [Tooltip("Area grid. Anchor dan Pivot kiri-atas (0, 1). Ukurannya diatur otomatis")]
    [SerializeField] private RectTransform grid;
    [Tooltip("Ukuran satu kotak grid (pixel, pada resolusi 1920x1080)")]
    [SerializeField] private float cellSize = 100f;
    [Tooltip("(Opsional) Area tempat grid diletakkan di tengahnya, misalnya bingkai gelap di belakang grid. Kosong = posisi grid tidak diubah")]
    [SerializeField] private RectTransform centerIn;
    [SerializeField] private Color cellColor = new Color(0.85f, 0.93f, 0.97f, 0.35f);

    [Header("Ikan Baru (belum muat)")]
    [SerializeField] private RectTransform pendingArea;
    [SerializeField] private GameObject pendingLabel;

    [Header("Tombol")]
    [Tooltip("Tombol buka box es di HUD")]
    [SerializeField] private Button openButton;
    [SerializeField] private Button autoButton;
    [SerializeField] private Button discardButton;
    [SerializeField] private Button closeButton;

    [Header("Warna Ikan")]
    [Tooltip("Elemen 0 = sampah, 1-4 = tier ikan")]
    [SerializeField] private Color[] tierColors =
    {
        new Color(0.6f, 0.6f, 0.6f), new Color(0.55f, 0.8f, 0.95f), new Color(0.5f, 0.8f, 0.45f),
        new Color(0.95f, 0.65f, 0.3f), new Color(0.75f, 0.5f, 0.85f)
    };
    [SerializeField] private Color validColor = new Color(0.45f, 0.9f, 0.4f);
    [SerializeField] private Color invalidColor = new Color(0.95f, 0.3f, 0.25f);

    [Header("Info Ikan saat Kursor di Atasnya (opsional)")]
    [Tooltip("Panel kecil yang mengikuti kursor. Taruh paling bawah di dalam IceBoxPanel, matikan Raycast Target. Atur Pivot supaya muncul di samping kursor, misal (-0.1, 1.1)")]
    [SerializeField] private RectTransform tooltip;
    [SerializeField] private Text tooltipNameText;
    [Tooltip("Berat dan harga ikan")]
    [SerializeField] private Text tooltipInfoText;

    [Header("Persen Isi Box (opsional)")]
    [Tooltip("Teks persen isi, misal \"75%\"")]
    [SerializeField] private Text fillPercentText;
    [Tooltip("Gambar bar isi. Image Type harus Filled")]
    [SerializeField] private Image fillBar;

    [Header("Label (placeholder, boleh diganti tim)")]
    [SerializeField] private string titleLabel = "BOX ES";
    [SerializeField] private string valueLabel = "Nilai";

    private readonly List<GameObject> cellViews = new List<GameObject>();
    private readonly Dictionary<CaughtFish, Image> fishViews = new Dictionary<CaughtFish, Image>();
    private Vector2Int builtGridSize;

    private CaughtFish held;        // ikan yang sedang dipegang mouse (null = tidak ada)
    private bool heldRotated;

    private void OnEnable()
    {
        iceBox.OnChanged += Refresh;
        iceBox.OnOpenChanged += HandleOpenChanged;
        openButton.onClick.AddListener(iceBox.Open);
        autoButton.onClick.AddListener(HandleAuto);
        discardButton.onClick.AddListener(HandleDiscard);
        closeButton.onClick.AddListener(iceBox.Close);
    }

    private void OnDisable()
    {
        iceBox.OnChanged -= Refresh;
        iceBox.OnOpenChanged -= HandleOpenChanged;
        openButton.onClick.RemoveListener(iceBox.Open);
        autoButton.onClick.RemoveListener(HandleAuto);
        discardButton.onClick.RemoveListener(HandleDiscard);
        closeButton.onClick.RemoveListener(iceBox.Close);
    }

    private void Start()
    {
        SetVisible(false);
        Refresh();
    }

    private void Update()
    {
        openButton.interactable = iceBox.CanOpen && !iceBox.IsOpen;
        if (!iceBox.IsOpen)
        {
            ShowTooltip(null, Vector2.zero);
            return;
        }

        discardButton.interactable = held != null;
        pendingLabel.SetActive(iceBox.Pending != null && held != iceBox.Pending);

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 screen = mouse.position.ReadValue();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(grid, screen, null, out Vector2 local);
        bool overGrid = RectTransformUtility.RectangleContainsScreenPoint(grid, screen, null);
        bool overPending = RectTransformUtility.RectangleContainsScreenPoint(pendingArea, screen, null);

        // Info ikan di bawah kursor (hanya saat tidak sedang memegang ikan).
        CaughtFish hovered = null;
        if (held == null)
        {
            if (overGrid)
                hovered = iceBox.GetFishAt(new Vector2Int(Mathf.FloorToInt(local.x / cellSize), Mathf.FloorToInt(-local.y / cellSize)));
            else if (overPending)
                hovered = iceBox.Pending;
        }
        ShowTooltip(hovered, screen);

        if (held == null)
        {
            if (!mouse.leftButton.wasPressedThisFrame) return;

            if (overGrid)
            {
                var cell = new Vector2Int(Mathf.FloorToInt(local.x / cellSize), Mathf.FloorToInt(-local.y / cellSize));
                CaughtFish fish = iceBox.GetFishAt(cell);
                if (fish != null) Pick(fish);
            }
            else if (overPending && iceBox.Pending != null)
            {
                Pick(iceBox.Pending);
            }
            return;
        }

        // Sedang memegang ikan.
        Keyboard kb = Keyboard.current;
        if (mouse.rightButton.wasPressedThisFrame || (kb != null && kb.qKey.wasPressedThisFrame))
        {
            heldRotated = !heldRotated;
            Image heldView = fishViews[held];
            heldView.rectTransform.sizeDelta = ViewSize(held.GetSize(heldRotated));
            Transform icon = heldView.transform.Find("Icon");
            if (icon != null) icon.localRotation = Quaternion.Euler(0f, 0f, heldRotated ? 90f : 0f);
        }

        // Kotak kiri-atas ikan, dengan mouse di tengah ikan.
        Vector2Int size = held.GetSize(heldRotated);
        var target = new Vector2Int(
            Mathf.RoundToInt(local.x / cellSize - size.x / 2f),
            Mathf.RoundToInt(-local.y / cellSize - size.y / 2f));

        Image view = fishViews[held];
        if (overGrid)
        {
            // Tempel ke grid, hijau kalau muat, merah kalau tidak.
            view.rectTransform.anchoredPosition = FishPos(target);
            view.color = iceBox.CanPlace(held, target, heldRotated) ? validColor : invalidColor;
        }
        else
        {
            view.rectTransform.anchoredPosition = local + new Vector2(-size.x, size.y) * cellSize / 2f;
            view.color = FishColor(held);
        }

        if (!mouse.leftButton.wasPressedThisFrame) return;

        if (overGrid)
        {
            if (!iceBox.TryMove(held, target, heldRotated))
            {
                view.transform.DOKill(true);
                view.transform.DOPunchScale(Vector3.one * 0.1f, 0.2f, 8).SetLink(view.gameObject);
            }
        }
        else if (overPending && held == iceBox.Pending)
        {
            Refresh(); // kembalikan ikan baru ke tempatnya
        }
    }

    private void Pick(CaughtFish fish)
    {
        held = fish;
        heldRotated = fish.Rotated;
        Image view = fishViews[fish];
        view.transform.SetAsLastSibling(); // tampil di atas ikan lain
        view.transform.DOKill(true);
        view.transform.DOPunchScale(Vector3.one * 0.1f, 0.15f, 6).SetLink(view.gameObject);
    }

    private void HandleAuto()
    {
        iceBox.AutoArrange(); // memanggil Refresh lewat OnChanged
    }

    private void HandleDiscard()
    {
        if (held != null) iceBox.Discard(held);
    }

    private void HandleOpenChanged(bool open)
    {
        SetVisible(open);
        if (!open) return;

        Refresh();
        transform.DOKill(true);
        transform.localScale = Vector3.one * 0.9f;
        transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    private void SetVisible(bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
        if (!visible && held != null) Refresh();
    }

    // Gambar ulang grid dan semua ikan sesuai isi IceBox. Ikan yang dipegang dilepas.
    private void Refresh()
    {
        held = null;
        titleText.text = $"{titleLabel} {iceBox.UsedSlots}/{iceBox.Capacity}";
        float fill = iceBox.Capacity > 0 ? (float)iceBox.UsedSlots / iceBox.Capacity : 0f;
        if (fillPercentText != null) fillPercentText.text = $"{Mathf.RoundToInt(fill * 100f)}%";
        if (fillBar != null) fillBar.fillAmount = fill;
        valueText.text = $"{valueLabel}: {MoneyFormat.ToRupiah(iceBox.TotalValue)}";

        if (builtGridSize != iceBox.GridSize) BuildCells();

        foreach (Image view in fishViews.Values) Destroy(view.gameObject);
        fishViews.Clear();

        foreach (CaughtFish fish in iceBox.Items)
            CreateFishView(fish).rectTransform.anchoredPosition = FishPos(fish.Cell);

        if (iceBox.Pending != null)
        {
            // Ikan baru di tengah area "ikan baru" (dihitung dalam koordinat grid).
            Vector2 center = grid.InverseTransformPoint(pendingArea.TransformPoint(pendingArea.rect.center));
            Image view = CreateFishView(iceBox.Pending);
            view.rectTransform.anchoredPosition = center + new Vector2(-view.rectTransform.sizeDelta.x, view.rectTransform.sizeDelta.y) / 2f;
        }
    }

    // Tampilkan info ikan di posisi kursor (null = sembunyikan).
    private void ShowTooltip(CaughtFish fish, Vector2 screen)
    {
        if (tooltip == null) return;
        bool show = fish != null;
        if (tooltip.gameObject.activeSelf != show) tooltip.gameObject.SetActive(show);
        if (!show) return;

        tooltip.position = screen; // Canvas Screen Space Overlay: posisi dunia = pixel layar
        if (tooltipNameText != null) tooltipNameText.text = fish.Fish.fishName;
        if (tooltipInfoText != null) tooltipInfoText.text = $"{fish.Weight:0.0} kg  {MoneyFormat.ToRupiah(fish.Price)}";
    }

    private void BuildCells()
    {
        foreach (GameObject cell in cellViews) Destroy(cell);
        cellViews.Clear();

        builtGridSize = iceBox.GridSize;
        grid.sizeDelta = new Vector2(builtGridSize.x, builtGridSize.y) * cellSize;
        CenterGrid();

        for (int y = 0; y < builtGridSize.y; y++)
        {
            for (int x = 0; x < builtGridSize.x; x++)
            {
                Image cell = CreateRect("Cell", grid, new Vector2(cellSize - 6f, cellSize - 6f));
                cell.rectTransform.anchoredPosition = CellPos(new Vector2Int(x, y)) + new Vector2(3f, -3f);
                cell.color = cellColor;
                cell.raycastTarget = false;
                cellViews.Add(cell.gameObject);
            }
        }
    }

    // Taruh grid di tengah area 'centerIn' (grid membesar saat upgrade, jadi posisinya dihitung ulang).
    private void CenterGrid()
    {
        if (centerIn == null) return;
        RectTransform parent = (RectTransform)grid.parent;
        Vector3 center = parent.InverseTransformPoint(centerIn.TransformPoint(centerIn.rect.center));
        // Pivot grid kiri-atas: geser setengah ukuran ke kiri dan ke atas dari titik tengah.
        Vector2 half = grid.sizeDelta / 2f;
        grid.localPosition = new Vector3(center.x - half.x, center.y + half.y, grid.localPosition.z);
    }

    private Image CreateFishView(CaughtFish fish)
    {
        Image view = CreateRect(fish.Fish.fishName, grid, ViewSize(fish.Size));
        view.color = FishColor(fish);
        view.raycastTarget = false;

        if (fish.Fish.sprite != null)
        {
            // Gambar ikan dari artist, diputar ikut ikan.
            Image icon = CreateRect("Icon", view.transform, ViewSize(fish.GetSize(false)));
            icon.sprite = fish.Fish.sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, fish.Rotated ? 90f : 0f);
        }
        else
        {
            // Belum ada gambar: tampilkan nama ikan.
            var labelGo = new GameObject("Name", typeof(RectTransform));
            labelGo.layer = gameObject.layer;
            var rt = (RectTransform)labelGo.transform;
            rt.SetParent(view.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var label = labelGo.AddComponent<Text>();
            label.font = titleText.font;
            label.text = fish.Fish.fishName;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.2f, 0.12f, 0.08f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = 24;
            label.raycastTarget = false;
        }

        fishViews[fish] = view;
        return view;
    }

    // Kotak UI kosong dengan anchor dan pivot kiri-atas.
    private Image CreateRect(string objectName, Transform parent, Vector2 size)
    {
        var go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = size;
        return go.AddComponent<Image>();
    }

    private Vector2 CellPos(Vector2Int cell) => new Vector2(cell.x * cellSize, -cell.y * cellSize);

    // Posisi gambar ikan di kotak ini (sedikit masuk supaya ada jarak antar ikan).
    private Vector2 FishPos(Vector2Int cell) => CellPos(cell) + new Vector2(4f, -4f);

    private Vector2 ViewSize(Vector2Int size) => new Vector2(size.x * cellSize - 8f, size.y * cellSize - 8f);

    private Color FishColor(CaughtFish fish)
    {
        int index = fish.Fish.isJunk ? 0 : Mathf.Clamp(fish.Fish.tier, 1, tierColors.Length - 1);
        return tierColors[index];
    }
}

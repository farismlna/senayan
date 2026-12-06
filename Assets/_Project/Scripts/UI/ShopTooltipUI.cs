using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Kotak informasi kecil (tooltip) saat kursor diarahkan (hover) ke baris upgrade / item di Toko Dermaga.
// Dibangun otomatis di dalam Canvas (ringan & aman untuk WebGL), mengikuti kursor tanpa pernah keluar layar.
public class ShopTooltipUI : MonoBehaviour
{
    private static ShopTooltipUI instance;

    private RectTransform canvasRect;
    private RectTransform cardRect;
    private CanvasGroup group;
    private Text titleText;
    private Text bodyText;
    private Object currentOwner;

    private static readonly Color ColNavy   = new Color(0.141f, 0.196f, 0.282f, 0.96f); // #243248
    private static readonly Color ColBrown  = new Color(0.231f, 0.169f, 0.137f, 1f);    // #3B2B23
    private static readonly Color ColYellow = new Color(0.965f, 0.788f, 0.431f, 1f);    // #F6C96E
    private static readonly Color ColCream  = new Color(0.965f, 0.937f, 0.886f, 1f);    // #F6EFE2

    public static void Show(Object owner, Transform anchorInCanvas, Font sampleFont, string title, string description)
    {
        EnsureInstance(anchorInCanvas, sampleFont);
        if (instance == null) return;
        instance.Display(owner, title, description);
    }

    public static void Hide(Object owner)
    {
        if (instance == null) return;
        if (owner == null || instance.currentOwner == owner)
            instance.Clear();
    }

    private static void EnsureInstance(Transform anchorInCanvas, Font sampleFont)
    {
        if (instance != null) return;
        Canvas canvas = anchorInCanvas != null ? anchorInCanvas.GetComponentInParent<Canvas>() : FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("ShopHoverTooltip", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(ShopTooltipUI));
        go.transform.SetParent(canvas.transform, false);

        // Tempatkan tepat di atas DockPanel agar tidak tertutup panel toko, tapi tetap di bawah Pause/Settings
        Transform dockPanel = canvas.transform.Find("DockPanel");
        if (dockPanel != null)
            go.transform.SetSiblingIndex(Mathf.Min(canvas.transform.childCount - 1, dockPanel.GetSiblingIndex() + 1));

        ShopTooltipUI ui = go.GetComponent<ShopTooltipUI>();
        ui.canvasRect = (RectTransform)canvas.transform;
        ui.cardRect = (RectTransform)go.transform;
        ui.cardRect.anchorMin = ui.cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        ui.cardRect.pivot = new Vector2(0f, 1f);
        ui.cardRect.sizeDelta = new Vector2(395f, 154f);

        Image bg = go.GetComponent<Image>();
        bg.color = ColNavy;
        bg.raycastTarget = false;

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = ColYellow;
        outline.effectDistance = new Vector2(3f, -3f);

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(ColBrown.r, ColBrown.g, ColBrown.b, 0.85f);
        shadow.effectDistance = new Vector2(5f, -5f);

        ui.group = go.GetComponent<CanvasGroup>();
        ui.group.alpha = 0f;
        ui.group.interactable = false;
        ui.group.blocksRaycasts = false;

        // Judul (kuning emas)
        GameObject tGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
        tGo.transform.SetParent(go.transform, false);
        RectTransform tRt = (RectTransform)tGo.transform;
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -12f);
        tRt.sizeDelta = new Vector2(-28f, 30f);
        ui.titleText = tGo.GetComponent<Text>();
        if (sampleFont != null) ui.titleText.font = sampleFont;
        ui.titleText.fontSize = 20;
        ui.titleText.fontStyle = FontStyle.Bold;
        ui.titleText.color = ColYellow;
        ui.titleText.alignment = TextAnchor.MiddleLeft;
        ui.titleText.raycastTarget = false;

        // Deskripsi (krem terang)
        GameObject bGo = new GameObject("Body", typeof(RectTransform), typeof(Text));
        bGo.transform.SetParent(go.transform, false);
        RectTransform bRt = (RectTransform)bGo.transform;
        bRt.anchorMin = Vector2.zero;
        bRt.anchorMax = Vector2.one;
        bRt.offsetMin = new Vector2(14f, 12f);
        bRt.offsetMax = new Vector2(-14f, -44f);
        ui.bodyText = bGo.GetComponent<Text>();
        if (sampleFont != null) ui.bodyText.font = sampleFont;
        ui.bodyText.fontSize = 18;
        ui.bodyText.lineSpacing = 1.12f;
        ui.bodyText.color = ColCream;
        ui.bodyText.alignment = TextAnchor.UpperLeft;
        ui.bodyText.raycastTarget = false;

        instance = ui;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Display(Object owner, string title, string description)
    {
        currentOwner = owner;
        titleText.text = title;
        bodyText.text = description;
        group.alpha = 1f;
        FollowCursor();
    }

    private void Clear()
    {
        currentOwner = null;
        if (group != null) group.alpha = 0f;
    }

    private void Update()
    {
        if (currentOwner == null || group.alpha < 0.01f) return;
        // Jika pemiliknya nonaktif / sudah meninggalkan Dermaga, langsung sembunyikan!
        if (currentOwner is Component comp && (comp == null || !comp.gameObject.activeInHierarchy))
        {
            Clear();
            return;
        }
        FollowCursor();
    }

    private void FollowCursor()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || canvasRect == null) return;

        Vector2 screen = mouse.position.ReadValue();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);

        // Geser sedikit dari kursor agar tidak menutupi tombol Beli, lalu jaga agar selalu di dalam layar!
        Vector2 pos = local + new Vector2(22f, -20f);
        Rect cr = canvasRect.rect;
        Vector2 sz = cardRect.sizeDelta;

        if (pos.x + sz.x > cr.xMax - 16f) pos.x = local.x - sz.x - 22f;
        if (pos.x < cr.xMin + 16f) pos.x = cr.xMin + 16f;
        if (pos.y - sz.y < cr.yMin + 16f) pos.y = local.y + sz.y + 18f;
        if (pos.y > cr.yMax - 16f) pos.y = cr.yMax - 16f;

        cardRect.anchoredPosition = pos;
    }
}

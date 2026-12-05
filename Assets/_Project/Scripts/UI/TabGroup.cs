using UnityEngine;
using UnityEngine.UI;

// Tab sederhana: klik tombol tab -> panel tab itu tampil, panel lain disembunyikan.
// Dipakai misalnya di Toko (tab Joran / Senar / Umpan). Tanpa logika game, hanya menampilkan panel.
public class TabGroup : MonoBehaviour
{
    [System.Serializable]
    public class Tab
    {
        [Tooltip("Tombol tab")]
        public Button button;
        [Tooltip("Panel yang tampil saat tab ini dipilih")]
        public GameObject panel;
    }

    [Header("Tab (urutan = urutan di Inspector)")]
    [SerializeField] private Tab[] tabs;
    [Tooltip("Tab yang terbuka pertama kali (0 = tab pertama)")]
    [SerializeField] private int startTab = 0;

    [Header("Warna Tombol Tab")]
    [SerializeField] private Color selectedColor = new Color(0.91f, 0.455f, 0.231f);   // oranye
    [SerializeField] private Color normalColor = new Color(0.918f, 0.871f, 0.788f);    // cream

    public int Current { get; private set; }

    private void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i; // salinan untuk lambda
            tabs[i].button.onClick.AddListener(() => Select(index));
        }
    }

    private void Start()
    {
        Select(startTab);
    }

    public void Select(int index)
    {
        Current = Mathf.Clamp(index, 0, tabs.Length - 1);
        for (int i = 0; i < tabs.Length; i++)
        {
            bool on = i == Current;
            if (tabs[i].panel != null) tabs[i].panel.SetActive(on);
            if (tabs[i].button.image != null) tabs[i].button.image.color = on ? selectedColor : normalColor;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

// Bunyi klik untuk SEMUA tombol di scene. Cukup satu komponen ini, tidak perlu diatur per tombol.
// Catatan: tombol yang dibuat lewat kode setelah game mulai tidak ikut berbunyi.
public class UiClickSound : MonoBehaviour
{
    [Tooltip("SFX_Klik")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

    private void Start()
    {
        // FindObjectsInactive.Include: tombol di panel yang masih tersembunyi juga ikut.
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Button button in buttons)
            button.onClick.AddListener(PlayClick);
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(clickSound, volume);
    }
}

using System.Runtime.InteropServices;

// Memindahkan fokus keyboard browser ke canvas game (hanya di build WebGL).
// Di Editor dan Windows tidak melakukan apa-apa.
public static class WebFocus
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void FocusGameCanvas();
#endif

    public static void FocusCanvas()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FocusGameCanvas();
#endif
    }
}

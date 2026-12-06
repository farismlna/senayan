using UnityEngine;
using UnityEngine.UI;

// Gradien warna vertex sederhana untuk Image UI (vertikal atau horizontal) tanpa perlu tekstur tambahan.
// Dipakai di Menu Utama untuk langit senja dan scrim gelap halus di sisi kiri (tanpa garis potong tajam).
[RequireComponent(typeof(Graphic))]
public class UiGradient : BaseMeshEffect
{
    public enum Direction { Vertical, Horizontal }

    [SerializeField] private Direction direction = Direction.Vertical;
    [SerializeField] private Color startColor = Color.white;
    [SerializeField] private Color endColor = Color.black;

    public void Configure(Direction dir, Color start, Color end)
    {
        direction = dir;
        startColor = start;
        endColor = end;
        if (graphic != null) graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0) return;

        UIVertex v = new UIVertex();
        float min = float.MaxValue;
        float max = float.MinValue;

        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            float axis = direction == Direction.Vertical ? v.position.y : v.position.x;
            if (axis < min) min = axis;
            if (axis > max) max = axis;
        }

        float span = Mathf.Max(0.0001f, max - min);
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            float axis = direction == Direction.Vertical ? v.position.y : v.position.x;
            // Vertical: startColor = atas, endColor = bawah. Horizontal: startColor = kiri, endColor = kanan.
            float t = direction == Direction.Vertical ? 1f - ((axis - min) / span) : (axis - min) / span;
            v.color = Color.Lerp(startColor, endColor, Mathf.Clamp01(t));
            vh.SetUIVertex(v, i);
        }
    }
}

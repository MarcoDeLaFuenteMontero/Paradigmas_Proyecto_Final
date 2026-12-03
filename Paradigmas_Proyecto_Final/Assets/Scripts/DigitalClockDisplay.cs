using UnityEngine;
using UnityEngine.UI;

// Crisp seven-segment digits drawn as UI geometry, so no font download is needed.
[RequireComponent(typeof(CanvasRenderer))]
public class DigitalClockDisplay : MaskableGraphic
{
    private Text source;
    private string shown;
    private static readonly int[] Masks = { 0x3f, 0x06, 0x5b, 0x4f, 0x66, 0x6d, 0x7d, 0x07, 0x7f, 0x6f };

    public void Initialize(Text text)
    {
        source = text;
        source.enabled = false;
        raycastTarget = false;
        color = new Color(.94f, 1f, .94f, 1);
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (source != null && shown != source.text)
        {
            shown = source.text;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        string value = source != null ? source.text : "05:00";
        float units = 0;
        foreach (char c in value) units += c == ':' ? 12 : 36;
        Rect r = rectTransform.rect;
        float scale = Mathf.Min((r.width - 14) / units, (r.height - 16) / 52);
        Vector2 origin = new Vector2(r.center.x - units * scale / 2, r.center.y - 26 * scale);
        float x = 0;
        foreach (char c in value)
        {
            if (c == ':')
            {
                Segment(vh, origin, scale, x + 6, 16, 5, 5, false, true);
                Segment(vh, origin, scale, x + 6, 36, 5, 5, false, true);
                x += 12;
                continue;
            }
            if (c >= '0' && c <= '9')
            {
                int mask = Masks[c - '0'];
                Segment(vh, origin, scale, x + 16, 49, 23, 5, true, (mask & 1) != 0);
                Segment(vh, origin, scale, x + 29, 37, 5, 20, false, (mask & 2) != 0);
                Segment(vh, origin, scale, x + 29, 14, 5, 20, false, (mask & 4) != 0);
                Segment(vh, origin, scale, x + 16, 2, 23, 5, true, (mask & 8) != 0);
                Segment(vh, origin, scale, x + 3, 14, 5, 20, false, (mask & 16) != 0);
                Segment(vh, origin, scale, x + 3, 37, 5, 20, false, (mask & 32) != 0);
                Segment(vh, origin, scale, x + 16, 25.5f, 23, 5, true, (mask & 64) != 0);
            }
            x += 36;
        }
    }

    private void Segment(VertexHelper vh, Vector2 origin, float scale, float x, float y, float w, float h, bool horizontal, bool lit)
    {
        Color tint = lit ? color : new Color(color.r, color.g, color.b, .045f);
        float cut = Mathf.Min(w, h) * .48f;
        Vector2[] points = horizontal
            ? new[] { new Vector2(-w/2,0), new Vector2(-w/2+cut,h/2), new Vector2(w/2-cut,h/2), new Vector2(w/2,0), new Vector2(w/2-cut,-h/2), new Vector2(-w/2+cut,-h/2) }
            : new[] { new Vector2(0,h/2), new Vector2(w/2,h/2-cut), new Vector2(w/2,-h/2+cut), new Vector2(0,-h/2), new Vector2(-w/2,-h/2+cut), new Vector2(-w/2,h/2-cut) };
        int start = vh.currentVertCount;
        foreach (Vector2 point in points) vh.AddVert(origin + (new Vector2(x,y) + point) * scale, tint, Vector2.zero);
        for (int i = 1; i < points.Length - 1; i++) vh.AddTriangle(start, start+i, start+i+1);
    }
}

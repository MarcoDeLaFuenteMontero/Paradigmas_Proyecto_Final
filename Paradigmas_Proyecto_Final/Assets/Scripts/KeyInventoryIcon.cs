using UnityEngine;
using UnityEngine.UI;

// Vector UI icon: no extra camera, render texture or downloaded image.
[RequireComponent(typeof(CanvasRenderer))]
public class KeyInventoryIcon : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Vector2 centre = new Vector2(-14,14);
        float scale = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) / 64f;
        const int count = 32;
        for (int i=0;i<count;i++)
        {
            float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;
            Quad(vh,(centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*12)*scale,
                (centre+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*12)*scale,
                (centre+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*6)*scale,
                (centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*6)*scale);
        }
        Vector2 start=new Vector2(-7,7),end=new Vector2(22,-22);
        Bar(vh,start*scale,end*scale,6*scale);
        Bar(vh,new Vector2(12,-12)*scale,new Vector2(5,-19)*scale,6*scale);
        Bar(vh,new Vector2(20,-20)*scale,new Vector2(13,-27)*scale,6*scale);
    }
    private void Bar(VertexHelper vh,Vector2 a,Vector2 b,float width)
    {
        Vector2 normal=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;
        Quad(vh,a+normal,b+normal,b-normal,a-normal);
    }
    private void Quad(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
    {
        int n=vh.currentVertCount;vh.AddVert(a,color,Vector2.zero);vh.AddVert(b,color,Vector2.zero);
        vh.AddVert(c,color,Vector2.zero);vh.AddVert(d,color,Vector2.zero);
        vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
    }
}

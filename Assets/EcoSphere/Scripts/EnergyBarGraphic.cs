using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Vertex data lets all bars share one material while keeping their own tint and state.
    [ExecuteAlways]
    [AddComponentMenu("EcoSphere/Energy Bar")]
    public sealed class EnergyBarGraphic : MaskableGraphic
    {
        [SerializeField] bool leading, selfCombination;
        [SerializeField, Range(0,1)] float phase;
        public bool Leading { get => leading; set { if(leading==value)return;leading=value; SetVerticesDirty(); } }
        public bool SelfCombination { get => selfCombination; set { if(selfCombination==value)return;selfCombination=value; SetVerticesDirty(); } }
        public float Phase { get => phase; set { if(phase==value)return;phase=value; SetVerticesDirty(); } }
        // Optional multicolor tint across the bar (an element such as Rainbow); null uses the plain color.
        Gradient gradient;
        public Gradient Gradient { get => gradient; set { gradient=value; SetVerticesDirty(); } }
        const int GradientSegments=12;
        // Negative means gameplay time. A fixed value supports deterministic previews.
        float previewTime=-1;
        public float PreviewTime { get=>previewTime; set {if(previewTime==value)return;previewTime=value;SetVerticesDirty();} }
        protected override void OnEnable()
        {
            base.OnEnable();
            ConfigureCanvas();
            raycastTarget=false;
        }
        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            ConfigureCanvas();
        }
        protected override void OnTransformParentChanged()
        {
            base.OnTransformParentChanged(); ConfigureCanvas();
        }
        void ConfigureCanvas()
        {
            var owner=GetComponentInParent<Canvas>();
            if (owner) owner.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            ConfigureCanvas();
            vh.Clear();
            Rect rect=rectTransform.rect;
            if (rect.width<=0 || rect.height<=0) return;
            const float padding=12;
            // One quad, or a strip of columns when the bar carries a gradient (each column edge takes the gradient's color).
            int columns=gradient!=null ? GradientSegments : 1;
            for (int c=0;c<=columns;c++)
            {
                float s=(float)c/columns;
                float x=Mathf.Lerp(rect.xMin-padding,rect.xMax+padding,s),u=Mathf.Lerp(-padding/rect.width,1+padding/rect.width,s);
                Color tint=gradient!=null ? gradient.Evaluate(Mathf.Clamp01(u)) : color;tint.a*=gradient!=null ? color.a : 1;
                for (int row=0;row<2;row++)
                {
                    bool top=row==1;
                    var vertex=UIVertex.simpleVert;
                    vertex.position=new Vector3(x,top ? rect.yMax+padding : rect.yMin-padding);
                    vertex.uv0=new Vector2(u,top ? 1+padding/rect.height : -padding/rect.height);
                    vertex.uv1=new Vector4(rect.width,rect.height,PreviewTime,phase);
                    vertex.uv2=new Vector4(leading ? 1 : 0,leading && selfCombination ? 1 : 0,0,0);
                    vertex.color=tint; vh.AddVert(vertex);
                }
            }
            for (int c=0;c<columns;c++){int a=c*2;vh.AddTriangle(a,a+1,a+3);vh.AddTriangle(a+3,a+2,a);}
        }
    }
}

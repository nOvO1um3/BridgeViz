using UnityEngine;

namespace BridgeViz
{
    /// <summary>
    /// 三维展厅中可点击展项（省域数据柱 / 桥型模型）的标记组件。
    /// </summary>
    public class ExhibitHotspot : MonoBehaviour
    {
        public string kind;          // "province" | "typology"
        public string id;            // 省域名或桥型名称
        public int index;            // 桥型索引
        public Renderer[] highlightRenderers;
        public Color baseColor = Color.white;

        public void ApplyState(bool selected, bool hover)
        {
            Color baseCol = selected ? Color.Lerp(baseColor, Color.white, 0.22f)
                           : hover ? Color.Lerp(baseColor, Color.white, 0.10f)
                           : baseColor;
            Color emission = selected ? UiKit.Gold * 0.70f
                           : hover ? UiKit.Gold * 0.20f
                           : Color.black;
            if (highlightRenderers == null) return;
            foreach (var r in highlightRenderers)
            {
                if (r == null) continue;
                var m = r.material;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission);
                }
            }
        }
    }
}
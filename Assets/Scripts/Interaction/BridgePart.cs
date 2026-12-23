using System.Collections.Generic;
using UnityEngine;

namespace BridgeViz
{
    public class BridgePart : MonoBehaviour
    {
        public string partId;
        public string displayName;
        public string materialName;
        public string functionText;
        [TextArea(3, 8)] public string description;
        public Vector3 explodeOffset;
        public Color baseColor = Color.white;
        // 高精度模型每个部件下包含多个不同颜色的材质组，高亮时保留原始材质颜色。
        public bool preserveMaterialColors;
    }

    public class ExplodeController : MonoBehaviour
    {
        public List<BridgePart> parts = new List<BridgePart>();
        public float speed = 2.8f;

        private readonly Dictionary<BridgePart, Vector3> basePositions = new Dictionary<BridgePart, Vector3>();
        private float factor;
        private bool targetExploded;
        private bool initialized;

        public bool IsExploded => targetExploded;

        public void Init(List<BridgePart> list)
        {
            parts = list;
            basePositions.Clear();
            foreach (var p in parts)
            {
                if (p != null) basePositions[p] = p.transform.localPosition;
            }
            initialized = true;
        }

        private void Awake()
        {
            if (!initialized) Init(parts);
        }

        public void Toggle() => SetExploded(!targetExploded);

        public void SetExploded(bool value)
        {
            if (!initialized) Init(parts);
            targetExploded = value;
        }

        public void ResetAll() => SetExploded(false);

        public void SnapTo(bool exploded)
        {
            if (!initialized) Init(parts);
            targetExploded = exploded;
            factor = exploded ? 1f : 0f;
            Apply();
        }

        private void Update()
        {
            if (!initialized) return;
            float target = targetExploded ? 1f : 0f;
            if (!Mathf.Approximately(factor, target))
            {
                factor = Mathf.MoveTowards(factor, target, Time.deltaTime * speed);
                Apply();
            }
        }

        private void Apply()
        {
            float eased = Mathf.SmoothStep(0f, 1f, factor);
            foreach (var p in parts)
            {
                if (p == null || !basePositions.ContainsKey(p)) continue;
                p.transform.localPosition = basePositions[p] + p.explodeOffset * eased;
            }
        }
    }
}
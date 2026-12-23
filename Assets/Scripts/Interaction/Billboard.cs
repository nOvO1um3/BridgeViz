using UnityEngine;

namespace BridgeViz
{
    /// <summary>
    /// 让世界空间中的展签 / 悬浮面板始终朝向主相机；可选轻微上下浮动。
    /// </summary>
    public class Billboard : MonoBehaviour
    {
        public Camera cam;
        public float bobAmplitude = 0f;
        public float bobSpeed = 1f;
        public float bobPhase = 0f;

        private Vector3 basePos;
        private bool cached;

        private void OnEnable()
        {
            if (!cached)
            {
                basePos = transform.localPosition;
                cached = true;
            }
        }

        private void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            transform.rotation = cam.transform.rotation;
            if (bobAmplitude > 0f)
            {
                if (!cached)
                {
                    basePos = transform.localPosition;
                    cached = true;
                }
                var p = basePos;
                p.y += Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobAmplitude;
                transform.localPosition = p;
            }
        }
    }
}
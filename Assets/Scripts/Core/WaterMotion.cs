using UnityEngine;

namespace BridgeViz
{
    /// <summary>
    /// 山水首页水景动画：让乌篷船随波轻微起伏、漂移，并让水面浮纹沿溪流方向循环流动。
    /// 水面本体由 BridgeViz/Water 着色器负责动态波纹与流光，这里只驱动可见的漂浮物。
    /// </summary>
    public class WaterMotion : MonoBehaviour
    {
        public Transform boat;
        public Transform[] ripples;
        public Vector3[] rippleBasePos;
        public float[] rippleSpeeds;
        public float[] ripplePhases;

        private Vector3 boatBasePos;
        private Quaternion boatBaseRot;
        private bool boatCached;
        private bool rippleCached;
        private float t;

        private void Cache()
        {
            if (boat != null && !boatCached)
            {
                boatBasePos = boat.localPosition;
                boatBaseRot = boat.localRotation;
                boatCached = true;
            }
            if (ripples != null && !rippleCached)
            {
                int n = ripples.Length;
                if (rippleBasePos == null || rippleBasePos.Length != n)
                {
                    rippleBasePos = new Vector3[n];
                    rippleSpeeds = new float[n];
                    ripplePhases = new float[n];
                    for (int i = 0; i < n; i++)
                    {
                        rippleBasePos[i] = ripples[i] != null ? ripples[i].localPosition : Vector3.zero;
                        rippleSpeeds[i] = 0.34f + (i % 5) * 0.075f;
                        ripplePhases[i] = i * 2.17f;
                    }
                }
                rippleCached = true;
            }
        }

        private void OnEnable()
        {
            t = 0f;
        }

        private void Update()
        {
            Cache();
            t += Time.deltaTime;

            if (boat != null)
            {
                // 船身顺着溪流轻微前后摆动，同时有细小上下浮沉与侧倾
                Vector3 drift = new Vector3(
                    Mathf.Sin(t * 0.36f) * 0.16f + Mathf.Sin(t * 0.91f + 0.7f) * 0.035f,
                    Mathf.Sin(t * 1.35f) * 0.018f + Mathf.Sin(t * 0.67f) * 0.008f,
                    Mathf.Sin(t * 0.29f + 1.2f) * 0.11f);
                boat.localPosition = boatBasePos + drift;
                boat.localRotation = boatBaseRot * Quaternion.Euler(
                    Mathf.Sin(t * 1.15f + 0.3f) * 1.7f,
                    Mathf.Sin(t * 0.42f) * 3.2f,
                    Mathf.Sin(t * 1.6f + 0.9f) * 1.3f);
            }

            if (ripples != null)
            {
                for (int i = 0; i < ripples.Length; i++)
                {
                    var r = ripples[i];
                    if (r == null) continue;
                    Vector3 b = rippleBasePos[i];
                    float speed = rippleSpeeds[i];
                    // 从远端（-11）流到近端（+11）后循环
                    float z = -11.5f + Mathf.Repeat((b.z + 11.5f) + t * speed + ripplePhases[i], 23f);
                    float sway = Mathf.Sin(t * 0.55f + ripplePhases[i] * 0.7f) * 0.14f;
                    r.localPosition = new Vector3(b.x + sway, b.y, z);
                }
            }
        }
    }
}
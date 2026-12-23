using UnityEngine;

namespace BridgeViz
{
    /// <summary>
    /// 山水首页的轻量生态动画：几只蝴蝶在桥头花丛与草甸上方盘旋、扇翅，
    /// 让静态的花草地形也有呼吸感。
    /// </summary>
    public class AmbientLife : MonoBehaviour
    {
        private Transform[] butterflies;
        private Vector3[] basePos;
        private float[] phase;
        private float[] radius;
        private float[] speed;
        private Transform[] leftWings;
        private Transform[] rightWings;
        private float t;

        public void Init(Material[] wingMats, Material bodyMat)
        {
            // 围绕石灯、花丛与桥头草甸的活动点位 (x, y, z)
            Vector3[] spots =
            {
                new Vector3(9.6f, 1.25f, -1.2f), new Vector3(10.9f, 1.45f, 1.6f), new Vector3(8.9f, 1.15f, 3.7f),
                new Vector3(11.8f, 1.55f, 5.4f), new Vector3(9.4f, 1.20f, -5.2f), new Vector3(12.3f, 1.50f, -3.2f),
                new Vector3(-8.9f, 1.15f, -5.2f), new Vector3(-10.3f, 1.30f, -8.2f), new Vector3(-9.5f, 1.25f, 2.6f),
                new Vector3(-11.4f, 1.50f, 5.0f), new Vector3(-9.0f, 1.20f, -0.8f), new Vector3(8.2f, 1.30f, 7.6f)
            };
            int n = spots.Length;
            butterflies = new Transform[n];
            basePos = new Vector3[n];
            phase = new float[n];
            radius = new float[n];
            speed = new float[n];
            leftWings = new Transform[n];
            rightWings = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                var root = new GameObject("蝴蝶_" + i);
                root.transform.SetParent(transform, false);
                root.transform.localPosition = spots[i];
                basePos[i] = spots[i];
                phase[i] = i * 1.73f + 0.4f;
                radius[i] = 0.65f + (i % 4) * 0.28f;
                speed[i] = 0.26f + (i % 3) * 0.07f;

                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Body";
                Object.Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localScale = new Vector3(0.022f, 0.020f, 0.095f);
                body.GetComponent<Renderer>().sharedMaterial = bodyMat;

                var lw = new GameObject("WingL");
                lw.transform.SetParent(root.transform, false);
                lw.transform.localPosition = new Vector3(-0.015f, 0.01f, 0f);
                BuildWing(lw.transform, -1f, wingMats[i % wingMats.Length]);
                leftWings[i] = lw.transform;

                var rw = new GameObject("WingR");
                rw.transform.SetParent(root.transform, false);
                rw.transform.localPosition = new Vector3(0.015f, 0.01f, 0f);
                BuildWing(rw.transform, 1f, wingMats[i % wingMats.Length]);
                rightWings[i] = rw.transform;
                butterflies[i] = root.transform;
            }
        }

        private static void BuildWing(Transform parent, float side, Material mat)
        {
            // 每侧两片：前翅大、后翅小，贴合蝴蝶轮廓
            CreateWingPart(parent, new Vector3(side * 0.065f, 0f, 0.035f), new Vector3(0.125f, 0.006f, 0.105f), 18f * side, mat);
            CreateWingPart(parent, new Vector3(side * 0.052f, 0f, -0.04f), new Vector3(0.10f, 0.006f, 0.08f), -22f * side, mat);
        }

        private static void CreateWingPart(Transform parent, Vector3 pos, Vector3 scale, float yaw, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Cube);
            q.name = "WingPart";
            Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            q.transform.localScale = scale;
            q.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void Update()
        {
            if (butterflies == null) return;
            t += Time.deltaTime;
            for (int i = 0; i < butterflies.Length; i++)
            {
                var b = butterflies[i];
                if (b == null) continue;
                float ph = phase[i];
                float sp = speed[i];
                Vector3 c = basePos[i];
                // 8 字形起伏飞行，围绕花丛缓慢巡游
                float fx = c.x + Mathf.Sin(t * sp + ph) * radius[i] + Mathf.Sin(t * sp * 2.3f + ph) * 0.22f;
                float fz = c.z + Mathf.Sin(t * sp * 1.37f + ph * 1.6f) * radius[i] * 0.8f;
                float fy = c.y + Mathf.Sin(t * sp * 2.7f + ph) * 0.26f + Mathf.Sin(t * sp * 4.3f + ph * 0.5f) * 0.08f;
                Vector3 next = new Vector3(fx, fy, fz);
                Vector3 prev = b.localPosition;
                Vector3 vel = next - prev;
                b.localPosition = next;
                if (vel.sqrMagnitude > 1e-6f)
                {
                    Quaternion look = Quaternion.LookRotation(vel.normalized, Vector3.up);
                    b.localRotation = Quaternion.Slerp(b.localRotation, look, Time.deltaTime * 6f);
                }
                float flap = Mathf.Sin(t * 15f + ph * 3f) * 38f + 12f;
                leftWings[i].localRotation = Quaternion.Euler(0f, 0f, flap);
                rightWings[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
            }
        }
    }
}
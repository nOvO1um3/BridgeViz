using UnityEngine;
using UnityEngine.EventSystems;

namespace BridgeViz
{
    public class CameraOrbit : MonoBehaviour
    {
        public Vector3 target = new Vector3(0f, 2.3f, 0f);
        public float distance = 16f;
        public float yaw = 25f;
        public float pitch = 12f;
        public float autoRotateSpeed = 3.5f;
        public bool autoRotate = true;
        public bool allowUserControl = true;
        public float minDistance = 6f;
        public float maxDistance = 24f;

        private Vector3 targetTarget;
        private float distanceTarget;
        private float yawTarget;
        private float pitchTarget;
        private bool autoTarget;

        public void SetView(Vector3 t, float d, float y, float p, bool auto)
        {
            targetTarget = t;
            distanceTarget = Mathf.Clamp(d, minDistance, maxDistance);
            yawTarget = y;
            pitchTarget = Mathf.Clamp(p, -10f, 65f);
            autoTarget = auto;
        }

        public void SetAuto(bool auto)
        {
            autoTarget = auto;
        }

        public void Snap()
        {
            target = targetTarget;
            distance = distanceTarget;
            yaw = yawTarget;
            pitch = pitchTarget;
            autoRotate = autoTarget;
            ApplyTransform();
        }

        private void Awake()
        {
            targetTarget = target;
            distanceTarget = distance;
            yawTarget = yaw;
            pitchTarget = pitch;
            autoTarget = autoRotate;
        }

        private void Update()
        {
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (allowUserControl && !overUI)
            {
                if (Input.GetMouseButton(1))
                {
                    yawTarget += Input.GetAxis("Mouse X") * 4.5f;
                    pitchTarget -= Input.GetAxis("Mouse Y") * 3.5f;
                    pitchTarget = Mathf.Clamp(pitchTarget, -5f, 60f);
                }
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    distanceTarget = Mathf.Clamp(distanceTarget - scroll * 8f, minDistance, maxDistance);
                }
            }

            if (autoTarget)
            {
                yawTarget += autoRotateSpeed * Time.deltaTime;
            }

            float k = 1f - Mathf.Exp(-5.5f * Time.deltaTime);
            target = Vector3.Lerp(target, targetTarget, k);
            distance = Mathf.Lerp(distance, distanceTarget, k);
            yaw = Mathf.LerpAngle(yaw, yawTarget, k);
            pitch = Mathf.Lerp(pitch, pitchTarget, k);
            autoRotate = autoTarget;
            ApplyTransform();
        }

        private void ApplyTransform()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = target + rot * new Vector3(0f, 0f, -distance);
            transform.rotation = Quaternion.LookRotation(target - transform.position, Vector3.up);
        }
    }
}
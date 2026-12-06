using UnityEngine;
using Gamitech.Player;

namespace Gamitech.CameraSystem
{
    /// <summary>
    /// Mengikuti Player secara horizontal & vertikal, tetapi otomatis berhenti saat tepi
    /// layar kamera menyentuh batas kiri/kanan (dan atas/bawah) map, lalu mengikuti lagi
    /// ketika Player kembali ke jarak normal.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BoundedCameraFollow2D : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new Vector2(0f, 0.5f);
        [SerializeField] private float smoothTime = 0.08f;

        [Header("Batas Map Kiri & Kanan (Tepi Layar Kamera)")]
        [SerializeField] private bool useHorizontalBounds = true;
        [SerializeField] private float mapMinX = -9f;
        [SerializeField] private float mapMaxX = 133f;

        [Header("Batas Map Bawah & Atas (Opsional)")]
        [SerializeField] private bool useVerticalBounds = true;
        [SerializeField] private float mapMinY = -14.5f;
        [SerializeField] private float mapMaxY = 18f;

        [Header("Auto Sesuai Batas Ground")]
        [SerializeField] private bool autoBoundsFromGround = false;
        [SerializeField] private Collider2D groundBoundsCollider;
        [SerializeField] private float pitFallExtraMinY = 5.5f;
        [SerializeField] private float topExtraMaxY = 6f;

        private Camera cam;
        private Vector3 velocity;

        public bool UseHorizontalBounds => useHorizontalBounds;
        public float MapMinX => mapMinX;
        public float MapMaxX => mapMaxX;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            SyncBoundsFromGround();
        }

        private void Start()
        {
            SyncBoundsFromGround();
            FindTargetIfMissing();
            SnapToTarget();
        }

        private void OnValidate()
        {
            SyncBoundsFromGround();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                FindTargetIfMissing();
                if (target == null) return;
            }

            Vector3 desired = GetClampedCameraPosition(target.position);
            transform.position = smoothTime <= 0f
                ? desired
                : Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            velocity = Vector3.zero;
            transform.position = GetClampedCameraPosition(target.position);
        }

        private void FindTargetIfMissing()
        {
            if (target != null) return;

            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                target = playerObj.transform;
            }
        }

        private Vector3 GetClampedCameraPosition(Vector3 targetPos)
        {
            float targetX = targetPos.x + offset.x;
            float targetY = targetPos.y + offset.y;

            if (cam != null && cam.orthographic)
            {
                float halfHeight = cam.orthographicSize;
                float halfWidth = halfHeight * cam.aspect;

                if (useHorizontalBounds)
                {
                    float minCamX = mapMinX + halfWidth;
                    float maxCamX = mapMaxX - halfWidth;
                    targetX = minCamX > maxCamX
                        ? (mapMinX + mapMaxX) * 0.5f
                        : Mathf.Clamp(targetX, minCamX, maxCamX);
                }

                if (useVerticalBounds)
                {
                    float minCamY = mapMinY + halfHeight;
                    float maxCamY = mapMaxY - halfHeight;
                    targetY = minCamY > maxCamY
                        ? (mapMinY + mapMaxY) * 0.5f
                        : Mathf.Clamp(targetY, minCamY, maxCamY);
                }
            }

            return new Vector3(targetX, targetY, transform.position.z);
        }

        public void SyncBoundsFromGround()
        {
            if (!autoBoundsFromGround) return;

            if (groundBoundsCollider == null)
            {
                GameObject groundObj = GameObject.Find("Ground");
                if (groundObj != null)
                {
                    groundBoundsCollider = groundObj.GetComponent<Collider2D>();
                }
            }

            if (groundBoundsCollider == null) return;

            Bounds b = groundBoundsCollider.bounds;
            if (b.size.x <= 0.01f || b.size.y <= 0.01f) return;

            mapMinX = b.min.x;
            mapMaxX = b.max.x;
            mapMinY = b.min.y - Mathf.Max(0f, pitFallExtraMinY);
            mapMaxY = b.max.y + Mathf.Max(0f, topExtraMaxY);
        }

        private void OnDrawGizmosSelected()
        {
            SyncBoundsFromGround();
            if (!useHorizontalBounds && !useVerticalBounds) return;

            Gizmos.color = new Color(0.15f, 0.7f, 1f, 0.9f);
            float left = useHorizontalBounds ? mapMinX : transform.position.x - 20f;
            float right = useHorizontalBounds ? mapMaxX : transform.position.x + 20f;
            float bottom = useVerticalBounds ? mapMinY : transform.position.y - 10f;
            float top = useVerticalBounds ? mapMaxY : transform.position.y + 10f;

            Vector3 center = new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, 0f);
            Vector3 size = new Vector3(Mathf.Abs(right - left), Mathf.Abs(top - bottom), 0f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}

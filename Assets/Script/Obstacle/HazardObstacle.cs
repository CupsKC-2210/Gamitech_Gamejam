using UnityEngine;
using Gamitech.Player;

namespace Gamitech.Obstacle
{
    /// <summary>
    /// Dipasang pada Obstacle 1 (Duri) dan Obstacle 2 (Api/Lava).
    /// Mendukung Collider biasa maupun TilemapCollider2D (Trigger maupun Solid Collision).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HazardObstacle : MonoBehaviour
    {
        public enum HazardType
        {
            Spikes,
            FireLava
        }

        [Header("Obstacle Settings")]
        [SerializeField] private HazardType hazardType = HazardType.Spikes;
        [SerializeField] private int damage = 1;
        [SerializeField] private bool instantKill = false;

        [Header("Knockback Override (-1 = pakai default dari PlayerArmor)")]
        [SerializeField] private float knockbackForceX = 5.5f;
        [SerializeField] private float knockbackForceY = 6.5f;

        private Collider2D hazardCollider;

        public HazardType Type => hazardType;

        private void Awake()
        {
            hazardCollider = GetComponent<Collider2D>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDamagePlayer(other, GetClosestHitPoint(other.transform.position));
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDamagePlayer(other, GetClosestHitPoint(other.transform.position));
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Vector2 hitPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : GetClosestHitPoint(collision.transform.position);

            TryDamagePlayer(collision.collider, hitPoint);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            Vector2 hitPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : GetClosestHitPoint(collision.transform.position);

            TryDamagePlayer(collision.collider, hitPoint);
        }

        private Vector2 GetClosestHitPoint(Vector2 targetPosition)
        {
            if (hazardCollider != null)
            {
                return hazardCollider.ClosestPoint(targetPosition);
            }

            return transform.position;
        }

        private void TryDamagePlayer(Collider2D targetCollider, Vector2 hitPoint)
        {
            if (targetCollider == null || !targetCollider.CompareTag("Player")) return;

            PlayerArmor playerArmor = targetCollider.GetComponentInParent<PlayerArmor>();
            if (playerArmor == null) return;

            if (instantKill)
            {
                playerArmor.Die();
                return;
            }

            playerArmor.TakeDamage(hitPoint, damage, knockbackForceX, knockbackForceY);
        }
    }
}

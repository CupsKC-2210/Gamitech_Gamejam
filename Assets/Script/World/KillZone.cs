using UnityEngine;
using Gamitech.Player;

namespace Gamitech.World
{
    /// <summary>
    /// Batas jurang. Pasang pada object dengan BoxCollider2D (Is Trigger = true)
    /// di bawah area jurang; saat player jatuh menyentuhnya, player menghilang -> partikel -> Game Over.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class KillZone : MonoBehaviour
    {
        [SerializeField] private Color gizmoColor = new Color(1f, 0.2f, 0.2f, 0.35f);

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerArmor playerArmor = other.GetComponentInParent<PlayerArmor>();
            if (playerArmor != null)
            {
                playerArmor.Die(PlayerArmor.DeathCause.Pitfall);
            }
        }

        private void OnDrawGizmos()
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            if (box == null) return;

            Gizmos.color = gizmoColor;
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(box.offset, box.size);
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.9f);
            Gizmos.DrawWireCube(box.offset, box.size);
            Gizmos.matrix = prevMatrix;
        }
    }
}

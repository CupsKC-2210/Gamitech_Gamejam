using UnityEngine;
using Gamitech.Player;

namespace Gamitech.World
{
    /// <summary>
    /// Mengatur titik checkpoint agar player respawn di posisi ini saat mati.
    /// Pasang pada object Checkpoint (dengan Collider2D IsTrigger = true).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private bool disableAfterTriggered = false;

        private bool isActivated;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isActivated && disableAfterTriggered) return;
            if (!other.CompareTag("Player")) return;

            PlayerArmor playerArmor = other.GetComponentInParent<PlayerArmor>();
            if (playerArmor != null)
            {
                playerArmor.SetCheckpoint(transform);
                isActivated = true;
            }
        }
    }
}

using Gamitech.Player;
using UnityEngine;

namespace Gamitech.Enemy
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PatrolEnemy : MonoBehaviour
    {
        [Header("Patroli")]
        [Tooltip("Kecepatan dalam unit dunia per detik.")]
        [SerializeField, Min(0f)] private float kecepatan = 1.5f;
        [Tooltip("Jarak dalam unit dunia dari posisi awal ke ujung kiri.")]
        [SerializeField, Min(0f)] private float jarakKiri = 2f;
        [Tooltip("Jarak dalam unit dunia dari posisi awal ke ujung kanan.")]
        [SerializeField, Min(0f)] private float jarakKanan = 2f;
        [SerializeField] private bool mulaiKeKanan = true;
        [Tooltip("Lama berhenti di tiap ujung, dalam detik.")]
        [SerializeField, Min(0f)] private float jedaBalik = 0.25f;

        [Header("Injakan")]
        [Tooltip("Kecepatan vertikal player setelah menginjak kepala enemy.")]
        [SerializeField, Min(0f)] private float pantulan = 7f;

        private Rigidbody2D body;
        private Vector2 origin;
        private bool movingRight;
        private float waitRemaining;
        private bool defeated;
        private PlayerArmor stompingPlayer;

        private void Respawn()
        {
            stompingPlayer.onPlayerDied.RemoveListener(Respawn);
            stompingPlayer = null;
            transform.position = new Vector3(origin.x, origin.y, transform.position.z);
            movingRight = mulaiKeKanan;
            waitRemaining = 0f;
            defeated = false;
            body.simulated = true;
            gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (stompingPlayer != null)
                stompingPlayer.onPlayerDied.RemoveListener(Respawn);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            origin = body.position;
            movingRight = mulaiKeKanan;
        }

        private void FixedUpdate()
        {
            if (waitRemaining > 0f)
            {
                waitRemaining -= Time.fixedDeltaTime;
                return;
            }

            Vector2 position = body.position;
            float targetX = movingRight ? origin.x + jarakKanan : origin.x - jarakKiri;
            position.x = Mathf.MoveTowards(position.x, targetX, kecepatan * Time.fixedDeltaTime);
            body.MovePosition(position);

            if (position.x == targetX)
            {
                movingRight = !movingRight;
                waitRemaining = jedaBalik;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandlePlayerContact(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandlePlayerContact(collision);
        }

        private void HandlePlayerContact(Collision2D collision)
        {
            if (defeated || collision.rigidbody == null ||
                !collision.rigidbody.TryGetComponent<PlayerArmor>(out var armor)) return;

            // Dari sisi enemy, normal kontak mengarah ke bawah saat kaki mendarat di kepala.
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > -0.7f) continue;

                defeated = true;
                body.simulated = false;
                armor.GetComponent<PlayerMovement>().Bounce(pantulan);
                stompingPlayer = armor;
                stompingPlayer.onPlayerDied.AddListener(Respawn);
                gameObject.SetActive(false);
                return;
            }

            armor.TakeDamage(body.position, 1);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = Application.isPlaying && body != null ? (Vector3)origin : transform.position;
            Vector3 left = center + Vector3.left * jarakKiri;
            Vector3 right = center + Vector3.right * jarakKanan;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(left, right);
            Gizmos.DrawWireSphere(left, 0.1f);
            Gizmos.DrawWireSphere(right, 0.1f);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.Events;
using Gamitech.Player;

namespace Gamitech.World
{
    [RequireComponent(typeof(Collider2D))]
    public class LevelGoal : MonoBehaviour
    {
        [Header("Audio SFX")]
        [SerializeField] private AudioClip winSfx;
        [SerializeField, Range(0f, 1f)] private float winSfxVolume = 0.9f;

        [Header("Events")]
        public UnityEvent onGoalReached;

        public event Action<int, int> GoalReached;

        private bool triggered;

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
            if (triggered || other == null || !other.CompareTag("Player")) return;

            PlayerArmor playerArmor = other.GetComponentInParent<PlayerArmor>();
            if (playerArmor == null || playerArmor.IsDead) return;

            triggered = true;
            AudioChannelVolume.PlaySfx2D(winSfx, winSfxVolume);

            if (playerArmor.TryGetComponent<PlayerMovement>(out var movement))
            {
                movement.ResetMovement();
                movement.enabled = false;
            }

            if (playerArmor.TryGetComponent<Rigidbody2D>(out var rb))
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }

            GoalReached?.Invoke(playerArmor.CurrentArmor, playerArmor.MaxArmor);
            onGoalReached?.Invoke();
        }
    }
}

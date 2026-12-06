using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Gamitech.Player;

namespace Gamitech.Obstacle
{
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

        [Header("Audio SFX Obstacle & Lava")]
        [SerializeField] private AudioClip spikesHitClip;
        [SerializeField] private AudioClip lavaHitClip;
        [SerializeField] private AudioClip lavaAmbientClip;
        [SerializeField, Range(0f, 1f)] private float hitSfxVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float lavaAmbientVolume = 0.35f;
        [SerializeField, Min(1f)] private float lavaAmbientRange = 7.5f;

        private Collider2D hazardCollider;
        private Tilemap hazardTilemap;
        private Transform playerTransform;
        private AudioSource lavaAmbientSource;
        private readonly List<Vector3> lavaPositions = new List<Vector3>();

        public HazardType Type => hazardType;

        private void Awake()
        {
            hazardCollider = GetComponent<Collider2D>();
            hazardTilemap = GetComponent<Tilemap>();
        }

        private void Start()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }

            CacheLavaPositions();
            SetupLavaAmbientAudio();
        }

        private void Update()
        {
            UpdateLavaAmbientVolume();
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
            if (playerArmor == null || playerArmor.IsDead) return;

            if (instantKill)
            {
                PlayHitSound(hitPoint);
                playerArmor.Die(PlayerArmor.DeathCause.Obstacle);
                return;
            }

            if (playerArmor.TakeDamage(hitPoint, damage, knockbackForceX, knockbackForceY))
            {
                PlayHitSound(hitPoint);
            }
        }

        private void PlayHitSound(Vector2 hitPoint)
        {
            HazardType effectiveType = ResolveHazardTypeAt(hitPoint);
            AudioClip clip = effectiveType == HazardType.FireLava ? lavaHitClip : spikesHitClip;
            if (clip == null)
            {
                clip = spikesHitClip != null ? spikesHitClip : lavaHitClip;
            }

            AudioChannelVolume.PlaySfx2D(clip, hitSfxVolume);
        }

        private HazardType ResolveHazardTypeAt(Vector2 worldPoint)
        {
            if (hazardTilemap == null) return hazardType;

            Vector3Int centerCell = hazardTilemap.WorldToCell(worldPoint);
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    Vector3Int cell = new Vector3Int(centerCell.x + dx, centerCell.y + dy, centerCell.z);
                    Sprite s = hazardTilemap.GetSprite(cell);
                    if (s == null) continue;

                    string sName = s.name.ToLowerInvariant();
                    if (sName.Contains("lava") || sName.Contains("fire") || sName.Contains("solid_white"))
                    {
                        return HazardType.FireLava;
                    }

                    if (sName.Contains("spike"))
                    {
                        return HazardType.Spikes;
                    }
                }
            }

            return hazardType;
        }

        private void CacheLavaPositions()
        {
            lavaPositions.Clear();
            if (hazardTilemap == null)
            {
                if (hazardType == HazardType.FireLava)
                {
                    lavaPositions.Add(transform.position);
                }
                return;
            }

            BoundsInt bounds = hazardTilemap.cellBounds;
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    Sprite s = hazardTilemap.GetSprite(cell);
                    if (s == null) continue;

                    string sName = s.name.ToLowerInvariant();
                    if (sName.Contains("lava") || sName.Contains("fire"))
                    {
                        lavaPositions.Add(hazardTilemap.GetCellCenterWorld(cell));
                    }
                }
            }
        }

        private void SetupLavaAmbientAudio()
        {
            if (lavaAmbientClip == null || lavaPositions.Count == 0) return;

            lavaAmbientSource = gameObject.AddComponent<AudioSource>();
            lavaAmbientSource.clip = lavaAmbientClip;
            lavaAmbientSource.loop = true;
            lavaAmbientSource.playOnAwake = false;
            lavaAmbientSource.spatialBlend = 0f;
            lavaAmbientSource.volume = 0f;
            lavaAmbientSource.Play();
        }

        private void UpdateLavaAmbientVolume()
        {
            if (lavaAmbientSource == null || lavaPositions.Count == 0) return;

            if (playerTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) playerTransform = playerObj.transform;
            }

            if (playerTransform == null || Time.timeScale <= 0.01f)
            {
                lavaAmbientSource.volume = 0f;
                return;
            }

            Vector3 pPos = playerTransform.position;
            float minSqDist = float.MaxValue;
            for (int i = 0; i < lavaPositions.Count; i++)
            {
                float sq = (lavaPositions[i] - pPos).sqrMagnitude;
                if (sq < minSqDist) minSqDist = sq;
            }

            float dist = Mathf.Sqrt(minSqDist);
            float t = 1f - Mathf.Clamp01(dist / lavaAmbientRange);
            lavaAmbientSource.volume = t * lavaAmbientVolume * AudioChannelVolume.GetVolume(MenuAudioChannel.SFX);
        }
    }
}

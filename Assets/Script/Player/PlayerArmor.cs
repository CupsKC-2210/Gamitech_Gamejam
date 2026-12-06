using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Gamitech.Player
{
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerArmor : MonoBehaviour
    {
        public enum DeathCause
        {
            Damage,
            Obstacle,
            Enemy,
            Pitfall
        }

        [Header("Armor Settings")]
        [SerializeField] private int maxArmor = 4;
        [SerializeField] private float invulnerabilityDuration = 1.2f;

        [Header("Default Knockback")]
        [SerializeField] private float defaultKnockbackX = 5.5f;
        [SerializeField] private float defaultKnockbackY = 6.5f;

        [Header("Hurt Visual Feedback")]
        [SerializeField] private bool showCircularHurtShield = true;
        [SerializeField] private Color hurtShieldColor = new Color(0.45f, 0.88f, 1f, 0.85f);
        [SerializeField] private float hurtShieldRadiusScale = 1.0f;
        [SerializeField] private bool blinkRedOnHurt = false;
        [SerializeField] private Color hurtColor = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField] private float blinkInterval = 0.08f;

        [Header("Visual Armor di Karakter (Opsional)")]
        [Tooltip("Isi 4 GameObject perisai/orb di sekitar player. Hilang satu per satu saat armor berkurang.")]
        [SerializeField] private GameObject[] armorShieldVisuals;

        [Tooltip("Sprite saat memiliki armor (>= 1). Kosongkan jika belum pakai asset karakter.")]
        [SerializeField] private Sprite armoredSprite;

        [Tooltip("Sprite saat tidak punya armor (0). Kosongkan jika belum pakai asset karakter.")]
        [SerializeField] private Sprite unarmoredSprite;

        [Tooltip("Trigger hurtbox selebar perisai (aktif selama armor > 0 agar perisai mendeteksi enemy tanpa nyangkut di tanah).")]
        [SerializeField] private Collider2D shieldHurtboxCollider;

        [Header("Death & Game Over")]
        [Tooltip("ParticleSystem saat player mati. Jika kosong, otomatis membuat partikel butiran bawaan Unity.")]
        [SerializeField] private ParticleSystem deathParticles;
        [SerializeField] private Color deathParticleColor = new Color(1f, 0.9f, 0.85f, 1f);
        [SerializeField] private float deathToGameOverDelay = 0.85f;

        [Header("Audio SFX")]
        [SerializeField] private AudioClip hurtWithArmorSfx;
        [SerializeField] private AudioClip hurtNoArmorSfx;
        [SerializeField, Range(0f, 1f)] private float hurtSfxVolume = 0.9f;

        [Header("Events")]
        public UnityEvent<int, int> onArmorChanged;
        public UnityEvent onPlayerDied;

        public event Action<int, int> ArmorUpdated;
        public event Action<DeathCause> PlayerDiedWithCause;

        private static readonly int HasShieldHash = Animator.StringToHash("HasShield");
        private static readonly int HurtHash = Animator.StringToHash("Hurt");
        private static readonly int DieHash = Animator.StringToHash("Die");

        private PlayerMovement playerMovement;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private Rigidbody2D rb;
        private Collider2D bodyCollider;
        private Color originalColor = Color.white;

        private int currentArmor;
        private bool isInvulnerable;
        private bool isDead;
        private Coroutine hurtBlinkCoroutine;
        private SpriteRenderer hurtShieldRenderer;
        private Texture2D generatedShieldTex;
        private Sprite generatedShieldSprite;

        public int CurrentArmor => currentArmor;
        public int MaxArmor => maxArmor;
        public bool IsInvulnerable => isInvulnerable;
        public bool IsDead => isDead;

        private void Awake()
        {
            playerMovement = GetComponent<PlayerMovement>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            if (shieldHurtboxCollider == null)
            {
                Transform shieldChild = transform.Find("ShieldHurtbox");
                if (shieldChild != null)
                {
                    shieldHurtboxCollider = shieldChild.GetComponent<Collider2D>();
                }
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(HasShieldHash, currentArmor > 0);
            }

            if (shieldHurtboxCollider != null)
            {
                shieldHurtboxCollider.enabled = !isDead && currentArmor > 0;
            }

            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
            }

            if (showCircularHurtShield)
            {
                EnsureHurtShieldVisual();
                SetHurtShieldVisible(false);
            }
        }

        private void OnDestroy()
        {
            if (generatedShieldSprite != null)
            {
                Destroy(generatedShieldSprite);
            }
            if (generatedShieldTex != null)
            {
                Destroy(generatedShieldTex);
            }
        }

        private void Start()
        {
            SetArmor(maxArmor);
        }

        /// <summary>
        /// Dipanggil oleh Obstacle atau Enemy ketika player terkena serangan/jebakan.
        /// </summary>
        public bool TakeDamage(Vector2 hitSourcePosition, int damage = 1, float knockbackX = -1f, float knockbackY = -1f)
        {
            if (isDead || isInvulnerable || damage <= 0) return false;

            // Jika armor sudah 0, sentuhan berikutnya langsung mematikan player (1-hit mati -> Game Over)
            if (currentArmor <= 0)
            {
                Die(DeathCause.Damage);
                return true;
            }

            AudioChannelVolume.PlaySfx2D(hurtWithArmorSfx, hurtSfxVolume);

            int nextArmor = Mathf.Max(0, currentArmor - damage);
            SetArmor(nextArmor);

            float appliedForceX = knockbackX >= 0f ? knockbackX : defaultKnockbackX;
            float appliedForceY = knockbackY >= 0f ? knockbackY : defaultKnockbackY;
            playerMovement.ApplyKnockback(hitSourcePosition, appliedForceX, appliedForceY);

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(HurtHash);
            }

            StartInvulnerabilityFeedback();
            return true;
        }

        /// <summary>
        /// Mengatur ulang jumlah armor.
        /// </summary>
        public void SetArmor(int amount)
        {
            currentArmor = Mathf.Clamp(amount, 0, maxArmor);
            playerMovement.ApplyArmorWeight(currentArmor);
            RefreshArmorVisuals();

            onArmorChanged?.Invoke(currentArmor, maxArmor);
            ArmorUpdated?.Invoke(currentArmor, maxArmor);
        }

        /// <summary>
        /// Mematikan player (default penyebab Damage/Obstacle).
        /// </summary>
        public void Die()
        {
            Die(DeathCause.Damage);
        }

        public void Die(DeathCause cause)
        {
            if (isDead) return;
            isDead = true;

            AudioChannelVolume.PlaySfx2D(hurtNoArmorSfx, hurtSfxVolume);
            StopHurtFeedback();

            bool hasDeathAnimator = animator != null && animator.runtimeAnimatorController != null;
            if (cause == DeathCause.Pitfall || !hasDeathAnimator)
            {
                HidePlayerAndFreeze();
                PlayDeathParticles();
            }
            else
            {
                PlayGroundDeathAnimation();
            }

            onPlayerDied?.Invoke();
            StartCoroutine(NotifyGameOverAfterDelay(cause));
        }

        private void PlayGroundDeathAnimation()
        {
            if (playerMovement != null)
            {
                playerMovement.ResetMovement();
                playerMovement.enabled = false;
            }

            if (rb != null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }

            if (armorShieldVisuals != null)
            {
                for (int i = 0; i < armorShieldVisuals.Length; i++)
                {
                    if (armorShieldVisuals[i] != null)
                    {
                        armorShieldVisuals[i].SetActive(false);
                    }
                }
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(HasShieldHash, false);
                animator.SetTrigger(DieHash);
            }

            if (shieldHurtboxCollider != null)
            {
                shieldHurtboxCollider.enabled = false;
            }
        }

        private void HidePlayerAndFreeze()
        {
            if (playerMovement != null)
            {
                playerMovement.ResetMovement();
                playerMovement.enabled = false;
            }

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }

            if (bodyCollider != null)
            {
                bodyCollider.enabled = false;
            }

            if (shieldHurtboxCollider != null)
            {
                shieldHurtboxCollider.enabled = false;
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(HasShieldHash, currentArmor > 0);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }

            if (armorShieldVisuals != null)
            {
                for (int i = 0; i < armorShieldVisuals.Length; i++)
                {
                    if (armorShieldVisuals[i] != null)
                    {
                        armorShieldVisuals[i].SetActive(false);
                    }
                }
            }
        }

        private void PlayDeathParticles()
        {
            if (deathParticles == null)
            {
                deathParticles = CreateDefaultDeathParticles();
            }

            if (deathParticles != null)
            {
                deathParticles.transform.position = transform.position;
                deathParticles.Play();
            }
        }

        private ParticleSystem CreateDefaultDeathParticles()
        {
            GameObject fxObj = new GameObject("DeathParticles");
            fxObj.transform.position = transform.position;

            ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.22f);
            main.startColor = deathParticleColor;
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 32) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve shrinkCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(1f, 0f)
            );
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, shrinkCurve);

            ParticleSystemRenderer psRenderer = fxObj.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.sortingOrder = 5;
            }

            return ps;
        }

        private IEnumerator NotifyGameOverAfterDelay(DeathCause cause)
        {
            yield return new WaitForSecondsRealtime(deathToGameOverDelay);
            PlayerDiedWithCause?.Invoke(cause);
        }

        private void StartInvulnerabilityFeedback()
        {
            StopHurtFeedback();
            hurtBlinkCoroutine = StartCoroutine(HurtBlinkRoutine());
        }

        private void StopHurtFeedback()
        {
            if (hurtBlinkCoroutine != null)
            {
                StopCoroutine(hurtBlinkCoroutine);
                hurtBlinkCoroutine = null;
            }

            isInvulnerable = false;
            SetHurtShieldVisible(false);

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(HasShieldHash, currentArmor > 0);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }
        }

        private IEnumerator HurtBlinkRoutine()
        {
            isInvulnerable = true;
            float elapsed = 0f;
            bool showHurtTint = true;

            if (showCircularHurtShield)
            {
                EnsureHurtShieldVisual();
                SetHurtShieldVisible(true);
            }

            while (elapsed < invulnerabilityDuration)
            {
                if (animator != null && animator.runtimeAnimatorController != null)
                {
                    animator.SetBool(HasShieldHash, currentArmor > 0);
                }

                if (blinkRedOnHurt && spriteRenderer != null)
                {
                    spriteRenderer.color = showHurtTint ? hurtColor : originalColor;
                }
                else if (spriteRenderer != null)
                {
                    spriteRenderer.color = originalColor;
                }

                UpdateHurtShieldPulse(elapsed, showHurtTint);

                showHurtTint = !showHurtTint;
                yield return new WaitForSeconds(blinkInterval);
                elapsed += blinkInterval;
            }

            SetHurtShieldVisible(false);

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(HasShieldHash, currentArmor > 0);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }

            isInvulnerable = false;
            hurtBlinkCoroutine = null;
        }

        private void EnsureHurtShieldVisual()
        {
            if (hurtShieldRenderer != null) return;

            Transform existing = transform.Find("InvulnShieldCircle");
            GameObject shieldObj = existing != null ? existing.gameObject : new GameObject("InvulnShieldCircle");
            if (existing == null)
            {
                shieldObj.transform.SetParent(transform, false);
                shieldObj.transform.localPosition = Vector3.zero;
            }

            hurtShieldRenderer = shieldObj.GetComponent<SpriteRenderer>();
            if (hurtShieldRenderer == null)
            {
                hurtShieldRenderer = shieldObj.AddComponent<SpriteRenderer>();
            }

            if (generatedShieldSprite == null)
            {
                generatedShieldSprite = CreateCircularShieldSprite();
            }

            hurtShieldRenderer.sprite = generatedShieldSprite;
            hurtShieldRenderer.color = hurtShieldColor;
            if (spriteRenderer != null)
            {
                hurtShieldRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                hurtShieldRenderer.sortingOrder = spriteRenderer.sortingOrder + 2;
            }

            shieldObj.transform.localScale = Vector3.one * hurtShieldRadiusScale;
        }

        private void SetHurtShieldVisible(bool visible)
        {
            if (hurtShieldRenderer != null)
            {
                hurtShieldRenderer.gameObject.SetActive(visible);
            }
        }

        private void UpdateHurtShieldPulse(float elapsed, bool blinkPhase)
        {
            if (hurtShieldRenderer == null || !showCircularHurtShield) return;

            bool nearExpire = elapsed >= invulnerabilityDuration - 0.35f;
            float pulseScale = hurtShieldRadiusScale * (1f + Mathf.Sin(elapsed * 12f) * 0.04f);
            hurtShieldRenderer.transform.localScale = Vector3.one * pulseScale;

            Color c = hurtShieldColor;
            if (nearExpire && !blinkPhase)
            {
                c.a *= 0.35f;
            }
            hurtShieldRenderer.color = c;
        }

        private Sprite CreateCircularShieldSprite()
        {
            const int size = 48;
            generatedShieldTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float outerRadius = 21.5f;
            float innerRadius = 18.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist <= outerRadius && dist >= innerRadius)
                    {
                        pixels[y * size + x] = Color.white;
                    }
                    else if (dist < innerRadius)
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, 0.22f);
                    }
                    else
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                }
            }

            generatedShieldTex.SetPixels(pixels);
            generatedShieldTex.Apply();

            return Sprite.Create(generatedShieldTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        private void RefreshArmorVisuals()
        {
            if (armorShieldVisuals != null && armorShieldVisuals.Length > 0)
            {
                for (int i = 0; i < armorShieldVisuals.Length; i++)
                {
                    if (armorShieldVisuals[i] != null)
                    {
                        armorShieldVisuals[i].SetActive(!isDead && i < currentArmor);
                    }
                }
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(HasShieldHash, currentArmor > 0);
            }

            if (shieldHurtboxCollider != null)
            {
                shieldHurtboxCollider.enabled = !isDead && currentArmor > 0;
            }

            if (spriteRenderer != null)
            {
                if (currentArmor > 0 && armoredSprite != null)
                {
                    spriteRenderer.sprite = armoredSprite;
                }
                else if (currentArmor <= 0 && unarmoredSprite != null)
                {
                    spriteRenderer.sprite = unarmoredSprite;
                }
            }
        }
    }
}

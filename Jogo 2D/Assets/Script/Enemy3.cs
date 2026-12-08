using System.Collections;
using UnityEngine;

public class Enemy3 : MonoBehaviour
{
    [Header("Referências do Player e Disparo")]
    public Transform player;
    public Transform firePoint;                    // Ponto de saída do projétil (opcional; se vazio, usa a posição do inimigo)
    public Vector2 fireOffset = new Vector2(0.8f, 0f);
    public float detectionRange = 8f;
    public float fireInterval = 1.5f;
    public float projectileSpeed = 9f;
    public float projectileColliderRadius = 0.15f;
    public int projectileDamage = 1;
    public float projectileLifeTime = 5f;

    [Header("Som do Projétil")]
    public AudioClip somDisparo;
    public float volumeDisparo = 1f;

    [Header("Sprites de Descanso, Acordar (6 Slides) e Projétil")]
    public Sprite idleSprite;                      // Sprite em descanso
    public Sprite[] wakeSlides = new Sprite[6];    // 6 slides para acordar (índice 5 = já acordado)
    public float slideDuration = 0.12f;            // Tempo de cada slide ao acordar ou adormecer
    public Sprite projectileSprite;                // Sprite posto diretamente no projétil via código

    [Header("Dano Recebido (Sem Knockback)")]
    public int health = 5;
    public Sprite damageSprite;
    public float damageSpriteDuration = 0.15f;

    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Sprite normalSprite;
    private Sprite currentStateSprite;

    private bool isAwake = false;
    private bool isTransitioning = false;
    private bool isShowingDamage = false;
    private int faceDirection = 1; // 1 = direita, -1 = esquerda

    private Coroutine transitionCoroutine;
    private Coroutine fireCoroutine;
    private Coroutine damageCoroutine;

    private void Start()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        animator = GetComponentInChildren<Animator>(true);

        if (animator != null)
        {
            animator.enabled = false;
        }

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }

        if (spriteRenderer != null)
        {
            normalSprite = idleSprite != null ? idleSprite : spriteRenderer.sprite;
            currentStateSprite = normalSprite;
            spriteRenderer.sprite = currentStateSprite;
        }
    }

    private void Update()
    {
        if (health <= 0) return;

        bool playerInRange = IsPlayerInRange();

        if (playerInRange)
        {
            AtualizarDirecaoParaPlayer();

            if (!isAwake && !isTransitioning)
            {
                IniciarTransicao(PlayWakeSlides());
            }
            else if (isAwake && fireCoroutine == null)
            {
                fireCoroutine = StartCoroutine(FireLoop());
            }
        }
        else
        {
            PararDisparo();

            if ((isAwake || isTransitioning) && currentStateSprite != normalSprite)
            {
                if (transitionCoroutine == null)
                {
                    IniciarTransicao(PlaySleepSlides());
                }
            }
        }
    }

    private bool IsPlayerInRange()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }

        if (player == null) return false;
        return Vector2.Distance(transform.position, player.position) <= detectionRange;
    }

    private void AtualizarDirecaoParaPlayer()
    {
        if (player == null || spriteRenderer == null) return;

        faceDirection = player.position.x >= transform.position.x ? 1 : -1;
        spriteRenderer.flipX = faceDirection < 0;
    }

    private void IniciarTransicao(IEnumerator routine)
    {
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        transitionCoroutine = StartCoroutine(routine);
    }

    private void PararDisparo()
    {
        if (fireCoroutine != null)
        {
            StopCoroutine(fireCoroutine);
            fireCoroutine = null;
        }
    }

    private void SetStateSprite(Sprite sprite)
    {
        currentStateSprite = sprite != null ? sprite : normalSprite;

        if (spriteRenderer != null && !isShowingDamage && currentStateSprite != null)
        {
            spriteRenderer.sprite = currentStateSprite;
        }
    }

    private IEnumerator PlayWakeSlides()
    {
        isTransitioning = true;
        isAwake = false;

        int count = wakeSlides != null ? wakeSlides.Length : 0;
        for (int i = 0; i < count; i++)
        {
            if (wakeSlides[i] != null)
            {
                SetStateSprite(wakeSlides[i]);
            }
            yield return new WaitForSeconds(slideDuration);
        }

        isTransitioning = false;
        isAwake = true;
        transitionCoroutine = null;

        if (IsPlayerInRange() && fireCoroutine == null && health > 0)
        {
            fireCoroutine = StartCoroutine(FireLoop());
        }
    }

    private IEnumerator PlaySleepSlides()
    {
        isTransitioning = true;
        isAwake = false;

        int count = wakeSlides != null ? wakeSlides.Length : 0;
        for (int i = count - 1; i >= 0; i--)
        {
            if (wakeSlides[i] != null)
            {
                SetStateSprite(wakeSlides[i]);
            }
            yield return new WaitForSeconds(slideDuration);
        }

        SetStateSprite(normalSprite);
        isTransitioning = false;
        transitionCoroutine = null;
    }

    private IEnumerator FireLoop()
    {
        while (isAwake && IsPlayerInRange() && health > 0)
        {
            AtualizarDirecaoParaPlayer();
            SpawnProjectile();
            yield return new WaitForSeconds(fireInterval);
        }

        fireCoroutine = null;
    }

    private void SpawnProjectile()
    {
        /*
        Vector3 spawnPos;
        if (firePoint != null)
        {
            spawnPos = firePoint.position;
        }
        else
        {
            spawnPos = transform.position + new Vector3(Mathf.Abs(fireOffset.x) * faceDirection, fireOffset.y, 0f);
        }
        */
        Vector3 spawnPos = transform.position + new Vector3(
        Mathf.Abs(fireOffset.x) * faceDirection,
        fireOffset.y,
        0f
        );

        Vector2 dir = player != null
            ? ((Vector2)player.position - (Vector2)spawnPos).normalized
            : new Vector2(faceDirection, 0f);

        GameObject projObj = new GameObject("Enemy3Projectile");
        projObj.transform.position = spawnPos;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        projObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer projSr = projObj.AddComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            projSr.sortingLayerID = spriteRenderer.sortingLayerID;
            projSr.sortingOrder = spriteRenderer.sortingOrder + 1;
        }
        if (projectileSprite != null)
        {
            projSr.sprite = projectileSprite;
        }

        CircleCollider2D col = projObj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = projectileColliderRadius;

        Rigidbody2D rb = projObj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        Enemy3Projectile proj = projObj.AddComponent<Enemy3Projectile>();
        proj.Initialize(dir, projectileSpeed, projectileDamage, projectileLifeTime, transform);

        if (somDisparo != null)
        {
            AudioSource.PlayClipAtPoint(somDisparo, spawnPos, volumeDisparo);
        }
    }

    public void TakeDamage(int damage, Vector3? attackerPos = null)
    {
        if (health <= 0) return;

        health -= damage;

        if (damageCoroutine != null)
        {
            StopCoroutine(damageCoroutine);
        }
        damageCoroutine = StartCoroutine(DamageFeedback());

        if (health <= 0)
        {
            Die();
        }
    }

    private IEnumerator DamageFeedback()
    {
        if (spriteRenderer == null) yield break;

        isShowingDamage = true;

        if (damageSprite != null)
        {
            spriteRenderer.sprite = damageSprite;
        }
        else
        {
            spriteRenderer.color = Color.yellow;
        }

        yield return new WaitForSeconds(damageSpriteDuration);

        spriteRenderer.color = Color.white;
        isShowingDamage = false;

        if (currentStateSprite != null)
        {
            spriteRenderer.sprite = currentStateSprite;
        }

        damageCoroutine = null;
    }

    private void Die()
    {
        PararDisparo();
        if (transitionCoroutine != null)
        {
            StopCoroutine(transitionCoroutine);
        }
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
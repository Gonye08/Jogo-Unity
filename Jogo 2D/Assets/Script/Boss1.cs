using System.Collections;
using UnityEngine;

public class Boss1 : MonoBehaviour
{
    [Header("Referências do Boss e Player")]
    public Transform player;
    public Collider2D targetFloorCollider;      // Collider do objeto específico no chão onde ele deve parar
    public float moveSpeed = 6f;
    public float fallSpeed = 8f;                // Velocidade a cair sobre o player
    public float riseSpeed = 50f;               // Velocidade a subir ao saltar
    public int moveDirection = 1;               // 1 = direita, -1 = esquerda

    [Header("Área de Deteção do Player")]
    public Vector2 detectionAreaSize = new Vector2(12f, 8f);
    public Vector2 detectionAreaOffset = Vector2.zero;
    public float waitOutsideAreaInterval = 0.25f;

    [Header("Ataque: Saltar, Sair da Tela e Cair")]
    public float screenTopMargin = 2.5f;        // Margem extra acima do topo da câmara
    public float hangTimeOffscreen = 1.8f;      // Tempo fora da tela antes de descer sobre o player
    public float trackingSpeed = 8f;            // Rapidez com que se alinha no eixo X sobre o player
    public bool trackPlayerWhileFalling = false;// Se true, ajusta ligeiramente o X durante a queda
    public float recoveryAfterLand = 1.2f;      // Pausa após a aterragem

    [Header("Sprites de Salto, Ar e Queda")]
    public Sprite jumpSprite;                   // Sprite antes de saltar
    public float jumpSpriteDuration = 0.35f;    // Tempo com o jumpSprite antes de subir
    public Sprite airSprite;                    // Sprite enquanto está no ar / a cair
    public Sprite landSprite;                   // Sprite ao cair no chão
    public float landSpriteDuration = 0.35f;    // Tempo que mantém o landSprite após cair

    [Header("Dano ao Player e Knockback")]
    public int contactDamage = 2;               // Dano que o Boss causa ao Player
    public float damageCooldown = 0.75f;        // Evita dar 2 de dano em frames seguidos

    [Header("Dano Recebido e Knockback do Boss")]
    public int health = 15;
    public Sprite damageSprite;
    public float damageSpriteDuration = 0.2f;
    public float knockbackForce = 3f;
    public float knockbackUpForce = 2.5f;
    public float knockbackDuration = 0.2f;
    public float knockbackGravity = 22f;

    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Collider2D bossCollider;
    private Collider2D[] allColliders;

    private Sprite normalSprite;
    private Sprite currentPhaseSprite;
    private bool isKnockedBack;
    private bool isShowingDamage;
    private float lastDamageToPlayerTime = -10f;

    private Coroutine bossLoopCoroutine;
    private Coroutine damageCoroutine;
    private Coroutine knockbackCoroutine;

    private void Start()
    {
        moveDirection = moveDirection >= 0 ? 1 : -1;

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
        bossCollider = GetComponentInChildren<Collider2D>();
        allColliders = GetComponentsInChildren<Collider2D>(true);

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
            normalSprite = spriteRenderer.sprite;
            currentPhaseSprite = normalSprite;
        }

        ConfigureWallIgnore();
        bossLoopCoroutine = StartCoroutine(BossJumpSlamLoop());
    }

    private void Update()
    {
        if (isKnockedBack || spriteRenderer == null) return;

        if (moveDirection > 0)
        {
            spriteRenderer.flipX = false;
        }
        else if (moveDirection < 0)
        {
            spriteRenderer.flipX = true;
        }
    }

    // Ignora colisões com outros colliders que não sejam o targetFloorCollider e o Player
    private void ConfigureWallIgnore()
    {
        if (allColliders == null) return;

        Collider2D[] sceneColliders = FindObjectsByType<Collider2D>(FindObjectsSortMode.None);
        for (int i = 0; i < allColliders.Length; i++)
        {
            Collider2D mine = allColliders[i];
            if (mine == null) continue;

            for (int j = 0; j < sceneColliders.Length; j++)
            {
                Collider2D other = sceneColliders[j];
                if (other == null || other == mine) continue;
                if (other.transform == transform || other.transform.IsChildOf(transform)) continue;

                // Mantém colisão apenas com o chão alvo e com o Player
                if (other == targetFloorCollider || other.CompareTag("Player"))
                {
                    Physics2D.IgnoreCollision(mine, other, false);
                }
                else
                {
                    Physics2D.IgnoreCollision(mine, other, true);
                }
            }
        }
    }

    private bool IsPlayerInDetectionArea()
    {
        if (player == null) return false;

        Vector2 center = (Vector2)transform.position + detectionAreaOffset;
        Vector2 halfSize = detectionAreaSize * 0.5f;

        Vector2 pos = player.position;
        return Mathf.Abs(pos.x - center.x) <= halfSize.x &&
               Mathf.Abs(pos.y - center.y) <= halfSize.y;
    }

    private void SetPhaseSprite(Sprite preferredSprite)
    {
        currentPhaseSprite = preferredSprite != null ? preferredSprite : normalSprite;

        if (spriteRenderer != null && !isShowingDamage && currentPhaseSprite != null)
        {
            spriteRenderer.sprite = currentPhaseSprite;
        }
    }

    private float GetExitTopY()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            float halfHeight = cam.orthographic ? cam.orthographicSize : 6f;
            return cam.transform.position.y + halfHeight + screenTopMargin;
        }

        return transform.position.y + 8f;
    }

    private bool HasReachedTargetFloor()
    {
        if (targetFloorCollider == null || bossCollider == null) return false;

        float bossBottom = bossCollider.bounds.min.y;
        float floorTop = targetFloorCollider.bounds.max.y;

        return bossBottom <= floorTop + 0.03f || bossCollider.IsTouching(targetFloorCollider);
    }

    private void SnapToTargetFloorTop()
    {
        if (targetFloorCollider == null || bossCollider == null) return;

        float floorTop = targetFloorCollider.bounds.max.y;
        float bottomOffset = transform.position.y - bossCollider.bounds.min.y;
        transform.position = new Vector3(transform.position.x, floorTop + bottomOffset, transform.position.z);
    }

    private IEnumerator BossJumpSlamLoop()
    {
        while (true)
        {
            while (isKnockedBack)
            {
                yield return null;
            }

            // Espera até o Player entrar na área de deteção definida
            SetPhaseSprite(normalSprite);
            while (!IsPlayerInDetectionArea())
            {
                if (isKnockedBack) break;
                yield return new WaitForSeconds(waitOutsideAreaInterval);
            }

            if (isKnockedBack) continue;

            // 1. ANTES DE SALTAR: MOSTRA JUMP SPRITE DURANTE UM TEMPO DEFINIDO
            SetPhaseSprite(jumpSprite != null ? jumpSprite : airSprite);
            float prepTimer = 0f;
            while (prepTimer < jumpSpriteDuration)
            {
                if (isKnockedBack) break;
                prepTimer += Time.deltaTime;
                yield return null;
            }

            if (isKnockedBack) continue;

            // 2. SUBIR E SAIR DA TELA POR CIMA (APENAS NA VERTICAL)
            SetPhaseSprite(airSprite != null ? airSprite : jumpSprite);

            float exitY = GetExitTopY();
            while (transform.position.y < exitY)
            {
                if (isKnockedBack) break;

                float stepY = riseSpeed * Time.deltaTime;
                transform.position += new Vector3(0f, stepY, 0f);
                yield return null;
            }

            if (isKnockedBack) continue;

            // 3. FORA DA TELA: AGUARDA E POSICIONA-SE ACIMA DO PLAYER
            SetPhaseSprite(airSprite != null ? airSprite : jumpSprite);
            float hangTimer = 0f;
            while (hangTimer < hangTimeOffscreen)
            {
                if (isKnockedBack) break;

                hangTimer += Time.deltaTime;
                float currentExitY = GetExitTopY();
                float targetX = player != null ? player.position.x : transform.position.x;

                if (player != null)
                {
                    moveDirection = targetX >= transform.position.x ? 1 : -1;
                }

                float newX = Mathf.MoveTowards(transform.position.x, targetX, trackingSpeed * Time.deltaTime);
                transform.position = new Vector3(newX, Mathf.Max(transform.position.y, currentExitY), transform.position.z);
                yield return null;
            }

            if (isKnockedBack) continue;

            // 4. CAIR EM CIMA DO PLAYER ATÉ TOCAR APENAS NO OBJETO DE CHÃO DEFINIDO
            SetPhaseSprite(airSprite != null ? airSprite : jumpSprite);

            while (!HasReachedTargetFloor())
            {
                if (isKnockedBack) break;

                float newX = transform.position.x;
                if (trackPlayerWhileFalling && player != null)
                {
                    newX = Mathf.MoveTowards(transform.position.x, player.position.x, trackingSpeed * 0.5f * Time.deltaTime);
                }

                float newY = transform.position.y - fallSpeed * Time.deltaTime;
                transform.position = new Vector3(newX, newY, transform.position.z);
                yield return null;
            }

            if (isKnockedBack) continue;

            SnapToTargetFloorTop();

            // 5. DEPOIS DE CAIR: MUDA PARA LAND SPRITE DURANTE UM TEMPO DEFINIDO
            SetPhaseSprite(landSprite != null ? landSprite : normalSprite);
            float landTimer = 0f;
            while (landTimer < landSpriteDuration)
            {
                if (isKnockedBack) break;
                landTimer += Time.deltaTime;
                yield return null;
            }

            if (isKnockedBack) continue;

            // Volta ao sprite normal e aguarda antes do próximo ciclo
            SetPhaseSprite(normalSprite);
            float idleTimer = 0f;
            while (idleTimer < recoveryAfterLand)
            {
                if (!isKnockedBack)
                {
                    idleTimer += Time.deltaTime;
                }
                yield return null;
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDealDamageToPlayer(collision.collider);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDealDamageToPlayer(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDealDamageToPlayer(other);
    }

    private void TryDealDamageToPlayer(Collider2D col)
    {
        if (col == null) return;
        if (!col.CompareTag("Player")) return;
        if (Time.time - lastDamageToPlayerTime < damageCooldown) return;

        lastDamageToPlayerTime = Time.time;
        col.gameObject.SendMessage("TakeDamage", contactDamage, SendMessageOptions.DontRequireReceiver);
    }

    public void TakeDamage(int damage, Vector3? attackerPos = null)
    {
        health -= damage;

        if (damageCoroutine != null)
        {
            StopCoroutine(damageCoroutine);
        }
        damageCoroutine = StartCoroutine(DamageFeedback());

        if (knockbackCoroutine != null)
        {
            StopCoroutine(knockbackCoroutine);
        }
        knockbackCoroutine = StartCoroutine(Knockback(attackerPos));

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

        if (currentPhaseSprite != null)
        {
            spriteRenderer.sprite = currentPhaseSprite;
        }

        damageCoroutine = null;
    }

    private IEnumerator Knockback(Vector3? attackerPos)
    {
        isKnockedBack = true;

        float dirX;
        if (attackerPos.HasValue)
        {
            dirX = transform.position.x >= attackerPos.Value.x ? 1f : -1f;
        }
        else
        {
            dirX = spriteRenderer != null && spriteRenderer.flipX ? 1f : -1f;
        }

        float velX = dirX * knockbackForce;
        float velY = knockbackUpForce;
        float timer = 0f;

        while (timer < knockbackDuration || !HasReachedTargetFloor())
        {
            velY -= knockbackGravity * Time.deltaTime;

            if (velY < 0f && HasReachedTargetFloor())
            {
                SnapToTargetFloorTop();
                velY = 0f;
                if (timer >= knockbackDuration)
                {
                    break;
                }
            }

            transform.position += new Vector3(velX, velY, 0f) * Time.deltaTime;
            timer += Time.deltaTime;
            yield return null;
        }

        isKnockedBack = false;
        knockbackCoroutine = null;
    }

    private void Die()
    {
        if (bossLoopCoroutine != null)
        {
            StopCoroutine(bossLoopCoroutine);
        }
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.35f, 0f, 0.35f);
        Vector2 center = (Vector2)transform.position + detectionAreaOffset;
        Gizmos.DrawWireCube(center, detectionAreaSize);
    }
}
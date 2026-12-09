using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Boss2 : MonoBehaviour
{
    [Header("Referências do Boss, Base Sólida e Invocação")]
    public Transform player;
    public Collider2D targetFloorCollider;      // Base sólida / chão onde os slimes não devem passar para baixo
    public GameObject enemy2Prefab;               // Prefab do Enemy2 a invocar
    public Transform mouthSpawnPoint;             // Ponto de saída pela boca (opcional; se vazio, calcula à frente)
    public Vector2 mouthOffset = new Vector2(1.2f, 0.3f);
    public Vector2 spitLaunchVelocity = new Vector2(4.5f, 3.5f); // Impulso para sair da boca no ar e cair para a frente
    public int moveDirection = -1;                // 1 = direita, -1 = esquerda (para onde a boca aponta)

    [Header("Sprites de Estados do Boss")]
    public Sprite sleepSprite;                    // Sprite inicial a dormir
    public Sprite wakeSprite;                     // Sprite ao acordar quando é atacado
    public float wakeSpriteDuration = 0.6f;       // Tempo com o sprite de acordar
    public Sprite spitSprite;                     // Sprite enquanto cospe o Enemy2
    public float spitDuration = 0.5f;             // Tempo que mantém o sprite de cuspir

    [Header("Ritmo de Ataque (Cuspir)")]
    public float spitInterval = 4f;               // A cada X segundos tenta cuspir um Enemy2
    public int maxActiveEnemies = 6;              // Máximo de Enemy2 VIVOS em simultâneo (0 ou menos = sem limite)

    [Header("Dano Recebido e Knockback no Player")]
    public int health = 20;
    public Sprite damageSprite;
    public float damageSpriteDuration = 0.2f;
    public float playerKnockbackForce = 7f;
    public float playerKnockbackUpForce = 3.5f;

    private SpriteRenderer spriteRenderer;

    [Header("Som de Dano")]
    public AudioSource audioSource;
    public AudioClip somDano;

    private Animator animator;
    private Collider2D[] bossColliders;
    private Sprite normalSprite;
    private Sprite currentPhaseSprite;

    private bool isAwake = false;
    private bool isWakingUp = false;
    private bool isSpitting = false;
    private bool isShowingDamage = false;

    private Coroutine awakenCoroutine;
    private Coroutine spitLoopCoroutine;
    private Coroutine damageCoroutine;
    private Coroutine floorClampCoroutine;

    private readonly List<Collider2D> spawnedEnemyColliders = new List<Collider2D>();
    private readonly List<GameObject> spawnedEnemies = new List<GameObject>();

    private void Awake()
    {
        RefreshBossColliders();
    }

    private void Start()
    {
        moveDirection = moveDirection >= 0 ? 1 : -1;

        spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        animator = GetComponentInChildren<Animator>(true);
        RefreshBossColliders();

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
            currentPhaseSprite = sleepSprite != null ? sleepSprite : normalSprite;
            spriteRenderer.sprite = currentPhaseSprite;
        }

        AtualizarOrientacao();
        floorClampCoroutine = StartCoroutine(ClampSpawnedEnemiesToFloor());
    }

    private void RefreshBossColliders()
    {
        bossColliders = GetComponentsInChildren<Collider2D>(true);
    }

    private void Update()
    {
        if (spriteRenderer == null) return;
        AtualizarOrientacao();
    }

    private void AtualizarOrientacao()
    {
        if (spriteRenderer == null) return;

        // Mantém a orientação horizontal sem fazer o boss andar
        spriteRenderer.flipX = moveDirection < 0;
    }

    private void SetPhaseSprite(Sprite preferredSprite)
    {
        currentPhaseSprite = preferredSprite != null ? preferredSprite : normalSprite;

        if (spriteRenderer != null && !isShowingDamage && currentPhaseSprite != null)
        {
            spriteRenderer.sprite = currentPhaseSprite;
        }
    }

    public void TakeDamage(int damage, Vector3? attackerPos = null)
    {
        if (health <= 0) return;

        health -= damage;

        if (audioSource != null && somDano != null)
        {
            audioSource.PlayOneShot(somDano, 1f);
        }

        if (!isAwake && !isWakingUp)
        {
            awakenCoroutine = StartCoroutine(AwakenAndStartSpitting());
        }

        if (damageCoroutine != null)
        {
            StopCoroutine(damageCoroutine);
        }
        damageCoroutine = StartCoroutine(DamageFeedback());

        ApplyKnockbackToPlayer(attackerPos);

        if (health <= 0)
        {
            Die();
        }
    }

    private void ApplyKnockbackToPlayer(Vector3? attackerPos)
    {
        Transform targetPlayer = player;
        if (targetPlayer == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                targetPlayer = playerObj.transform;
                player = targetPlayer;
            }
        }

        if (targetPlayer == null) return;

        float dirX;
        if (attackerPos.HasValue)
        {
            dirX = attackerPos.Value.x >= transform.position.x ? 1f : -1f;
        }
        else
        {
            dirX = targetPlayer.position.x >= transform.position.x ? 1f : -1f;
        }

        Vector2 impulse = new Vector2(dirX * playerKnockbackForce, playerKnockbackUpForce);
        targetPlayer.gameObject.SendMessage("ReceberKnockbackExterno", impulse, SendMessageOptions.DontRequireReceiver);

        Rigidbody2D playerRb = targetPlayer.GetComponent<Rigidbody2D>();
        if (playerRb == null)
        {
            playerRb = targetPlayer.GetComponentInChildren<Rigidbody2D>();
        }

        if (playerRb != null)
        {
            playerRb.linearVelocity = impulse;
        }

        targetPlayer.position += new Vector3(dirX * 0.25f, 0f, 0f);
    }

    private IEnumerator AwakenAndStartSpitting()
    {
        isWakingUp = true;

        if (wakeSprite != null)
        {
            SetPhaseSprite(wakeSprite);
            yield return new WaitForSeconds(wakeSpriteDuration);
        }

        isWakingUp = false;
        isAwake = true;
        SetPhaseSprite(normalSprite);

        if (spitLoopCoroutine == null)
        {
            spitLoopCoroutine = StartCoroutine(SpitEnemyLoop());
        }
    }

    private IEnumerator SpitEnemyLoop()
    {
        while (isAwake && health > 0)
        {
            yield return new WaitForSeconds(spitInterval);

            if (!isAwake || health <= 0) yield break;

            if (player != null)
            {
                moveDirection = player.position.x >= transform.position.x ? 1 : -1;
                AtualizarOrientacao();
            }

            LimparReferenciasDestruidas();
            if (maxActiveEnemies > 0 && ContarInimigosAtivos() >= maxActiveEnemies)
            {
                continue;
            }

            isSpitting = true;
            SetPhaseSprite(spitSprite != null ? spitSprite : normalSprite);

            float halfSpit = Mathf.Max(0.05f, spitDuration * 0.5f);
            yield return new WaitForSeconds(halfSpit);

            yield return StartCoroutine(SpawnEnemy2FromMouthRoutine());

            yield return new WaitForSeconds(Mathf.Max(0f, spitDuration - halfSpit));

            isSpitting = false;
            SetPhaseSprite(normalSprite);
        }
    }

    private IEnumerator SpawnEnemy2FromMouthRoutine()
    {
        if (enemy2Prefab == null) yield break;

        RefreshBossColliders();

        Vector3 spawnPos;
        if (mouthSpawnPoint != null)
        {
            spawnPos = mouthSpawnPoint.position;
        }
        else
        {
            float signedOffsetX = Mathf.Abs(mouthOffset.x) * moveDirection;
            spawnPos = transform.position + new Vector3(signedOffsetX, mouthOffset.y, 0f);
        }

        GameObject spawnedObj = Instantiate(enemy2Prefab, spawnPos, Quaternion.identity);
        spawnedEnemies.Add(spawnedObj);

        Enemy2 enemy2Script = spawnedObj.GetComponentInChildren<Enemy2>(true);
        if (enemy2Script != null)
        {
            enemy2Script.moveDirection = moveDirection;
        }

        Rigidbody2D enemyRb = spawnedObj.GetComponentInChildren<Rigidbody2D>(true);
        if (enemyRb != null)
        {
            enemyRb.linearVelocity = new Vector2(Mathf.Abs(spitLaunchVelocity.x) * moveDirection, spitLaunchVelocity.y);
        }
        else
        {
            spawnedObj.transform.position += new Vector3(0.25f * moveDirection, 0.25f, 0f);
        }

        Collider2D[] newColliders = spawnedObj.GetComponentsInChildren<Collider2D>(true);
        RegistrarEIgnorarColisoesEntreEnemy2(newColliders);

        yield return null;

        if (spawnedObj != null)
        {
            RefreshBossColliders();
            Collider2D[] postFrameColliders = spawnedObj.GetComponentsInChildren<Collider2D>(true);
            IgnorarColisaoComBoss(postFrameColliders);
        }
    }

    private void IgnorarColisaoComBoss(Collider2D[] enemyCols)
    {
        if (enemyCols == null || bossColliders == null) return;

        for (int i = 0; i < enemyCols.Length; i++)
        {
            Collider2D colA = enemyCols[i];
            if (colA == null) continue;

            for (int b = 0; b < bossColliders.Length; b++)
            {
                Collider2D colB = bossColliders[b];
                if (colB != null)
                {
                    Physics2D.IgnoreCollision(colA, colB, true);
                }
            }
        }
    }

    private IEnumerator ClampSpawnedEnemiesToFloor()
    {
        while (true)
        {
            if (targetFloorCollider != null)
            {
                float floorTop = targetFloorCollider.bounds.max.y;

                for (int i = spawnedEnemies.Count - 1; i >= 0; i--)
                {
                    GameObject enemyObj = spawnedEnemies[i];
                    if (enemyObj == null)
                    {
                        spawnedEnemies.RemoveAt(i);
                        continue;
                    }

                    Collider2D col = enemyObj.GetComponentInChildren<Collider2D>(true);
                    float bottomY = col != null ? col.bounds.min.y : enemyObj.transform.position.y;

                    if (bottomY < floorTop)
                    {
                        float offset = enemyObj.transform.position.y - bottomY;
                        enemyObj.transform.position = new Vector3(
                            enemyObj.transform.position.x,
                            floorTop + offset,
                            enemyObj.transform.position.z
                        );

                        Rigidbody2D rb = enemyObj.GetComponentInChildren<Rigidbody2D>(true);
                        if (rb != null && rb.linearVelocity.y < 0f)
                        {
                            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                        }
                    }
                }
            }

            yield return null;
        }
    }

    private void RegistrarEIgnorarColisoesEntreEnemy2(Collider2D[] newColliders)
    {
        if (newColliders == null || newColliders.Length == 0) return;

        IgnorarColisaoComBoss(newColliders);

        for (int i = 0; i < newColliders.Length; i++)
        {
            Collider2D colA = newColliders[i];
            if (colA == null) continue;

            for (int j = i + 1; j < newColliders.Length; j++)
            {
                Collider2D colB = newColliders[j];
                if (colB != null)
                {
                    Physics2D.IgnoreCollision(colA, colB, true);
                }
            }

            for (int k = 0; k < spawnedEnemyColliders.Count; k++)
            {
                Collider2D existingCol = spawnedEnemyColliders[k];
                if (existingCol != null)
                {
                    Physics2D.IgnoreCollision(colA, existingCol, true);
                }
            }
        }

        for (int i = 0; i < newColliders.Length; i++)
        {
            if (newColliders[i] != null)
            {
                spawnedEnemyColliders.Add(newColliders[i]);
            }
        }
    }

    private void LimparReferenciasDestruidas()
    {
        for (int i = spawnedEnemyColliders.Count - 1; i >= 0; i--)
        {
            if (spawnedEnemyColliders[i] == null)
            {
                spawnedEnemyColliders.RemoveAt(i);
            }
        }

        for (int i = spawnedEnemies.Count - 1; i >= 0; i--)
        {
            GameObject enemyObj = spawnedEnemies[i];
            if (enemyObj == null)
            {
                spawnedEnemies.RemoveAt(i);
                continue;
            }

            Enemy2 enemyScript = enemyObj.GetComponentInChildren<Enemy2>(true);
            if (enemyScript != null && enemyScript.health <= 0)
            {
                spawnedEnemies.RemoveAt(i);
            }
        }
    }

    private int ContarInimigosAtivos()
    {
        LimparReferenciasDestruidas();

        int vivos = 0;
        for (int i = 0; i < spawnedEnemies.Count; i++)
        {
            GameObject enemyObj = spawnedEnemies[i];
            if (enemyObj == null) continue;

            Enemy2 enemyScript = enemyObj.GetComponentInChildren<Enemy2>(true);
            if (enemyScript == null || enemyScript.health > 0)
            {
                vivos++;
            }
        }

        return vivos;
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

    private void Die()
    {
        if (awakenCoroutine != null) StopCoroutine(awakenCoroutine);
        if (spitLoopCoroutine != null) StopCoroutine(spitLoopCoroutine);
        if (floorClampCoroutine != null) StopCoroutine(floorClampCoroutine);

        for (int i = spawnedEnemies.Count - 1; i >= 0; i--)
        {
            if (spawnedEnemies[i] != null)
            {
                Destroy(spawnedEnemies[i]);
            }
        }
        spawnedEnemies.Clear();
        spawnedEnemyColliders.Clear();

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 spawnPos = mouthSpawnPoint != null
            ? mouthSpawnPoint.position
            : transform.position + new Vector3(Mathf.Abs(mouthOffset.x) * (moveDirection >= 0 ? 1 : -1), mouthOffset.y, 0f);

        Gizmos.DrawWireSphere(spawnPos, 0.2f);
    }
}
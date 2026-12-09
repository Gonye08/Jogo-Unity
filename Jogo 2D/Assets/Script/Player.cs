using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    // --- MOVIMENTO DO PLAYER ------------------------
    public float moveSpeed = 5f;
    public float jumpForce = 10f;

    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    // --- VIDA DO PLAYER ------------------------
    public int vidaMax = 5;
    public int vida;
    public Sprite emptyHeart;
    public Sprite fullHeart;
    public Image[] hearts;

    private Rigidbody2D rb;
    private bool isGrounded;

    // --- ANIMAÇÃO ------------------------
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private string currentAnimation = "";

    // --- ESPADA / ATAQUE ------------------------
    public bool temEspada = false;

    [Header("Sons da Espada")]
    public AudioSource audioSource;
    public AudioClip somEspada;
    public AudioClip somDano;
    public AudioClip somSalto;

    [Header("Sons dos Colecionáveis")]    
    public AudioClip somRecolher;

    public float timeBtwAttack;
    public float startTimeBtwAttack;
    public Transform attackPos;
    public float attackrange;
    public LayerMask whatIsEnemies;
    public int damage = 1;
    public string attackAnimationName = "playerattack"; // Nome exato do clip no Animator
    public float attackAnimDuration = 0.35f;          // Duração aproximada da animação de ataque
    public bool inverterAtaqueFlipX = false;          // Marca se o golpe sair do lado contrário ao corpo
    public float attackHitboxDuration = 0.5f;         // Janela ativa para acertar durante o ataque

    private float attackPosX;
    private float attackTimer;
    private float attackHitboxTimer = 0f;
    private HashSet<Transform> inimigosAtingidosNoAtaque = new HashSet<Transform>();
    private bool aOlharParaDireita = true;

    // --- DOUBLE JUMP ------------------------
    public int extraJumpValue = 1;
    private int extraJump;
    public bool temDoubleJump = false;

    private float groundGraceTime = 0.15f;  //pro efeito do coyote time (aquela cena dos milissegundos para aterrizar no chao)
    private float groundTimer;
    private bool coyoteJumpUsed;
    // -- Para O Boss2 ----------------------
    private float externalKnockbackTimer = 0f;
    private float externalKnockbackVelX = 0f;

    public void ReceberKnockbackExterno(Vector2 impulse)
    {
        externalKnockbackVelX = impulse.x;
        externalKnockbackTimer = 0.15f;
        if (rb != null && impulse.y > 0f)
        {
            rb.linearVelocity = new Vector2(impulse.x, impulse.y);
        }
    }

    // --- Morte do Player ----
    // public GameOver gameOverManager;

    // public GameObject mensagemDoubleJump;
    private GameObject mensagemDoubleJump;

    private GameObject orbPerto;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("DoubleJump"))
        {
            orbPerto = collision.gameObject;
            Debug.Log("Carrega em E para desbloquear o Double Jump!");
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject == orbPerto)
        {
            orbPerto = null;
        }
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        vida = vidaMax;
        extraJump = extraJumpValue;

        if (attackPos != null)
        {
            attackPosX = Mathf.Abs(attackPos.localPosition.x);
        }

        if (spriteRenderer != null)
        {
            aOlharParaDireita = spriteRenderer.flipX;
        }

        AtualizarOrientacao();

        mensagemDoubleJump = GameObject.Find("MensagemDoubleJump");

        if (mensagemDoubleJump != null)
        {
            mensagemDoubleJump.SetActive(false);
        }
    }

    void Update()
    {
        float moveInput = Input.GetAxisRaw("Horizontal");

        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);

        if (orbPerto != null && Input.GetKeyDown(KeyCode.E))
        {
            temDoubleJump = true;
            extraJump = extraJumpValue;

            if (audioSource != null && somRecolher != null)
            {
                audioSource.PlayOneShot(somRecolher);
            }

            EncontrarMensagem();

            if (mensagemDoubleJump != null)
            {
                StartCoroutine(MostrarMensagemDoubleJump());
            }

            Destroy(orbPerto);
            orbPerto = null;

            Debug.Log("Double Jump desbloqueado!");
        }

        /*
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }
        */

        if (isGrounded)
        {
            groundTimer = groundGraceTime;
            extraJump = extraJumpValue;
            coyoteJumpUsed = false;
        }
        else
        {
            groundTimer -= Time.deltaTime;
        }

        /*
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (isGrounded || (groundTimer > 0 && !coyoteJumpUsed))
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

                if (!isGrounded)
                    coyoteJumpUsed = true;

                groundTimer = 0;
            }
            else if (temDoubleJump && extraJump > 0)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                extraJump--;
            }
        }
        */
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (isGrounded)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

                if (audioSource != null && somSalto != null)
                {
                    audioSource.PlayOneShot(somSalto);
                }
            }
            else if (temDoubleJump && extraJump > 0)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

                if (audioSource != null && somSalto != null)
                {
                    audioSource.PlayOneShot(somSalto);
                }

                extraJump--;
            }
        }

        // --- SISTEMA DE ATAQUE (Só ataca se tiver a espada e não estiver a animar ataque) ---
        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
        }

        if (temEspada)
        {
            if (timeBtwAttack <= 0f && attackTimer <= 0f)
            {
                if (Input.GetKeyDown(KeyCode.K) && attackPos != null)
                {
                    float duracaoHitbox = Mathf.Max(0.01f, attackHitboxDuration);
                    timeBtwAttack = Mathf.Max(startTimeBtwAttack, Mathf.Max(attackAnimDuration, duracaoHitbox));

                    if (audioSource != null && somEspada != null)
                    {
                        audioSource.PlayOneShot(somEspada, 7f);
                    }

                    attackTimer = attackAnimDuration;
                    attackHitboxTimer = duracaoHitbox;
                    inimigosAtingidosNoAtaque.Clear();

                    AtualizarOrientacao();

                    if (!string.IsNullOrEmpty(attackAnimationName))
                    {
                        currentAnimation = "";
                        ChangeAnimationState(attackAnimationName);
                    }
                }
            }
            else
            {
                timeBtwAttack -= Time.deltaTime;
            }
        }

        if (attackHitboxTimer > 0f)
        {
            attackHitboxTimer -= Time.deltaTime;
            VerificarGolpesDuranteAtaque();
        }

        // Atualizar corações da UI
        for (int i = 0; i < hearts.Length; i++)
        {
            if (i < vida) hearts[i].sprite = fullHeart;
            else hearts[i].sprite = emptyHeart;

            if (i < vidaMax) hearts[i].enabled = true;
            else hearts[i].enabled = false;
        }

        SetAnimation(moveInput);
        // Boss2
        if (externalKnockbackTimer > 0f)
        {
            externalKnockbackTimer -= Time.deltaTime;
            rb.linearVelocity = new Vector2(externalKnockbackVelX, rb.linearVelocity.y);
        }
        else
        {
            rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
        }
    }

    private void VerificarGolpesDuranteAtaque()
    {
        if (attackPos == null) return;

        Collider2D[] enemiesToDamage = Physics2D.OverlapCircleAll(attackPos.position, attackrange, whatIsEnemies);
        for (int i = 0; i < enemiesToDamage.Length; i++)
        {
            Transform colTransform = enemiesToDamage[i].transform;
            if (colTransform == transform || colTransform.IsChildOf(transform))
                continue;

            Transform raizInimigo = ObterRaizInimigo(colTransform);
            if (inimigosAtingidosNoAtaque.Contains(raizInimigo))
                continue;

            inimigosAtingidosNoAtaque.Add(raizInimigo);
            ChamarTakeDamageNaHierarquia(colTransform, damage, transform.position);
        }
    }

    private Transform ObterRaizInimigo(Transform alvo)
    {
        Transform raizInimigo = alvo;
        while (raizInimigo.parent != null && raizInimigo.parent.gameObject.layer == alvo.gameObject.layer)
        {
            raizInimigo = raizInimigo.parent;
        }
        return raizInimigo;
    }

    private void AtualizarOrientacao()
    {
        if (spriteRenderer != null)
        {
            bool flip = aOlharParaDireita;
            if (attackTimer > 0f && inverterAtaqueFlipX)
            {
                flip = !flip;
            }
            spriteRenderer.flipX = flip;
        }

        if (attackPos != null)
        {
            float dirX = aOlharParaDireita ? attackPosX : -attackPosX;
            attackPos.localPosition = new Vector3(dirX, attackPos.localPosition.y, attackPos.localPosition.z);
        }
    }

    void EncontrarMensagem()
    {
        GameObject[] objetos = Resources.FindObjectsOfTypeAll<GameObject>();

        foreach (GameObject obj in objetos)
        {
            if (obj.name == "MensagemDoubleJump" && obj.scene.IsValid())
            {
                mensagemDoubleJump = obj;
                return;
            }
        }

        Debug.LogWarning("MensagemDoubleJump não foi encontrada!");
    }

    IEnumerator MostrarMensagemDoubleJump()
    {
        mensagemDoubleJump.SetActive(true);

        yield return new WaitForSeconds(3f);

        mensagemDoubleJump.SetActive(false);
    }

    private void ChamarTakeDamageNaHierarquia(Transform alvo, int dano, Vector3 origemAtaque)
    {
        Transform atual = alvo;

        while (atual != null)
        {
            MonoBehaviour[] scripts = atual.GetComponents<MonoBehaviour>();

            foreach (MonoBehaviour script in scripts)
            {
                if (script == null) continue;

                var metodoComPos = script.GetType().GetMethod(
                    "TakeDamage",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new System.Type[] { typeof(int), typeof(Vector3?) },
                    null
                );

                if (metodoComPos != null)
                {
                    metodoComPos.Invoke(script, new object[] { dano, (Vector3?)origemAtaque });
                    return;
                }

                var metodoSimples = script.GetType().GetMethod(
                    "TakeDamage",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    new System.Type[] { typeof(int) },
                    null
                );

                if (metodoSimples != null)
                {
                    metodoSimples.Invoke(script, new object[] { dano });
                    return;
                }
            }

            atual = atual.parent;
        }
    }

    private void FixedUpdate()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    // ----------------------- ANIMAÇÃO E DIREÇÃO -------------------------------

    private void SetAnimation(float moveInput)
    {
        if (moveInput > 0.1f)
        {
            aOlharParaDireita = true;
        }
        else if (moveInput < -0.1f)
        {
            aOlharParaDireita = false;
        }

        AtualizarOrientacao();

        // Mantém a animação de ataque enquanto attackTimer estiver ativo
        if (attackTimer > 0f)
        {
            return;
        }

        if (isGrounded)
        {
            if (Mathf.Abs(moveInput) < 0.1f && Mathf.Abs(rb.linearVelocity.x) < 0.1f)
            {
                string idleAnim = temEspada ? "playerIdleSword" : "Walk";
                ChangeAnimationState(idleAnim);
            }
            else
            {
                string runAnim = temEspada ? "playerRunSword" : "playerRun";
                ChangeAnimationState(runAnim);
            }
        }
        else
        {
            if (rb.linearVelocity.y > 0)
            {
                string jumpAnim = temEspada ? "playerJumpSword" : "playerJump";
                ChangeAnimationState(jumpAnim);
            }
            else
            {
                string fallAnim = temEspada ? "playerFallSword" : "playerFall";
                ChangeAnimationState(fallAnim);
            }
        }
    }

    private void ChangeAnimationState(string newAnimation)
    {
        if (currentAnimation == newAnimation) return;

        animator.Play(newAnimation);
        currentAnimation = newAnimation;
    }

    // ----------------------- DANO -------------------------------

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.tag == "Damage")
        {
            vida -= 1;
            TocarSomDano();
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            StartCoroutine(BlinkRed());

            if (vida <= 0)
            {
                Die();
            }
        }
    }

    public void TakeDamage(int dano)
    {
        vida -= dano;
        TocarSomDano();

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);

        StartCoroutine(BlinkRed());

        if (vida <= 0)
        {
            Die();
        }
    }

    private IEnumerator BlinkRed()
    {
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        spriteRenderer.color = Color.white;
    }

    private void TocarSomDano()
    {
        if (audioSource != null && somDano != null)
        {
            audioSource.PlayOneShot(somDano, 1f);

        }
    }

    private void Die()
    {
        StopAllCoroutines();
        spriteRenderer.color = Color.white;
        rb.linearVelocity = Vector2.zero;

        GameOver gameOverAtual = FindAnyObjectByType<GameOver>();

        if (gameOverAtual != null)
        {
            gameOverAtual.MostrarMorte();
        }
        else
        {
            Debug.LogError("Não existe GameOver nesta cena!");
        }

        enabled = false;
    }

    void OnDrawGizmosSelected()
    {
        if (attackPos != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPos.position, attackrange);
        }
    }
}
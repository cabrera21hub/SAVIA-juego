using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class CenizaCompanion : MonoBehaviour
{
    [Header("Seguimiento")]
    public Transform player;
    public float followDistance   = 3.5f;
    public float moveSpeed        = 5f;
    public float teleportDistance = 10f;

    [Header("Salto")]
    public float jumpForce    = 7f;
    public float jumpCooldown = 0.6f;

    private SpriteRenderer    sr;
    private Animator          anim;
    private Rigidbody2D       rb;
    private CapsuleCollider2D col;
    private bool  facingRight = true;
    private float jumpTimer   = 0f;
    private float stuckTimer  = 0f;
    private float lastPosX;

    void Start()
    {
        sr   = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        rb   = GetComponent<Rigidbody2D>();
        col  = GetComponent<CapsuleCollider2D>();

        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        col.size   = new Vector2(0.4f, 0.7f);
        col.offset = Vector2.zero;
        lastPosX   = transform.position.x;

        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        // Ignorar colisiones entre Ceniza y el jugador para que no se bloqueen
        if (player != null)
        {
            foreach (var pc in player.GetComponents<Collider2D>())
                Physics2D.IgnoreCollision(col, pc, true);

            // Teletransportar al lado del jugador al inicio
            transform.position = new Vector3(
                player.position.x - followDistance,
                player.position.y,
                transform.position.z
            );
            rb.velocity = Vector2.zero;
        }
    }

    bool IsGrounded()
    {
        // Caja pequeña justo debajo del colisionador, excluyendo el propio colisionador
        Vector2 center = (Vector2)transform.position + Vector2.down * (col.size.y * 0.5f + 0.08f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(0.3f, 0.08f), 0f);
        foreach (var h in hits)
            if (h != col) return true;
        return false;
    }

    bool LedgeAhead(float dirX)
    {
        Vector2 ahead = (Vector2)transform.position + new Vector2(dirX * 0.45f, -col.size.y * 0.5f);
        return Physics2D.Raycast(ahead, Vector2.down, 1.2f, ~LayerMask.GetMask("Ignore Raycast")).collider != null;
    }

    void TeleportToPlayer()
    {
        bool pr   = !player.GetComponent<SpriteRenderer>().flipX;
        float side = pr ? -1f : 1f;
        transform.position = new Vector3(
            player.position.x + side * followDistance,
            player.position.y,
            transform.position.z);
        rb.velocity = Vector2.zero;
        stuckTimer  = 0f;
        jumpTimer   = 0.3f;
    }

    void Jump()
    {
        rb.velocity = new Vector2(rb.velocity.x, jumpForce);
        jumpTimer   = jumpCooldown;
        stuckTimer  = 0f;
    }

    void FixedUpdate()
    {
        if (player == null) return;

        jumpTimer -= Time.fixedDeltaTime;

        // Teletransporte si está demasiado lejos
        if (Vector2.Distance(transform.position, player.position) > teleportDistance)
        {
            TeleportToPlayer();
            return;
        }

        bool playerRight = !player.GetComponent<SpriteRenderer>().flipX;
        float side    = playerRight ? -1f : 1f;
        float targetX = player.position.x + side * followDistance;
        float distX   = Mathf.Abs(transform.position.x - targetX);
        float dirX    = Mathf.Sign(targetX - transform.position.x);
        bool  grounded = IsGrounded();
        // Verificar también con velocidad Y para confirmar que está en suelo
        bool trulyGrounded = grounded && Mathf.Abs(rb.velocity.y) < 0.5f;

        float vx = 0f;
        if (distX > 0.2f)
        {
            bool safe = LedgeAhead(dirX);
            if (safe || !trulyGrounded)
                vx = dirX * Mathf.Lerp(2f, moveSpeed, Mathf.Clamp01(distX * 0.4f));
        }

        rb.velocity = new Vector2(vx, rb.velocity.y);

        // Saltar si está atascado (no avanza)
        if (distX > 0.3f && trulyGrounded && jumpTimer <= 0f)
        {
            float moved = Mathf.Abs(transform.position.x - lastPosX);
            stuckTimer = (moved < 0.02f) ? stuckTimer + Time.fixedDeltaTime : 0f;
            if (stuckTimer > 0.4f) Jump();
        }

        // Saltar si Ari está en plataforma más alta
        if (trulyGrounded && jumpTimer <= 0f && distX < 4f &&
            player.position.y > transform.position.y + 1.2f)
            Jump();

        lastPosX = transform.position.x;

        if      (vx >  0.05f && !facingRight) { facingRight = true;  sr.flipX = false; }
        else if (vx < -0.05f &&  facingRight) { facingRight = false; sr.flipX = true;  }

        if (anim != null)
            anim.SetFloat("Speed", Mathf.Abs(vx));
    }
}

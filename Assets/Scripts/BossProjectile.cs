
using UnityEngine;

// Enemy bullet (Shooter and Boss). Speed and damage are set by the shooter
// from its stats asset when the bullet is created.
public class BossProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 5f;  // s: removed after this (technical)

    private float life;    // s left before the bullet goes back to the pool
    private Rigidbody2D rb;
    private Vector2 direction = Vector2.left;
    private float speed;
    private int damage;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Setup(Vector2 newDirection, float newSpeed, int newDamage)
    {
        direction = newDirection.normalized;
        speed = newSpeed;
        damage = newDamage;
    }

    // Runs every time the bullet leaves the pool: reset its timer
    void OnEnable()
    {
        life = lifetime;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Pool.Release(gameObject);
    }

    void FixedUpdate()
    {
        rb.linearVelocity = direction * speed;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Health playerHealth = other.GetComponent<Health>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage);
            Pool.Release(gameObject);   // back to the pool, not Destroy
        }
        else if (other.CompareTag("Ground") ||
                 other.gameObject.layer == LayerMask.NameToLayer("Walls"))
        {
            // Ground or a wall (Walls layer) stops the bullet
            Pool.Release(gameObject);   // back to the pool, not Destroy
        }
    }
}

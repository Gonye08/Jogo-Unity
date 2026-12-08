using UnityEngine;

public class Enemy3Projectile : MonoBehaviour
{
    private Vector2 direction = Vector2.right;
    private float speed = 9f;
    private int damage = 1;
    private Transform owner;

    public void Initialize(Vector2 dir, float moveSpeed, int dmg, float lifeTime, Transform ownerTransform)
    {
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        speed = moveSpeed;
        damage = dmg;
        owner = ownerTransform;
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        /*
        if (other == null || other.isTrigger) return;
        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner))) return;

        if (other.CompareTag("Player"))
        {
            other.gameObject.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }

        Destroy(gameObject);
        */
        if (other == null) return;

        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner)))
            return;

        if (other.CompareTag("Player"))
        {
            other.SendMessageUpwards("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger)
        {
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null || collision.collider == null) return;
        if (owner != null && (collision.collider.transform == owner || collision.collider.transform.IsChildOf(owner))) return;

        if (collision.collider.CompareTag("Player"))
        {
            collision.collider.gameObject.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }

        Destroy(gameObject);
    }
}
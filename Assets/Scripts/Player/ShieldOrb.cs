using UnityEngine;

public class ShieldOrb : MonoBehaviour
{
    private PlayerShield owner;
    private int damage;
    private bool spent;

    public void Initialize(PlayerShield shieldOwner, int orbDamage)
    {
        owner = shieldOwner;
        damage = Mathf.Max(1, orbDamage);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (spent || owner == null || other.transform == owner.transform || other.transform.IsChildOf(owner.transform))
            return;

        EnemyHealth enemy = other.GetComponent<EnemyHealth>();
        if (enemy == null)
            enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy == null)
            return;

        spent = true;
        enemy.TakeDamage(damage);
        owner.RemoveOrb(this);
        Destroy(gameObject);
    }
}

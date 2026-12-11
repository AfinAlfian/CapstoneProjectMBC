using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class PlayerAttack : MonoBehaviour
{
    [Header("Melee Attack")]
    [Min(0.01f)] public float attackInterval = 0.5f;
    [Min(0.1f)] public float meleeRange = 1.5f;
    [Range(0f, 360f)] public float meleeAngle = 100f;
    [Min(1)] public int meleeDamage = 1;
    [Min(0f)] public float parryWindow = 0.2f;
    public UnityEvent OnParrySucceeded = new UnityEvent();

    private Camera aimCamera;
    private Animator anim;
    private float nextAttackTime;
    private float parryWindowEndTime;
    private bool hasParriedDuringWindow;
    private float attackSpeedBonus;
    private int damageBonus;
    private Vector2 lastAimDirection = Vector2.right;

    private void Start()
    {
        aimCamera = Camera.main;
        anim = GetComponent<Animator>();
        if (aimCamera == null)
        {
            Debug.LogError("PlayerAttack requires a camera tagged MainCamera.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !TryGetAimDirection(out Vector2 direction))
            return;

        lastAimDirection = direction;
        if (!Input.GetMouseButtonDown(0) || Time.time < nextAttackTime)
            return;

        parryWindowEndTime = Time.time + Mathf.Max(0f, parryWindow);
        hasParriedDuringWindow = false;
        if (anim != null)
            anim.SetTrigger("Attack");
        PerformMeleeAttack(direction);
        nextAttackTime = Time.time + GetAttackInterval();
    }

    public void UpgradeAttackSpeed(float increase)
    {
        attackSpeedBonus += Mathf.Max(0f, increase);
    }

    public void UpgradeDamage(int increase)
    {
        damageBonus += Mathf.Max(0, increase);
    }

    public void DowngradeAttackSpeed(float decrease)
    {
        attackSpeedBonus = Mathf.Max(0f, attackSpeedBonus - Mathf.Max(0f, decrease));
    }

    public void DowngradeDamage(int decrease)
    {
        damageBonus = Mathf.Max(0, damageBonus - Mathf.Max(0, decrease));
    }

    public bool TryParryEnemyAttack(Transform attacker)
    {
        if (attacker == null || Time.time >= parryWindowEndTime)
            return false;

        Vector2 directionToAttacker = (Vector2)attacker.position - (Vector2)transform.position;
        if (directionToAttacker.sqrMagnitude > 0f &&
            Vector2.Angle(lastAimDirection, directionToAttacker) > meleeAngle * 0.5f)
            return false;

        if (!hasParriedDuringWindow)
        {
            hasParriedDuringWindow = true;
            OnParrySucceeded?.Invoke();
        }
        return true;
    }

    private bool TryGetAimDirection(out Vector2 direction)
    {
        direction = Vector2.zero;
        if (aimCamera == null)
            return false;

        Ray mouseRay = aimCamera.ScreenPointToRay(Input.mousePosition);
        Plane aimPlane = new Plane(Vector3.forward, transform.position);
        if (!aimPlane.Raycast(mouseRay, out float distance))
            return false;

        direction = ((Vector2)mouseRay.GetPoint(distance) - (Vector2)transform.position).normalized;
        return direction != Vector2.zero;
    }

    private void PerformMeleeAttack(Vector2 direction)
    {
        Collider2D[] targets = Physics2D.OverlapCircleAll(transform.position, meleeRange);
        HashSet<EnemyHealth> damagedEnemies = new HashSet<EnemyHealth>();
        float aimAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        int damage = Mathf.Max(1, meleeDamage + damageBonus);

        foreach (Collider2D target in targets)
        {
            EnemyHealth enemy = target.GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.IsDead || !damagedEnemies.Add(enemy))
                continue;

            Vector2 toEnemy = (Vector2)enemy.transform.position - (Vector2)transform.position;
            float enemyAngle = Mathf.Atan2(toEnemy.y, toEnemy.x) * Mathf.Rad2Deg;
            if (toEnemy.sqrMagnitude > 0f &&
                Mathf.Abs(Mathf.DeltaAngle(aimAngle, enemyAngle)) > meleeAngle * 0.5f)
                continue;

            enemy.TakeDamage(damage);
        }
    }

    private float GetAttackInterval()
    {
        return Mathf.Max(0.05f, attackInterval / (1f + attackSpeedBonus));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeRange);

        Vector3 origin = transform.position;
        float aimAngle = Mathf.Atan2(lastAimDirection.y, lastAimDirection.x) * Mathf.Rad2Deg;
        float halfAngle = meleeAngle * 0.5f;
        Vector3 startDirection = Quaternion.Euler(0f, 0f, aimAngle - halfAngle) * Vector3.right;
        Vector3 endDirection = Quaternion.Euler(0f, 0f, aimAngle + halfAngle) * Vector3.right;
        Gizmos.DrawLine(origin, origin + startDirection * meleeRange);
        Gizmos.DrawLine(origin, origin + endDirection * meleeRange);
    }
}

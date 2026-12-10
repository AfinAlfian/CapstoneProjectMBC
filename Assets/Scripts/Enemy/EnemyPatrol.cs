using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyPatrol : EnemyMovement
{
    [Min(0f)]
    public float speed = 2f;

    protected override void Awake()
    {
        base.Awake();
        moveSpeed = speed;
    }
}
using UnityEngine;
using System;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 3;
    private int currentHealth;

    public HeartUI heartUI;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;

    public event Action<int, int> OnHealthChanged;
    public event Action OnPlayerDied;

    private bool isDead = false;
    private bool isInvincible = false;

    private PlayerMovement movement;
    private PlayerAttack playerAttack;
    private Animator anim;
    private Rigidbody2D rb;

    [Header("Effect")]
    public float invincibleTime = 1f;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        playerAttack = GetComponent<PlayerAttack>();
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        currentHealth = maxHealth;

        if (heartUI != null)
            heartUI.UpdateHearts(currentHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int damage)
    {
        if (isDead || isInvincible) return;

        currentHealth -= damage;

        if (currentHealth < 0)
            currentHealth = 0;

        if (heartUI != null)
            heartUI.UpdateHearts(currentHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (SoundManager.instance != null)
            SoundManager.instance.PlaySound(SoundManager.instance.hitSound);

        if (currentHealth <= 0)
        {
            StartCoroutine(Die());
        }
        else
        {
            if (anim != null)
                anim.SetTrigger("Hit");
            StartCoroutine(Invincible());
        }
    }

    public bool TryParryEnemyAttack(Transform attacker)
    {
        return playerAttack != null && playerAttack.TryParryEnemyAttack(attacker);
    }

    public void IncreaseMaxHealth(int amount)
    {
        if (isDead || amount <= 0)
            return;

        maxHealth += amount;
        currentHealth += amount;
        if (heartUI != null)
            heartUI.UpdateHearts(currentHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void DecreaseMaxHealth(int amount)
    {
        if (amount <= 0)
            return;

        maxHealth = Mathf.Max(1, maxHealth - amount);
        currentHealth = Mathf.Min(currentHealth, maxHealth);
        if (heartUI != null)
            heartUI.UpdateHearts(currentHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    IEnumerator Invincible()
    {
        isInvincible = true;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();

        for (int i = 0; i < 5; i++)
        {
            sr.enabled = false;
            yield return new WaitForSeconds(0.1f);
            sr.enabled = true;
            yield return new WaitForSeconds(0.1f);
        }

        isInvincible = false;
    }

    IEnumerator Die()
    {
        isDead = true;
        OnPlayerDied?.Invoke();

        // stop control
        if (movement != null)
            movement.enabled = false;
        if (playerAttack != null)
            playerAttack.enabled = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        // animasi mati
        if (anim != null)
            anim.SetTrigger("Die");

        yield return new WaitForSeconds(1.5f);

        if (GameOverUI.instance != null)
        {
            GameOverUI.instance.Show(this);
        }
        else
        {
            Time.timeScale = 0f;
        }
    }

    public void RespawnFromGameOver()
    {
        // teleport ke checkpoint
        if (GameManager.instance != null)
        {
            GameManager.instance.RespawnPlayer(gameObject);
        }

        // reset health
        currentHealth = maxHealth;

        if (heartUI != null)
            heartUI.UpdateHearts(currentHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        isDead = false;

        // reset velocity
        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        // aktifkan control lagi
        if (movement != null)
            movement.enabled = true;
        if (playerAttack != null)
            playerAttack.enabled = true;
    }
}
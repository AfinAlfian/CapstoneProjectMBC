using UnityEngine;

public class PowerUpDrop : MonoBehaviour
{
    private PowerUpManager manager;
    private bool isBossDrop;
    private bool opened;

    public void Initialize(PowerUpManager powerUpManager, bool bossDrop)
    {
        manager = powerUpManager;
        isBossDrop = bossDrop;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        GameObject otherObject = other.attachedRigidbody != null
            ? other.attachedRigidbody.gameObject
            : other.gameObject;

        if (opened || (!otherObject.CompareTag("Player") && !other.CompareTag("Player")))
            return;

        if (manager == null)
        {
            Debug.LogError("PowerUpDrop has no PowerUpManager.", this);
            return;
        }

        opened = manager.OpenChoice(this, isBossDrop);
    }

    public void Consume()
    {
        Destroy(gameObject);
    }
}

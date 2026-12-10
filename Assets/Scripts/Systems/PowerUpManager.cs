using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public enum PowerUpChoice
{
    MoveSpeed,
    FireRate,
    ProjectileSpeed,
    ProjectileDamage,
    Shield,
    Health
}

public class PowerUpManager : MonoBehaviour
{
    private static Sprite defaultBoxSprite;
    private static readonly PowerUpChoice[] PowerUpChoices =
    {
        PowerUpChoice.MoveSpeed,
        PowerUpChoice.FireRate,
        PowerUpChoice.ProjectileSpeed,
        PowerUpChoice.ProjectileDamage,
        PowerUpChoice.Shield,
        PowerUpChoice.Health
    };

    private static readonly ProjectileType[] ProjectileChoices =
    {
        ProjectileType.Shotgun,
        ProjectileType.TripleBarrel,
        ProjectileType.Laser,
        ProjectileType.Boomerang,
        ProjectileType.HalfCircleShot
    };

    public static PowerUpManager Instance { get; private set; }

    [Header("Enemy Drops")]
    [Range(0f, 100f)] public float regularEnemyDropChance = 30f;
    public Sprite boxSprite;
    public Vector3 boxScale = Vector3.one;
    [Min(0.1f)] public float boxPickupRadius = 0.6f;

    [Header("Power-up Values")]
    [Min(0f)] public float moveSpeedIncrease = 1f;
    [Min(0f)] public float attackIntervalReduction = 0.1f;
    [Min(0f)] public float projectileSpeedIncrease = 2f;
    [Min(0)] public int projectileDamageIncrease = 1;
    [FormerlySerializedAs("healthRestoreAmount")]
    [Min(1)]
    public int healthIncreaseAmount = 1;

    [Header("Shield Settings")]
    [Min(1)] public int shieldMaxOrbs = 5;
    [Min(1)] public int shieldDamage = 1;
    [Min(0.1f)] public float shieldOrbitRadius = 1.2f;
    public float shieldOrbitSpeed = 100f;
    [Min(0.1f)] public float shieldOrbScale = 0.35f;
    [Min(0.05f)] public float shieldOrbHitRadius = 0.25f;
    public Sprite shieldSprite;

    [Header("Card Artwork")]
    public Sprite selectionPanelSprite;
    public Sprite powerUpCardSprite;
    public Sprite projectileCardSprite;
    public Sprite[] powerUpIcons = new Sprite[6];
    public Sprite[] projectileIcons = new Sprite[5];
    public Font cardFont;
    public Color panelColor = new Color(0.06f, 0.08f, 0.14f, 0.96f);
    public Color cardTextColor = Color.white;
    public Color powerUpCardColor = new Color(0.14f, 0.22f, 0.34f, 1f);
    public Color projectileCardColor = new Color(0.28f, 0.16f, 0.34f, 1f);
    public Vector2 selectionPanelSize = new Vector2(1100f, 470f);
    public Vector2 choiceCardSize = new Vector2(285f, 300f);

    private PowerUpDrop activeDrop;
    private GameObject selectionCanvas;
    private GameObject createdEventSystem;
    private float previousTimeScale = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Only one PowerUpManager can be active in a scene.", this);
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (selectionCanvas != null)
            Destroy(selectionCanvas);
        if (createdEventSystem != null)
            Destroy(createdEventSystem);

        if (activeDrop != null)
            Time.timeScale = previousTimeScale;
        if (Instance == this)
            Instance = null;
    }

    public void DropFromEnemy(Vector3 position, bool isBoss)
    {
        if (!isBoss && UnityEngine.Random.Range(0f, 100f) >= Mathf.Clamp(regularEnemyDropChance, 0f, 100f))
            return;

        GameObject box = new GameObject(isBoss ? "Boss Projectile Reward Box" : "Power-up Reward Box");
        box.transform.position = position;
        box.transform.localScale = boxScale;

        SpriteRenderer spriteRenderer = box.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = boxSprite != null ? boxSprite : CreateDefaultBoxSprite();
        spriteRenderer.sortingOrder = 10;

        CircleCollider2D pickupCollider = box.AddComponent<CircleCollider2D>();
        pickupCollider.isTrigger = true;
        pickupCollider.radius = boxPickupRadius;

        PowerUpDrop drop = box.AddComponent<PowerUpDrop>();
        drop.Initialize(this, isBoss);
    }

    public bool OpenChoice(PowerUpDrop drop, bool isBoss)
    {
        if (drop == null || selectionCanvas != null)
            return false;

        activeDrop = drop;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        UIManager uiManager = FindFirstObjectByType<UIManager>();
        if (uiManager != null)
            uiManager.SetExitHUDButtonActive(false);

        EnsureEventSystem();
        BuildSelectionUI(isBoss);
        return true;
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current == null)
        {
            createdEventSystem = new GameObject(
                "Power-up EventSystem",
                typeof(EventSystem),
                typeof(StandaloneInputModule)
            );
            return;
        }

        if (EventSystem.current.GetComponent<BaseInputModule>() == null)
            EventSystem.current.gameObject.AddComponent<StandaloneInputModule>();
    }

    private void BuildSelectionUI(bool isBoss)
    {
        GameObject canvasObject = new GameObject(
            "Power-up Choice Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );
        selectionCanvas = canvasObject;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image panel = CreateImage("Selection Panel", canvasObject.transform, selectionPanelSprite, panelColor);
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = selectionPanelSize;
        if (selectionPanelSprite != null)
            panel.color = Color.white;

        string title = isBoss ? "PILIH JENIS PROYEKTIL" : "PILIH POWER UP";
        CreateText(
            "Selection Title",
            panel.transform,
            title,
            34,
            TextAnchor.MiddleCenter,
            new Vector2(0f, -24f),
            new Vector2(selectionPanelSize.x - 40f, 64f),
            true
        );

        if (isBoss)
            BuildProjectileCards(panel.transform);
        else
            BuildPowerUpCards(panel.transform);

        BuildDiscardButton(panel.transform);
    }

    private void BuildDiscardButton(Transform parent)
    {
        GameObject buttonObject = new GameObject(
            "Discard Button",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -202f);
        rect.sizeDelta = new Vector2(220f, 44f);

        Image bg = buttonObject.GetComponent<Image>();
        bg.color = new Color(0.55f, 0.16f, 0.16f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(DiscardSelection);
        buttonObject.SetActive(true);

        CreateText(
            "Discard Label",
            buttonObject.transform,
            "DISCARD",
            22,
            TextAnchor.MiddleCenter,
            Vector2.zero,
            new Vector2(200f, 40f),
            true
        );
    }

    public void DiscardSelection()
    {
        FinishSelection();
    }

    public void ForceCloseSelection(bool restoreTimeScale = false)
    {
        activeDrop = null;
        if (selectionCanvas != null)
            Destroy(selectionCanvas);
        selectionCanvas = null;

        if (createdEventSystem != null)
            Destroy(createdEventSystem);
        createdEventSystem = null;

        if (restoreTimeScale)
            Time.timeScale = previousTimeScale;
    }

    private void BuildPowerUpCards(Transform parent)
    {
        PowerUpChoice[] choices = PickRandom(PowerUpChoices, 3);
        for (int i = 0; i < choices.Length; i++)
        {
            PowerUpChoice choice = choices[i];
            CreateChoiceCard(
                parent,
                i,
                choices.Length,
                powerUpCardSprite,
                powerUpCardColor,
                GetPowerUpIcon(choice),
                GetPowerUpName(choice),
                GetPowerUpDescription(choice),
                () => SelectPowerUp(choice)
            );
        }
    }

    private void BuildProjectileCards(Transform parent)
    {
        ProjectileType[] choices = PickRandom(ProjectileChoices, 2);
        for (int i = 0; i < choices.Length; i++)
        {
            ProjectileType choice = choices[i];
            CreateChoiceCard(
                parent,
                i,
                choices.Length,
                projectileCardSprite,
                projectileCardColor,
                GetProjectileIcon(choice),
                GetProjectileName(choice),
                GetProjectileDescription(choice),
                () => SelectProjectile(choice)
            );
        }
    }

    private void CreateChoiceCard(
        Transform parent,
        int index,
        int count,
        Sprite cardSprite,
        Color fallbackColor,
        Sprite icon,
        string title,
        string description,
        Action onSelect)
    {
        GameObject cardObject = new GameObject(
            title + " Card",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button)
        );
        RectTransform cardRect = cardObject.GetComponent<RectTransform>();
        cardRect.SetParent(parent, false);
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);

        float gap = 22f;
        float totalWidth = count * choiceCardSize.x + (count - 1) * gap;
        float firstCenter = -totalWidth * 0.5f + choiceCardSize.x * 0.5f;
        cardRect.anchoredPosition = new Vector2(firstCenter + index * (choiceCardSize.x + gap), -18f);
        cardRect.sizeDelta = choiceCardSize;

        Image background = cardObject.GetComponent<Image>();
        background.sprite = cardSprite;
        background.color = cardSprite != null ? Color.white : fallbackColor;

        Button button = cardObject.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => onSelect());

        Image iconImage = CreateImage("Card Icon", cardObject.transform, icon, Color.white);
        RectTransform iconRect = iconImage.rectTransform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(0f, 61f);
        iconRect.sizeDelta = new Vector2(92f, 92f);
        iconImage.enabled = icon != null;
        iconImage.raycastTarget = false;

        CreateText(
            "Card Title",
            cardObject.transform,
            title,
            23,
            TextAnchor.MiddleCenter,
            new Vector2(0f, -17f),
            new Vector2(choiceCardSize.x - 20f, 48f),
            true
        );
        CreateText(
            "Card Description",
            cardObject.transform,
            description,
            17,
            TextAnchor.UpperCenter,
            new Vector2(0f, -91f),
            new Vector2(choiceCardSize.x - 28f, 90f),
            false
        );
    }

    private Image CreateImage(string objectName, Transform parent, Sprite sprite, Color color)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text CreateText(
        string objectName,
        Transform parent,
        string value,
        int fontSize,
        TextAnchor alignment,
        Vector2 position,
        Vector2 size,
        bool bold)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = textObject.GetComponent<Text>();
        text.text = value;
        text.font = cardFont != null ? cardFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = cardTextColor;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private void SelectPowerUp(PowerUpChoice choice)
    {
        bool applied;
        switch (choice)
        {
            case PowerUpChoice.MoveSpeed:
                PlayerMovement movement = GetComponent<PlayerMovement>();
                if (movement == null)
                {
                    Debug.LogError("Power-up selection requires PlayerMovement on the player.", this);
                    return;
                }
                movement.IncreaseMoveSpeed(moveSpeedIncrease);
                applied = true;
                break;

            case PowerUpChoice.FireRate:
            case PowerUpChoice.ProjectileSpeed:
            case PowerUpChoice.ProjectileDamage:
                PlayerAttack attack = GetComponent<PlayerAttack>();
                if (attack == null)
                {
                    Debug.LogError("Power-up selection requires PlayerAttack on the player.", this);
                    return;
                }

                if (choice == PowerUpChoice.FireRate)
                    attack.UpgradeFireRate(attackIntervalReduction);
                else if (choice == PowerUpChoice.ProjectileSpeed)
                    attack.UpgradeProjectileSpeed(projectileSpeedIncrease);
                else
                    attack.UpgradeProjectileDamage(projectileDamageIncrease);
                applied = true;
                break;

            case PowerUpChoice.Shield:
                PlayerShield shield = GetComponent<PlayerShield>();
                if (shield == null)
                    shield = gameObject.AddComponent<PlayerShield>();
                shield.Configure(
                    shieldMaxOrbs,
                    shieldDamage,
                    shieldOrbitRadius,
                    shieldOrbitSpeed,
                    shieldOrbScale,
                    shieldOrbHitRadius,
                    shieldSprite
                );
                shield.Refill();
                applied = true;
                break;

            case PowerUpChoice.Health:
                PlayerHealth health = GetComponent<PlayerHealth>();
                if (health == null)
                {
                    Debug.LogError("Health power-up selection requires PlayerHealth on the player.", this);
                    return;
                }
                health.IncreaseMaxHealth(Mathf.Max(1, healthIncreaseAmount));
                applied = true;
                break;

            default:
                Debug.LogError("Unsupported power-up selection.", this);
                return;
        }

        if (applied)
            FinishSelection();
    }

    private void SelectProjectile(ProjectileType choice)
    {
        PlayerAttack attack = GetComponent<PlayerAttack>();
        if (attack == null)
        {
            Debug.LogError("Projectile selection requires PlayerAttack on the player.", this);
            return;
        }

        attack.SetProjectileType(choice);
        FinishSelection();
    }

    private void FinishSelection()
    {
        if (activeDrop != null)
            activeDrop.Consume();

        activeDrop = null;
        if (selectionCanvas != null)
            Destroy(selectionCanvas);
        selectionCanvas = null;

        if (createdEventSystem != null)
            Destroy(createdEventSystem);
        createdEventSystem = null;

        UIManager uiManager = FindFirstObjectByType<UIManager>();
        if (uiManager != null)
            uiManager.SetExitHUDButtonActive(true);

        Time.timeScale = previousTimeScale;
    }

    private Sprite GetPowerUpIcon(PowerUpChoice choice)
    {
        int index = (int)choice;
        return powerUpIcons != null && index < powerUpIcons.Length ? powerUpIcons[index] : null;
    }

    private Sprite GetProjectileIcon(ProjectileType type)
    {
        int index = (int)type - 1;
        return projectileIcons != null && index >= 0 && index < projectileIcons.Length
            ? projectileIcons[index]
            : null;
    }

    private string GetPowerUpName(PowerUpChoice choice)
    {
        switch (choice)
        {
            case PowerUpChoice.MoveSpeed: return "Kecepatan Gerak";
            case PowerUpChoice.FireRate: return "Jeda Tembakan";
            case PowerUpChoice.ProjectileSpeed: return "Kecepatan Proyektil";
            case PowerUpChoice.ProjectileDamage: return "Damage Proyektil";
            case PowerUpChoice.Shield: return "Shield";
            case PowerUpChoice.Health: return "Tambah Health";
            default: return choice.ToString();
        }
    }

    private string GetPowerUpDescription(PowerUpChoice choice)
    {
        switch (choice)
        {
            case PowerUpChoice.MoveSpeed:
                return "Kecepatan gerak +" + moveSpeedIncrease.ToString("0.##");
            case PowerUpChoice.FireRate:
                return "Jeda tembakan -" + attackIntervalReduction.ToString("0.##") + " detik";
            case PowerUpChoice.ProjectileSpeed:
                return "Kecepatan proyektil +" + projectileSpeedIncrease.ToString("0.##");
            case PowerUpChoice.ProjectileDamage:
                return "Damage proyektil +" + projectileDamageIncrease;
            case PowerUpChoice.Shield:
                return "Isi shield hingga " + Mathf.Max(1, shieldMaxOrbs) + " orb";
            case PowerUpChoice.Health:
                return "Max health dan health +" + Mathf.Max(1, healthIncreaseAmount);
            default:
                return string.Empty;
        }
    }

    private string GetProjectileName(ProjectileType type)
    {
        switch (type)
        {
            case ProjectileType.Shotgun: return "Shotgun";
            case ProjectileType.TripleBarrel: return "Triple Barrel";
            case ProjectileType.Laser: return "Laser";
            case ProjectileType.Boomerang: return "Boomerang";
            case ProjectileType.HalfCircleShot: return "Half-Circle Shot 180°";
            default: return type.ToString();
        }
    }

    private string GetProjectileDescription(ProjectileType type)
    {
        switch (type)
        {
            case ProjectileType.Shotgun: return "Menembakkan 5 proyektil menyebar dengan jarak dekat.";
            case ProjectileType.TripleBarrel: return "Menembakkan 3 proyektil sejajar sekaligus.";
            case ProjectileType.Laser: return "Laser terus menyala dan memberi damage berkala.";
            case ProjectileType.Boomerang: return "Proyektil melaju lalu kembali ke player.";
            case ProjectileType.HalfCircleShot: return "Menembakkan proyektil ke arah depan dalam 180°.";
            default: return string.Empty;
        }
    }

    private static T[] PickRandom<T>(T[] available, int count)
    {
        List<T> pool = new List<T>(available);
        int resultCount = Mathf.Min(count, pool.Count);
        T[] result = new T[resultCount];

        for (int i = 0; i < resultCount; i++)
        {
            int selectedIndex = UnityEngine.Random.Range(i, pool.Count);
            T selected = pool[selectedIndex];
            pool[selectedIndex] = pool[i];
            pool[i] = selected;
            result[i] = pool[i];
        }

        return result;
    }

    private static Sprite CreateDefaultBoxSprite()
    {
        if (defaultBoxSprite != null)
            return defaultBoxSprite;

        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Default Reward Box";
        texture.filterMode = FilterMode.Point;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool border = x < 3 || y < 3 || x >= size - 3 || y >= size - 3;
                bool cross = (x >= 13 && x <= 18) || (y >= 13 && y <= 18);
                texture.SetPixel(x, y, border
                    ? new Color(0.28f, 0.12f, 0.04f)
                    : cross ? new Color(0.65f, 0.36f, 0.1f) : new Color(0.48f, 0.25f, 0.08f));
            }
        }

        texture.Apply();
        defaultBoxSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return defaultBoxSprite;
    }
}

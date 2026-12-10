using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public enum PowerUpChoice
{
    MovementSpeed,
    AttackSpeed,
    DamageIncrease,
    HPIncrease
}

public class PowerUpManager : MonoBehaviour
{
    private static Sprite defaultBoxSprite;
    private static readonly PowerUpChoice[] PowerUpChoices =
    {
        PowerUpChoice.MovementSpeed,
        PowerUpChoice.AttackSpeed,
        PowerUpChoice.DamageIncrease,
        PowerUpChoice.HPIncrease
    };

    public static PowerUpManager Instance { get; private set; }

    [Header("Enemy Drops")]
    public bool allowEnemyRewardDrops = true;
    [Range(0f, 100f)] public float regularEnemyDropChance = 30f;
    public Sprite boxSprite;
    public Vector3 boxScale = Vector3.one;
    [Min(0.1f)] public float boxPickupRadius = 0.6f;

    [Header("Power-up Values")]
    [Min(0f)] public float moveSpeedIncrease = 1f;
    [Min(0f)] public float attackSpeedIncrease = 0.2f;
    [Min(0)] public int meleeDamageIncrease = 1;
    [FormerlySerializedAs("healthRestoreAmount")]
    [Min(1)]
    public int healthIncreaseAmount = 1;

    [Header("Card Artwork")]
    public Sprite selectionPanelSprite;
    public Sprite powerUpCardSprite;
    public Sprite[] powerUpIcons = new Sprite[4];
    public Font cardFont;
    public Color panelColor = new Color(0.06f, 0.08f, 0.14f, 0.96f);
    public Color cardTextColor = Color.white;
    public Color powerUpCardColor = new Color(0.14f, 0.22f, 0.34f, 1f);
    public Vector2 selectionPanelSize = new Vector2(1100f, 470f);
    public Vector2 choiceCardSize = new Vector2(285f, 300f);

    private PowerUpDrop activeDrop;
    private GameObject selectionCanvas;
    private GameObject inventoryCanvas;
    private GameObject createdEventSystem;
    private readonly List<PowerUpChoice> ownedPowerUps = new List<PowerUpChoice>();
    private Action selectionCompletedCallback;
    private float previousTimeScale = 1f;

    public IReadOnlyList<PowerUpChoice> OwnedPowerUps => ownedPowerUps;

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
        bool wasSelecting = selectionCanvas != null;
        if (selectionCanvas != null)
            Destroy(selectionCanvas);
        if (inventoryCanvas != null)
            Destroy(inventoryCanvas);
        if (createdEventSystem != null)
            Destroy(createdEventSystem);

        if (wasSelecting)
            Time.timeScale = previousTimeScale;
        if (Instance == this)
            Instance = null;
    }

    public void DropFromEnemy(Vector3 position, bool isBoss)
    {
        if (!allowEnemyRewardDrops)
            return;

        if (!isBoss && UnityEngine.Random.Range(0f, 100f) >= Mathf.Clamp(regularEnemyDropChance, 0f, 100f))
            return;

        GameObject box = new GameObject(isBoss ? "Boss Power-up Reward Box" : "Power-up Reward Box");
        box.transform.position = position;
        box.transform.localScale = boxScale;

        SpriteRenderer spriteRenderer = box.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = boxSprite != null ? boxSprite : CreateDefaultBoxSprite();
        spriteRenderer.sortingOrder = 10;

        CircleCollider2D pickupCollider = box.AddComponent<CircleCollider2D>();
        pickupCollider.isTrigger = true;
        pickupCollider.radius = boxPickupRadius;

        PowerUpDrop drop = box.AddComponent<PowerUpDrop>();
        drop.Initialize(this);
    }

    public bool OpenChoice(PowerUpDrop drop)
    {
        return OpenSelection(drop, null);
    }

    public bool OpenRoundChoice(Action onCompleted)
    {
        if (onCompleted == null)
            return false;

        return OpenSelection(null, onCompleted);
    }

    private bool OpenSelection(PowerUpDrop drop, Action onCompleted)
    {
        if (selectionCanvas != null || (drop == null && onCompleted == null))
            return false;

        activeDrop = drop;
        selectionCompletedCallback = onCompleted;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        UIManager uiManager = FindFirstObjectByType<UIManager>();
        if (uiManager != null)
            uiManager.SetExitHUDButtonActive(false);

        EnsureEventSystem();
        BuildSelectionUI();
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

    private void BuildSelectionUI()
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

        string title = "PILIH POWER UP";
        CreateText(
            "Selection Title",
            panel.transform,
            title,
            34,
            TextAnchor.MiddleCenter,
            new Vector2(0f, 190f),
            new Vector2(selectionPanelSize.x - 40f, 64f),
            true
        );

        BuildPowerUpCards(panel.transform);

        BuildDiscardButton(panel.transform);
    }

    private void BuildDiscardButton(Transform parent)
    {
        CreateActionButton(
            "Skip Reward Button",
            "LEWATI",
            parent,
            new Vector2(-130f, -202f),
            new Vector2(220f, 44f),
            new Color(0.55f, 0.16f, 0.16f, 1f),
            DiscardSelection);

        CreateActionButton(
            "Discard Owned Power-up Button",
            "BUANG MILIK",
            parent,
            new Vector2(130f, -202f),
            new Vector2(220f, 44f),
            new Color(0.3f, 0.22f, 0.4f, 1f),
            OpenOwnedPowerUpDiscard);
    }

    private void OpenOwnedPowerUpDiscard()
    {
        if (selectionCanvas == null || inventoryCanvas != null)
            return;

        inventoryCanvas = new GameObject(
            "Owned Power-up Discard Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = inventoryCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110;

        CanvasScaler scaler = inventoryCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image backdrop = CreateImage("Owned Power-up Backdrop", inventoryCanvas.transform, null, new Color(0f, 0f, 0f, 0.55f));
        backdrop.raycastTarget = true;
        RectTransform backdropRect = backdrop.rectTransform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        Image panel = CreateImage("Owned Power-up Panel", inventoryCanvas.transform, selectionPanelSprite, panelColor);
        panel.raycastTarget = true;
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = selectionPanelSize;
        if (selectionPanelSprite != null)
            panel.color = Color.white;

        CreateText(
            "Owned Power-up Title",
            panel.transform,
            "BUANG POWER UP",
            34,
            TextAnchor.MiddleCenter,
            new Vector2(0f, 160f),
            new Vector2(selectionPanelSize.x - 40f, 64f),
            true);

        int row = 0;
        for (int i = 0; i < PowerUpChoices.Length; i++)
        {
            PowerUpChoice choice = PowerUpChoices[i];
            int count = ownedPowerUps.FindAll(item => item == choice).Count;
            if (count == 0)
                continue;

            string label = $"{GetPowerUpName(choice)} x{count}";
            CreateActionButton(
                label + " Discard Button",
                label + " - " + GetPowerUpDescription(choice),
                panel.transform,
                new Vector2(0f, 95f - row * 68f),
                new Vector2(selectionPanelSize.x - 100f, 56f),
                powerUpCardColor,
                () => RemoveOwnedPowerUp(choice));
            row++;
        }

        if (row == 0)
        {
            CreateText(
                "Empty Inventory Text",
                panel.transform,
                "Tidak ada power-up yang dimiliki.",
                24,
                TextAnchor.MiddleCenter,
                new Vector2(0f, 5f),
                new Vector2(selectionPanelSize.x - 80f, 60f),
                false);
        }

        CreateActionButton(
            "Return To Reward Button",
            "KEMBALI",
            panel.transform,
            new Vector2(0f, -202f),
            new Vector2(220f, 44f),
            new Color(0.2f, 0.35f, 0.5f, 1f),
            CloseOwnedPowerUpDiscard);
    }

    private void CreateActionButton(
        string objectName,
        string label,
        Transform parent,
        Vector2 position,
        Vector2 size,
        Color color,
        Action onClick)
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image background = buttonObject.GetComponent<Image>();
        background.color = color;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(() => onClick());

        CreateText(
            "Button Label",
            buttonObject.transform,
            label,
            20,
            TextAnchor.MiddleCenter,
            Vector2.zero,
            size - new Vector2(16f, 4f),
            true);
    }

    private void CloseOwnedPowerUpDiscard()
    {
        if (inventoryCanvas != null)
            Destroy(inventoryCanvas);
        inventoryCanvas = null;
    }

    private void RemoveOwnedPowerUp(PowerUpChoice choice)
    {
        if (!ownedPowerUps.Contains(choice))
            return;

        switch (choice)
        {
            case PowerUpChoice.MovementSpeed:
                PlayerMovement movement = GetComponent<PlayerMovement>();
                if (movement == null)
                {
                    Debug.LogError("Removing this power-up requires PlayerMovement on the player.", this);
                    return;
                }
                movement.DecreaseMoveSpeed(moveSpeedIncrease);
                break;

            case PowerUpChoice.AttackSpeed:
            case PowerUpChoice.DamageIncrease:
                PlayerAttack attack = GetComponent<PlayerAttack>();
                if (attack == null)
                {
                    Debug.LogError("Removing this power-up requires PlayerAttack on the player.", this);
                    return;
                }

                if (choice == PowerUpChoice.AttackSpeed)
                    attack.DowngradeAttackSpeed(attackSpeedIncrease);
                else
                    attack.DowngradeDamage(meleeDamageIncrease);
                break;

            case PowerUpChoice.HPIncrease:
                PlayerHealth health = GetComponent<PlayerHealth>();
                if (health == null)
                {
                    Debug.LogError("Removing this power-up requires PlayerHealth on the player.", this);
                    return;
                }
                health.DecreaseMaxHealth(Mathf.Max(1, healthIncreaseAmount));
                break;
        }

        ownedPowerUps.Remove(choice);
        CloseOwnedPowerUpDiscard();
    }

    public void DiscardSelection()
    {
        FinishSelection();
    }

    public void ForceCloseSelection(bool restoreTimeScale = false)
    {
        activeDrop = null;
        selectionCompletedCallback = null;
        if (selectionCanvas != null)
            Destroy(selectionCanvas);
        selectionCanvas = null;

        if (inventoryCanvas != null)
            Destroy(inventoryCanvas);
        inventoryCanvas = null;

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
            case PowerUpChoice.MovementSpeed:
                PlayerMovement movement = GetComponent<PlayerMovement>();
                if (movement == null)
                {
                    Debug.LogError("Power-up selection requires PlayerMovement on the player.", this);
                    return;
                }
                movement.IncreaseMoveSpeed(moveSpeedIncrease);
                applied = true;
                break;

            case PowerUpChoice.AttackSpeed:
            case PowerUpChoice.DamageIncrease:
                PlayerAttack attack = GetComponent<PlayerAttack>();
                if (attack == null)
                {
                    Debug.LogError("Melee power-up selection requires PlayerAttack on the player.", this);
                    return;
                }

                if (choice == PowerUpChoice.AttackSpeed)
                    attack.UpgradeAttackSpeed(attackSpeedIncrease);
                else
                    attack.UpgradeDamage(meleeDamageIncrease);
                applied = true;
                break;

            case PowerUpChoice.HPIncrease:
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
        {
            ownedPowerUps.Add(choice);
            FinishSelection();
        }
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
        Action completed = selectionCompletedCallback;
        selectionCompletedCallback = null;
        completed?.Invoke();
    }

    private Sprite GetPowerUpIcon(PowerUpChoice choice)
    {
        int index = (int)choice;
        return powerUpIcons != null && index < powerUpIcons.Length ? powerUpIcons[index] : null;
    }

    private string GetPowerUpName(PowerUpChoice choice)
    {
        switch (choice)
        {
            case PowerUpChoice.MovementSpeed: return "Movement Speed";
            case PowerUpChoice.AttackSpeed: return "Attack Speed";
            case PowerUpChoice.DamageIncrease: return "Damage Increase";
            case PowerUpChoice.HPIncrease: return "HP Increase";
            default: return choice.ToString();
        }
    }

    private string GetPowerUpDescription(PowerUpChoice choice)
    {
        switch (choice)
        {
            case PowerUpChoice.MovementSpeed:
                return "Kecepatan gerak +" + moveSpeedIncrease.ToString("0.##");
            case PowerUpChoice.AttackSpeed:
                return "Kecepatan serangan +" + attackSpeedIncrease.ToString("P0");
            case PowerUpChoice.DamageIncrease:
                return "Damage melee +" + meleeDamageIncrease;
            case PowerUpChoice.HPIncrease:
                return "Max health dan health +" + Mathf.Max(1, healthIncreaseAmount);
            default:
                return string.Empty;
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

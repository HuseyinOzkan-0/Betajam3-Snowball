using UnityEngine;

// The shop. Stand next to it and your snowballs are added to it one by one.
// It is one snowman for the whole game: finishing a wave's snowballs adds the
// next drawn stage (wave 1 = bottom ball ... last wave = finished snowman) and
// opens the upgrade cards. Each wave sets how many snowballs it needs
// (Game Manager > Waves > Snowballs To Finish).
public class Snowman : MonoBehaviour
{
    [Header("Cost (set by each wave when a Game Manager is running)")]
    [Min(1)]
    public int snowballsRequired = 10;

    [Header("Building")]
    [Tooltip("How close the player must be to add snowballs.")]
    public float interactRadius = 2.5f;
    [Tooltip("Seconds between each snowball being added.")]
    [Min(0.01f)]
    public float depositInterval = 0.1f;

    [Header("Look")]
    [Tooltip("Your drawn build stages, from first to finished. One is added per finished wave.")]
    public Sprite[] stageSprites;
    [Tooltip("Height of the finished snowman in world units.")]
    public float stageHeight = 2.2f;
    [Tooltip("Sprite used for the three snowman balls (only when no stage sprites are set). Leave empty to use a generated circle.")]
    public Sprite partSprite;
    public float bottomSize = 1.4f;
    public Color builtColor = Color.white;
    [Tooltip("The next stage is shown as a ghost that fills in while you add snowballs.")]
    public Color ghostColor = new Color(1f, 1f, 1f, 0.2f);
    public Color unbuiltColor = new Color(1f, 1f, 1f, 0.15f);

    public int Deposited { get; private set; }
    public int Required => snowballsRequired;
    // How many stages are built (one per finished wave).
    public int StagesBuilt { get; private set; }

    private Character player;
    private SpriteRenderer[] parts;
    private SpriteRenderer builtRenderer;
    private SpriteRenderer ghostRenderer;
    private float depositTimer;
    private bool waitingForUpgrade;

    void Start()
    {
        player = FindAnyObjectByType<Character>();
        if (player == null)
        {
            Debug.LogWarning("Snowman: no Character (player) found in the scene.", this);
        }

        if (stageSprites != null && stageSprites.Length > 0)
        {
            BuildStageRenderers();
        }
        else
        {
            if (partSprite == null)
            {
                partSprite = SpriteUtil.Circle;
            }

            BuildParts();
        }

        RefreshVisuals();
    }

    void Update()
    {
        GameManager game = GameManager.Instance;
        if (waitingForUpgrade || player == null || game == null || !game.SnowmanCanBuild)
        {
            depositTimer = 0f;
            return;
        }

        float distance = Vector2.Distance(transform.position, player.transform.position);
        if (distance > interactRadius)
        {
            depositTimer = 0f;
            return;
        }

        depositTimer += Time.deltaTime;
        if (depositTimer < depositInterval)
        {
            return;
        }

        depositTimer = 0f;
        if (!player.SpendCoins(1))
        {
            return;
        }

        Deposited++;

        if (Deposited >= snowballsRequired)
        {
            StagesBuilt++;
            waitingForUpgrade = true;
            game.OnSnowmanFinished(() => waitingForUpgrade = false);
        }

        RefreshVisuals();
    }

    // Called by the Game Manager when a wave starts: set the new cost.
    // The built stages stay; this wave's snowballs add the next one.
    public void ResetForWave(int required)
    {
        snowballsRequired = Mathf.Max(1, required);
        Deposited = 0;
        depositTimer = 0f;
        waitingForUpgrade = false;
        RefreshVisuals();
    }

    private void BuildStageRenderers()
    {
        float spriteHeight = Mathf.Max(0.0001f, stageSprites[stageSprites.Length - 1].bounds.size.y);
        float scale = stageHeight / spriteHeight;

        ghostRenderer = CreateLayer("Next Stage (ghost)", scale, 0);
        builtRenderer = CreateLayer("Built", scale, 1);
    }

    private SpriteRenderer CreateLayer(string name, float scale, int order)
    {
        GameObject layer = new GameObject(name);
        layer.transform.SetParent(transform, false);
        layer.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = layer.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        return sr;
    }

    // Three stacked balls: bottom, middle, head (used when there is no stage art).
    private void BuildParts()
    {
        float[] sizes = { bottomSize, bottomSize * 0.75f, bottomSize * 0.5f };
        parts = new SpriteRenderer[sizes.Length];

        float spriteWidth = Mathf.Max(0.0001f, partSprite.bounds.size.x);
        float y = 0f;

        for (int i = 0; i < sizes.Length; i++)
        {
            if (i > 0)
            {
                // Overlap each ball a little with the one below it.
                y += sizes[i - 1] * 0.5f + sizes[i] * 0.5f - sizes[i] * 0.15f;
            }

            GameObject part = new GameObject(i == 0 ? "Bottom" : i == 1 ? "Middle" : "Head");
            part.transform.SetParent(transform, false);
            part.transform.localPosition = new Vector3(0f, y, 0f);
            part.transform.localScale = Vector3.one * (sizes[i] / spriteWidth);

            SpriteRenderer sr = part.AddComponent<SpriteRenderer>();
            sr.sprite = partSprite;
            sr.sortingOrder = i;
            parts[i] = sr;
        }
    }

    private void RefreshVisuals()
    {
        float progress = waitingForUpgrade ? 0f : Mathf.Clamp01((float)Deposited / snowballsRequired);

        if (builtRenderer != null)
        {
            int last = stageSprites.Length - 1;

            // What is built so far.
            builtRenderer.enabled = StagesBuilt > 0;
            if (StagesBuilt > 0)
            {
                builtRenderer.sprite = stageSprites[Mathf.Min(StagesBuilt - 1, last)];
                builtRenderer.color = builtColor;
            }

            // The next stage fades in as this wave's snowballs are added.
            bool hasNext = StagesBuilt <= last;
            ghostRenderer.enabled = hasNext && !waitingForUpgrade;
            if (hasNext)
            {
                ghostRenderer.sprite = stageSprites[StagesBuilt];
                ghostRenderer.color = Color.Lerp(ghostColor, new Color(builtColor.r, builtColor.g, builtColor.b, 0.85f), progress);
            }

            return;
        }

        if (parts == null)
        {
            return;
        }

        // No stage art: one ball per finished wave, the next one fades in.
        for (int i = 0; i < parts.Length; i++)
        {
            float partProgress = i < StagesBuilt ? 1f : i == StagesBuilt ? progress : 0f;
            parts[i].color = Color.Lerp(unbuiltColor, builtColor, partProgress);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}

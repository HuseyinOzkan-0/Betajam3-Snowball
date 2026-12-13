using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    ChoosingWeapon,
    WaveIntro,
    Fighting,
    Break,
    Victory,
    GameOver,
}

// Runs the game: starting weapon choice, the waves, the break between them,
// and the win / lose screens. Edit enemy types and waves in the Inspector.
// A wave lasts until the snowman is finished (and, on a boss wave, the boss is dead).
[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("References (found automatically if empty)")]
    public Character player;
    public Spawner spawner;

    [Header("Flow")]
    public float firstWaveDelay = 1.5f;
    [Tooltip("Seconds of 'Wave X' announcement before enemies start coming.")]
    public float waveIntroTime = 2f;
    [Tooltip("Seconds of rest between waves.")]
    public float timeBetweenWaves = 6f;

    [Header("Balance")]
    [Tooltip("Health given back at the end of every wave.")]
    [Min(0f)]
    public float healBetweenWaves = 25f;
    [Tooltip("Stronger builds than the wave expects get slightly faster spawns and tougher enemies; weaker builds the opposite. " +
             "Keeps every run close to the intended difficulty.")]
    public bool adaptiveDifficulty = true;
    [Tooltip("How strongly it adapts. 0 = not at all, 0.5 = fully. 0.3 means a build twice as strong faces about 50% more pressure, not 100%.")]
    [Range(0f, 0.5f)]
    public float adaptStrength = 0.3f;
    [Tooltip("Below this share of health, enemies come a bit slower, so a nearly-dead player gets a chance to recover.")]
    [Range(0f, 1f)]
    public float mercyHealthFraction = 0.3f;
    [Tooltip("The boss arrives after this many enemies of its wave have spawned.")]
    [Min(0)]
    public int bossAfterSpawns = 8;

    [Header("Shop")]
    [Tooltip("Rerolls the player starts with. Each one deals 4 new upgrade cards.")]
    [Min(0)]
    public int startingRerolls = 3;

    [Header("Enemies and waves")]
    public List<EnemyType> enemyTypes = DefaultWaveData.EnemyTypes();
    public List<WaveDefinition> waves = DefaultWaveData.Waves();

    // Bumped when the default enemy/wave data changes, so older saved scenes get the new defaults once.
    private const int CurrentDataVersion = 8;
    [SerializeField, HideInInspector]
    private int dataVersion;

    public GameState State { get; private set; }
    public int CurrentWave { get; private set; }
    public int TotalWaves => waves.Count;
    public bool SnowmanFinishedThisWave { get; private set; }
    public Enemy ActiveBoss { get; private set; }
    public bool SnowmanCanBuild => State == GameState.Fighting && !SnowmanFinishedThisWave;
    public float BreakTimeLeft { get; private set; }
    public bool IsPlaying => State == GameState.WaveIntro || State == GameState.Fighting || State == GameState.Break;

    public int RerollsLeft { get; private set; }
    public void AddRerolls(int amount) => RerollsLeft += amount;

    public PlayerWeapons Weapons { get; private set; }
    public PlayerHealth Health { get; private set; }

    private GameUI ui;
    private Snowman snowman;
    private int bossesLeftThisWave; // not yet spawned, on their way, or alive

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        RerollsLeft = startingRerolls;

        if (player == null)
        {
            player = FindAnyObjectByType<Character>();
        }

        if (spawner == null)
        {
            spawner = FindAnyObjectByType<Spawner>();
        }

        if (player == null || spawner == null)
        {
            Debug.LogError("GameManager needs a Player (Character) and a Spawner in the scene. Run Tools > Set Up Game Scene.", this);
            enabled = false;
            return;
        }

        spawner.autoSpawn = false;
        if (spawner.followTarget == null)
        {
            spawner.followTarget = player.gameObject;
        }

        Weapons = GetOrAdd<PlayerWeapons>(player.gameObject);
        Health = GetOrAdd<PlayerHealth>(player.gameObject);
        Health.OnDied += OnPlayerDied;

        snowman = FindAnyObjectByType<Snowman>();
        if (snowman == null)
        {
            Debug.LogWarning("No Snowman in the scene: waves will end when all their enemies are dead instead.", this);
        }

        ui = FindAnyObjectByType<GameUI>();
        if (ui == null)
        {
            ui = new GameObject("Game UI").AddComponent<GameUI>();
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Start()
    {
        StartCoroutine(RunGame());
    }

    private IEnumerator RunGame()
    {
        // 1. How to play, then start with the Pistol (other guns come from the Gun Shop).
        State = GameState.ChoosingWeapon;
        bool started = false;
        ui.ShowHowToPlay(() => started = true);
        yield return new WaitUntil(() => started);
        WeaponDefinition pistol = Weapons.weaponCatalog.Find(w => w.displayName == "Pistol");
        if (pistol == null)
        {
            List<WeaponDefinition> starters = Weapons.Starters();
            pistol = starters.Count > 0 ? starters[0] : (Weapons.weaponCatalog.Count > 0 ? Weapons.weaponCatalog[0] : null);
        }

        Weapons.AddWeapon(pistol);
        yield return new WaitForSeconds(firstWaveDelay);

        // 2. The waves.
        for (int i = 0; i < waves.Count; i++)
        {
            CurrentWave = i + 1;
            State = GameState.WaveIntro;
            ui.Announce(waves[i].title, NewEnemyText(i), waveIntroTime);
            if (snowman != null)
            {
                snowman.ResetForWave(waves[i].snowballsToFinish);
            }

            yield return new WaitForSeconds(waveIntroTime);

            State = GameState.Fighting;
            yield return RunWave(waves[i]);
            ClearEnemies();
            ClearSnowballs();
            if (healBetweenWaves > 0f && i < waves.Count - 1)
            {
                Health.Heal(healBetweenWaves);
            }

            if (i < waves.Count - 1)
            {
                State = GameState.Break;
                ui.Announce("Wave cleared!", healBetweenWaves > 0f
                    ? $"+{healBetweenWaves:0} health. Snowballs melted. Get ready for the next wave"
                    : "Snowballs melted. Get ready for the next wave", 2.5f);
                BreakTimeLeft = timeBetweenWaves;
                while (BreakTimeLeft > 0f)
                {
                    BreakTimeLeft -= Time.deltaTime;
                    yield return null;
                }
            }
        }

        // 3. Won.
        State = GameState.Victory;
        ui.ShowEndScreen(true);
    }

    // Keeps spawning the wave's enemy mix until the snowman is finished.
    // Bosses spawn once; a boss wave also needs the boss dead.
    private IEnumerator RunWave(WaveDefinition wave)
    {
        SnowmanFinishedThisWave = false;
        ActiveBoss = null;
        bossesLeftThisWave = 0;

        List<EnemyType> mix = new List<EnemyType>();
        List<EnemyType> bossesToSpawn = new List<EnemyType>();
        foreach (WaveSpawn spawn in wave.spawns)
        {
            EnemyType type = enemyTypes.Find(t => t.name == spawn.enemyType);
            if (type == null)
            {
                Debug.LogWarning($"Wave '{wave.title}' uses unknown enemy type '{spawn.enemyType}'.", this);
                continue;
            }

            for (int i = 0; i < spawn.count; i++)
            {
                (type.isBoss ? bossesToSpawn : mix).Add(type);
            }
        }

        List<Enemy> alive = new List<Enemy>();
        List<EnemyType> round = new List<EnemyType>();
        int spawnedCount = 0;
        int pending = 0;        // snowflakes still showing
        float pendingWeight = 0f; // crowd room those snowflakes will take
        bool bossPending = false;
        bool spawnerBroken = false;
        float timer = 0f;

        while (!spawnerBroken)
        {
            alive.RemoveAll(e => e == null || e.IsDead);
            if (ActiveBoss != null && ActiveBoss.IsDead)
            {
                ActiveBoss = null;
            }

            bossesLeftThisWave = bossesToSpawn.Count + (bossPending ? 1 : 0) + (ActiveBoss != null ? 1 : 0);
            bool bossesDone = bossesLeftThisWave == 0;
            bool snowmanDone = snowman != null
                ? SnowmanFinishedThisWave
                : spawnedCount > 0 && pending == 0 && alive.Count == 0 && round.Count == 0;
            if (snowmanDone && bossesDone)
            {
                break;
            }

            // Once the snowman is done, only the boss fight is left: no more regular enemies.
            bool wantsRegular = !SnowmanFinishedThisWave && mix.Count > 0 && (snowman != null || spawnedCount < mix.Count);
            bool bossReady = bossesToSpawn.Count > 0 && (spawnedCount >= bossAfterSpawns || mix.Count == 0 || SnowmanFinishedThisWave);

            // Vampire Survivors-style floor: below the minimum crowd, the next enemy comes almost at once.
            float filled = pendingWeight;
            foreach (Enemy enemy in alive)
            {
                filled += enemy.crowdWeight;
            }

            if (wantsRegular && filled < wave.minAlive)
            {
                timer = Mathf.Min(timer, 0.15f);
            }

            timer -= Time.deltaTime;
            if (timer <= 0f && (bossReady || wantsRegular))
            {
                if (!bossReady && round.Count == 0)
                {
                    round.AddRange(mix);
                    Shuffle(round);
                }

                EnemyType next = bossReady ? bossesToSpawn[0] : round[0];

                // Max Alive is room, not a head count: special enemies take more of it,
                // so while many of them are alive fewer enemies come in. Bosses always come.
                float crowd = pendingWeight;
                foreach (Enemy enemy in alive)
                {
                    crowd += enemy.crowdWeight;
                }

                bool fits = bossReady || crowd + next.crowdWeight <= wave.maxAlive + 0.001f || (alive.Count == 0 && pending == 0);
                if (!fits)
                {
                    yield return null;
                    continue;
                }

                if (bossReady)
                {
                    bossesToSpawn.RemoveAt(0);
                }
                else
                {
                    round.RemoveAt(0);
                }

                spawnedCount++;
                pending++;
                pendingWeight += next.crowdWeight;
                float adapt = AdaptFactor(wave);
                timer = wave.spawnInterval / adapt;
                if (Health != null && Health.Fraction < mercyHealthFraction)
                {
                    timer *= 1.25f;
                }

                if (next.isBoss)
                {
                    bossPending = true;
                }

                // A snowflake shows first; the enemy arrives a moment later.
                spawner.SpawnWithWarning(next, enemy =>
                {
                    pending--;
                    pendingWeight -= next.crowdWeight;
                    if (next.isBoss)
                    {
                        bossPending = false;
                        ActiveBoss = enemy;
                    }

                    if (enemy != null)
                    {
                        enemy.ScaleHealth(next.isBoss ? adapt : wave.healthMultiplier * adapt);
                        if (!next.isBoss)
                        {
                            enemy.ScaleDamage(wave.damageMultiplier);
                        }

                        alive.Add(enemy);
                    }
                    else
                    {
                        spawnerBroken = true; // it already logged why
                    }
                });
            }

            yield return null;
        }
    }

    // Above 1 when the player is stronger than this wave expects, below 1 when weaker (softened by Adapt Strength).
    private float AdaptFactor(WaveDefinition wave)
    {
        if (!adaptiveDifficulty || Weapons == null || wave.expectedPlayerDps <= 0f)
        {
            return 1f;
        }

        // Weak builds get only a little mercy (down to 0.8); strong builds are pushed harder (up to 2x).
        float ratio = Mathf.Clamp(Weapons.EstimatedDps() / wave.expectedPlayerDps, 0.8f, 2f);
        return Mathf.Pow(ratio, adaptStrength);
    }

    // Called by the Snowman when it is finished: upgrade cards, then the wave can end.
    public void OnSnowmanFinished(System.Action onChosen)
    {
        // The last wave has nothing left to upgrade for: no shop, just finish.
        bool lastWave = CurrentWave >= TotalWaves;
        if (lastWave)
        {
            FinishSnowman(onChosen);
            return;
        }

        OfferUpgrade(() => FinishSnowman(onChosen));
    }

    private void FinishSnowman(System.Action onChosen)
    {
        onChosen?.Invoke();
        SnowmanFinishedThisWave = true;

        // The boss may still be on its way (it comes right after the snowman is done).
        string boss = ActiveBoss != null ? ActiveBoss.typeName : null;
        if (boss == null && bossesLeftThisWave > 0 && CurrentWave >= 1 && CurrentWave <= waves.Count)
        {
            foreach (WaveSpawn spawn in waves[CurrentWave - 1].spawns)
            {
                EnemyType type = enemyTypes.Find(t => t.name == spawn.enemyType);
                if (type != null && type.isBoss && spawn.count > 0)
                {
                    boss = type.name;
                    break;
                }
            }
        }

        if (boss != null)
        {
            ui.Announce("Snowman finished!", $"Now defeat the {boss}!", 2.5f);
        }
    }

    // Removes leftover enemies and snowflakes at the end of a wave (no snowball drops).
    private void ClearEnemies()
    {
        spawner.CancelPendingSpawns();
        foreach (EnemyProjectile ornament in FindObjectsByType<EnemyProjectile>())
        {
            Destroy(ornament.gameObject);
        }

        List<Enemy> leftovers = new List<Enemy>(Enemy.All);
        foreach (Enemy enemy in leftovers)
        {
            if (enemy != null)
            {
                enemy.Despawn();
            }
        }
    }

    // Every wave starts fresh: the penguin's snowballs and the ones on the ground are gone.
    private void ClearSnowballs()
    {
        player.coinCount = 0;
        foreach (Coin coin in FindObjectsByType<Coin>(FindObjectsInactive.Exclude))
        {
            Destroy(coin.gameObject);
        }
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // "New enemy: Brute Elf" for the first wave a type appears in.
    private string NewEnemyText(int waveIndex)
    {
        HashSet<string> seenBefore = new HashSet<string>();
        for (int i = 0; i < waveIndex; i++)
        {
            foreach (WaveSpawn spawn in waves[i].spawns)
            {
                seenBefore.Add(spawn.enemyType);
            }
        }

        List<string> fresh = new List<string>();
        foreach (WaveSpawn spawn in waves[waveIndex].spawns)
        {
            if (!seenBefore.Contains(spawn.enemyType) && !fresh.Contains(spawn.enemyType))
            {
                fresh.Add(spawn.enemyType);
            }
        }

        return fresh.Count > 0 ? "New enemy: " + string.Join(", ", fresh) : "";
    }

    private void OnPlayerDied()
    {
        if (State == GameState.Victory || State == GameState.GameOver)
        {
            return;
        }

        State = GameState.GameOver;
        StopAllCoroutines();
        spawner.CancelPendingSpawns(); // snowflakes already showing must not turn into enemies
        ui.ShowEndScreen(false);
    }

    public void OfferUpgrade(System.Action onChosen)
    {
        ui.ShowShops(new GameUI.ShopSetup
        {
            buildGunShop = () => UpgradeSystem.BuildGunShop(Weapons, 4),
            buildUpgradeShop = () => UpgradeSystem.BuildUpgradeShop(player, Weapons, Health, 4),
            rerollsLeft = () => RerollsLeft,
            spendReroll = () => RerollsLeft = Mathf.Max(0, RerollsLeft - 1),
            onDone = onChosen,
        });
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        // Older saved scenes: switch to the new default enemies and waves once.
        if (dataVersion == 3)
        {
            // Frost Elf became the Gingerbread spearman; keep everything else as it is.
            int index = enemyTypes.FindIndex(t => t.name == "Frost Elf");
            if (index >= 0) enemyTypes[index] = DefaultWaveData.Gingerbread();
            else if (!enemyTypes.Exists(t => t.name == "Gingerbread")) enemyTypes.Add(DefaultWaveData.Gingerbread());
            foreach (WaveDefinition wave in waves)
            {
                foreach (WaveSpawn spawn in wave.spawns)
                {
                    if (spawn.enemyType == "Frost Elf") spawn.enemyType = "Gingerbread";
                }
            }

            dataVersion = 4; // then the step below
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("GameManager: Frost Elf replaced by Gingerbread. Save the scene to keep it.", this);
        }

        if (dataVersion == 4)
        {
            // Crowd weights for the tougher enemies, and the new ranged Ornament Thief in waves 3-5.
            foreach (EnemyType type in enemyTypes)
            {
                if (type.name == "Brute Elf" || type.name == "Gingerbread") type.crowdWeight = 2f;
                else if (type.isBoss) type.crowdWeight = 4f;
                else if (type.crowdWeight <= 0f) type.crowdWeight = 1f;
            }

            if (!enemyTypes.Exists(t => t.name == "Ornament Thief"))
            {
                enemyTypes.Add(DefaultWaveData.OrnamentThief());
            }

            int[] thieves = { 0, 0, 1, 2, 2 };
            for (int i = 0; i < waves.Count && i < thieves.Length; i++)
            {
                if (thieves[i] > 0 && !waves[i].spawns.Exists(s => s.enemyType == "Ornament Thief"))
                {
                    waves[i].spawns.Add(new WaveSpawn { enemyType = "Ornament Thief", count = thieves[i] });
                }
            }

            dataVersion = 5; // then the step below
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("GameManager: added the Ornament Thief and crowd weights. Save the scene to keep them.", this);
        }

        if (dataVersion == 5)
        {
            // Balance pass: new numbers for every enemy type (art kept) and new waves.
            foreach (EnemyType fresh in DefaultWaveData.EnemyTypes())
            {
                EnemyType saved = enemyTypes.Find(t => t.name == fresh.name);
                if (saved != null) saved.CopyBalanceFrom(fresh);
                else enemyTypes.Add(fresh);
            }

            waves = DefaultWaveData.Waves();
            dataVersion = 6; // then the step below
            UnityEditor.EditorUtility.SetDirty(this);
        }

        if (dataVersion == 6)
        {
            // Second balance pass (survivors-genre curve): harder waves, damage scaling, minimum crowd, tougher Santa.
            foreach (EnemyType fresh in DefaultWaveData.EnemyTypes())
            {
                EnemyType saved = enemyTypes.Find(t => t.name == fresh.name);
                if (saved != null) saved.CopyBalanceFrom(fresh);
                else enemyTypes.Add(fresh);
            }

            waves = DefaultWaveData.Waves();
            healBetweenWaves = 20f;
            mercyHealthFraction = 0.25f;
            adaptStrength = 0.3f;
            dataVersion = 7; // then the step below
            UnityEditor.EditorUtility.SetDirty(this);
        }

        if (dataVersion == 7)
        {
            // Eased a little: softer waves, weaker Santa, more healing and mercy.
            foreach (EnemyType fresh in DefaultWaveData.EnemyTypes())
            {
                EnemyType saved = enemyTypes.Find(t => t.name == fresh.name);
                if (saved != null) saved.CopyBalanceFrom(fresh);
                else enemyTypes.Add(fresh);
            }

            waves = DefaultWaveData.Waves();
            healBetweenWaves = 25f;
            mercyHealthFraction = 0.3f;
            dataVersion = CurrentDataVersion;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("GameManager: enemy and wave numbers rebalanced. Save the scene to keep them.", this);
        }

        if (dataVersion < CurrentDataVersion)
        {
            enemyTypes = DefaultWaveData.EnemyTypes();
            waves = DefaultWaveData.Waves();
            dataVersion = CurrentDataVersion;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("GameManager: enemy types and waves updated to the new defaults. Save the scene to keep them.", this);
        }

        // The spawner must use the Enemy prefab file, not an enemy placed in the scene.
        if (spawner != null && spawner.enemyPrefab != null && spawner.enemyPrefab.gameObject.scene.IsValid())
        {
            Enemy source = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(spawner.enemyPrefab);
            if (source != null)
            {
                spawner.enemyPrefab = source;
                UnityEditor.EditorUtility.SetDirty(spawner);
                Debug.Log("GameManager: the Spawner's Enemy Prefab now points to the Enemy prefab file. Save the scene to keep it.", spawner);
            }
        }
    }
#endif

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }
}

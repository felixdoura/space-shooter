using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Builds the whole game from the sprites folder: import settings, prefabs, waves, scene and UI.
// Menu: Space Shooter > 1. Setup game  /  Space Shooter > 2. Build WebGL
public static class SpaceShooterSetup
{
    const string SpritesRoot = "Assets/Sprites";
    const string PrefabDir = "Assets/Prefabs";
    const string WaveDir = "Assets/Waves";
    const string SceneDir = "Assets/Scenes";
    const string ScenePath = "Assets/Scenes/Main.unity";
    const float PixelsPerUnit = 32f;
    // Global size of ships, bullets and effects. Lower = more room to maneuver.
    const float EntityScale = 0.7f;

    static readonly Color Neon = new Color(0f, 1f, 0.7f, 1f);
    static readonly Color Amber = new Color(1f, 0.75f, 0.2f, 1f);
    static readonly Color Muted = new Color(0.72f, 0.78f, 0.85f, 1f);
    static readonly Color Danger = new Color(1f, 0.35f, 0.3f, 1f);

    // ───────────────────────────── Menu items ─────────────────────────────

    [MenuItem("Space Shooter/1. Setup game (sprites, prefabs, waves, scene)", priority = 1)]
    public static void SetupGame()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            EditorUtility.DisplayProgressBar("Space Shooter", "Fixing sprite import settings...", 0.1f);
            FixSpriteImports();

            EditorUtility.DisplayProgressBar("Space Shooter", "Building prefabs...", 0.35f);
            EnsureFolder(PrefabDir);
            var prefabs = BuildPrefabs();

            EditorUtility.DisplayProgressBar("Space Shooter", "Creating waves...", 0.6f);
            var waves = BuildWaves();

            EditorUtility.DisplayProgressBar("Space Shooter", "Building scene and UI...", 0.8f);
            BuildScene(prefabs, waves);

            ConfigurePlayerSettings();
            CleanupOldAssets();
            AssetDatabase.SaveAssets();

            EditorUtility.ClearProgressBar();
            EditorUtility.DisplayDialog("Space Shooter",
                "Listo. Prefabs, oleadas, escena y UI generados.\n\nApretá Play para probar el juego.", "OK");
        }
        catch (Exception e)
        {
            EditorUtility.ClearProgressBar();
            Debug.LogException(e);
            EditorUtility.DisplayDialog("Space Shooter", "Error durante el setup:\n" + e.Message + "\n\nRevisá la Console.", "OK");
        }
    }

    [MenuItem("Space Shooter/2. Build WebGL", priority = 20)]
    public static void BuildWebGL()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("Space Shooter",
                "Falta el módulo 'WebGL Build Support'.\n\nInstalalo desde Unity Hub: Installs → tu versión → ⚙ → Add modules.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ConfigurePlayerSettings();
        // Output to /docs at the repo root so GitHub Pages can serve it straight from the main branch.
        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs"));

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outDir,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        bool ok = report.summary.result == BuildResult.Succeeded && File.Exists(Path.Combine(outDir, "index.html"));
        if (ok)
        {
            File.WriteAllText(Path.Combine(outDir, ".nojekyll"), "");
            EditorUtility.RevealInFinder(Path.Combine(outDir, "index.html"));
            EditorUtility.DisplayDialog("Space Shooter",
                "Build WebGL listo en:\n" + outDir + "\n\nHacé commit y push de la carpeta docs y activá GitHub Pages en main /docs.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Space Shooter", "El build falló (" + report.summary.result + "). Revisá la Console.\n\nSi recién instalaste el módulo WebGL, cerrá y volvé a abrir Unity.", "OK");
        }
    }

    [MenuItem("Space Shooter/Reset high score", priority = 40)]
    public static void ResetHighScore()
    {
        PlayerPrefs.DeleteKey("SpaceShooter.HighScore");
        PlayerPrefs.Save();
        Debug.Log("[Space Shooter] High score reset.");
    }

    // ───────────────────────────── Sprites ─────────────────────────────

    static void FixSpriteImports()
    {
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesRoot });
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;

                bool changed = false;
                if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; changed = true; }
                if (ti.spriteImportMode == SpriteImportMode.None) { ti.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (!Mathf.Approximately(ti.spritePixelsPerUnit, PixelsPerUnit)) { ti.spritePixelsPerUnit = PixelsPerUnit; changed = true; }
                if (ti.filterMode != FilterMode.Point) { ti.filterMode = FilterMode.Point; changed = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; changed = true; }
                if (changed) ti.SaveAndReimport();
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.Refresh();
    }

    static Sprite LoadSprite(string relativePath)
    {
        string path = SpritesRoot + "/" + relativePath;
        var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => FrameIndex(s.name)).FirstOrDefault();
        if (sprite == null) Debug.LogWarning("[Space Shooter] Sprite not found: " + path);
        return sprite;
    }

    static Sprite[] LoadFrames(string relativePath)
    {
        string path = SpritesRoot + "/" + relativePath;
        var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => FrameIndex(s.name)).ToArray();
        if (frames.Length == 0) Debug.LogWarning("[Space Shooter] No frames found in: " + path);
        return frames;
    }

    static int FrameIndex(string name)
    {
        int i = name.LastIndexOf('_');
        return i >= 0 && int.TryParse(name.Substring(i + 1), out int value) ? value : 0;
    }

    // ───────────────────────────── Prefabs ─────────────────────────────

    static Dictionary<string, (GameObject prefab, int size)> BuildPrefabs()
    {
        var result = new Dictionary<string, (GameObject, int)>();

        // Bullets
        result["PlayerBullet"] = (MakeBullet("PlayerBullet", LoadSprite("Projectiles And Explosions/Projectile01.png"), 2f, Neon), 60);
        result["EnemyBullet"] = (MakeBullet("EnemyBullet", LoadSprite("Projectiles And Explosions/Projectile02.png"), 1.6f, new Color(1f, 0.45f, 0.25f)), 80);

        // Effects
        result["HitEffect"] = (MakeEffect("HitEffect", LoadFrames("Projectiles And Explosions/Explosion01-Sheet.png"), 0.8f, 22f), 30);
        result["ExplosionEnemy"] = (MakeEffect("ExplosionEnemy", LoadFrames("Projectiles And Explosions/Explosion02-Sheet.png"), 1.1f, 20f), 20);
        var bigFrames = LoadFrames("Projectiles And Explosions/Explosion04b-Sheet.png");
        result["ExplosionBig"] = bigFrames.Length > 0
            ? (MakeEffect("ExplosionBig", bigFrames, 0.45f, 16f), 4)
            : (MakeEffect("ExplosionBig", LoadFrames("Projectiles And Explosions/Explosion02-Sheet.png"), 2.5f, 14f), 4);

        // Enemies
        result["EnemyBasic"] = (MakeEnemy("EnemyBasic", LoadSprite("Enemies/fighter1.png"), 1f, e =>
        {
            e.maxHealth = 1; e.scoreValue = 100; e.speed = 2.6f; e.dropChance = 0.05f;
        }), 20);

        result["EnemyZigzag"] = (MakeEnemy("EnemyZigzag", LoadSprite("Enemies/fighter2.png"), 1f, e =>
        {
            e.maxHealth = 1; e.scoreValue = 150; e.movement = EnemyMovement.Sine;
            e.speed = 2.2f; e.amplitude = 3f; e.frequency = 2.2f; e.dropChance = 0.06f;
        }), 16);

        result["EnemyShooter"] = (MakeEnemy("EnemyShooter", LoadSprite("Enemies/CrabShip.png"), 1f, e =>
        {
            e.maxHealth = 3; e.scoreValue = 300; e.speed = 1.3f;
            e.canShoot = true; e.shootInterval = 1.8f; e.aimAtPlayer = true; e.bulletSpeed = 4.5f;
            e.dropChance = 0.15f;
        }), 10);

        result["EnemyFighter"] = (MakeEnemy("EnemyFighter", LoadSprite("Enemies/Pirate_Fighter.png"), 1f, e =>
        {
            e.maxHealth = 2; e.scoreValue = 250; e.movement = EnemyMovement.Zigzag;
            e.speed = 2.2f; e.amplitude = 2.5f; e.frequency = 1.5f;
            e.canShoot = true; e.shootInterval = 2.2f; e.aimAtPlayer = true; e.bulletSpeed = 5f;
            e.dropChance = 0.1f;
        }), 10);

        result["EnemyHeavy"] = (MakeEnemy("EnemyHeavy", LoadSprite("Enemies/Gunship.png"), 1f, e =>
        {
            e.maxHealth = 10; e.scoreValue = 800; e.speed = 0.9f;
            e.canShoot = true; e.shootInterval = 1.4f; e.bulletsPerShot = 3; e.spreadAngle = 22f; e.bulletSpeed = 4f;
            e.dropChance = 0.35f; e.deathShake = 0.3f;
        }), 4);

        var asteroidFrames = LoadFrames("Enemies/Asteroids-Sheet.png");
        result["Asteroid"] = (MakeEnemy("Asteroid", asteroidFrames.FirstOrDefault(), 1f, e =>
        {
            e.maxHealth = 3; e.scoreValue = 50; e.speed = 1.8f; e.spinSpeed = 60f;
            e.randomSprites = asteroidFrames; e.dropChance = 0.03f;
        }, colliderFactor: 0.45f), 16);

        result["Boss"] = (MakeEnemy("Boss", LoadSprite("Enemies/Pirate_Boss.png"), 1.4f, e =>
        {
            e.isBoss = true; e.maxHealth = 80; e.scoreValue = 5000;
            e.movement = EnemyMovement.Hover; e.speed = 1.5f; e.hoverY = 2.6f; e.amplitude = 5f; e.frequency = 0.8f;
            e.canShoot = true; e.shootInterval = 1.1f; e.bulletsPerShot = 5; e.spreadAngle = 24f;
            e.aimAtPlayer = true; e.bulletSpeed = 3.8f; e.firstShotDelay = 1.5f;
            e.explosionPoolTag = "ExplosionBig"; e.deathShake = 0.6f; e.dropChance = 1f;
        }, colliderFactor: 0.7f), 1);

        // Power-ups
        result["PowerUpWeapon"] = (MakePowerUp("PowerUpWeapon", LoadSprite("Powerup/EnergyContainer.png"), PowerUpType.Weapon), 4);
        result["PowerUpHealth"] = (MakePowerUp("PowerUpHealth", LoadSprite("Powerup/HPContainer.png"), PowerUpType.Health), 4);

        // Player (not pooled)
        result["Player"] = (MakePlayer(), 0);

        return result;
    }

    static GameObject NewEntity(string name, Sprite sprite, float spriteScale, int sortingOrder, Color color, out SpriteRenderer renderer)
    {
        var root = new GameObject(name);
        var visual = new GameObject("Sprite");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(spriteScale, spriteScale, 1f);
        renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return root;
    }

    static Rigidbody2D AddBody(GameObject go, bool kinematic)
    {
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = kinematic ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        return rb;
    }

    static float Radius(Sprite sprite, float scale, float factor)
    {
        if (sprite == null) return 0.4f;
        var e = sprite.bounds.extents;
        return Mathf.Max(0.1f, Mathf.Min(e.x, e.y) * scale * factor);
    }

    static GameObject Save(GameObject go)
    {
        string path = PrefabDir + "/" + go.name + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject MakeBullet(string name, Sprite sprite, float scale, Color color)
    {
        scale *= Mathf.Lerp(1f, EntityScale, 0.6f); // bullets shrink a bit less so they stay readable
        var go = NewEntity(name, sprite, scale, 5, color, out _);
        var rb = AddBody(go, false);
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = sprite != null ? (Vector2)sprite.bounds.size * scale : new Vector2(0.2f, 0.4f);
        go.AddComponent<Bullet>();
        return Save(go);
    }

    static GameObject MakeEffect(string name, Sprite[] frames, float scale, float fps)
    {
        scale *= EntityScale;
        var go = NewEntity(name, frames.FirstOrDefault(), scale, 30, Color.white, out var sr);
        var anim = go.AddComponent<SpriteAnimator>();
        anim.frames = frames;
        anim.framesPerSecond = fps;
        anim.loop = false;
        anim.target = sr;
        var despawn = go.AddComponent<AutoDespawn>();
        despawn.lifetime = Mathf.Max(0.2f, frames.Length / fps + 0.05f);
        return Save(go);
    }

    static GameObject MakeEnemy(string name, Sprite sprite, float scale, Action<Enemy> configure, float colliderFactor = 0.6f)
    {
        scale *= EntityScale;
        var go = NewEntity(name, sprite, scale, 10, Color.white, out _);
        AddBody(go, false);
        if (name == "Boss")
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = sprite != null ? (Vector2)sprite.bounds.size * scale * colliderFactor : Vector2.one * 3f;
        }
        else
        {
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = Radius(sprite, scale, colliderFactor);
        }
        var enemy = go.AddComponent<Enemy>();
        configure(enemy);
        return Save(go);
    }

    static GameObject MakePowerUp(string name, Sprite sprite, PowerUpType type)
    {
        var go = NewEntity(name, sprite, 1.6f * Mathf.Lerp(1f, EntityScale, 0.5f), 15, Color.white, out _);
        AddBody(go, false);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;
        var power = go.AddComponent<PowerUp>();
        power.type = type;
        return Save(go);
    }

    static GameObject MakePlayer()
    {
        var frames = LoadFrames("Player/Player01-Sheet.png");
        Sprite idle = frames.Length >= 5 ? frames[2] : frames.FirstOrDefault();

        var go = NewEntity("Player", idle, EntityScale, 12, Color.white, out _);
        go.tag = "Player";
        AddBody(go, true);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.32f * EntityScale; // small hitbox, classic shmup feel

        var weapon = go.AddComponent<WeaponController>();
        weapon.firePoints = new[]
        {
            NewChild(go.transform, "FirePoint_Center", new Vector3(0f, 0.7f, 0f) * EntityScale),
            NewChild(go.transform, "FirePoint_Left", new Vector3(-0.35f, 0.45f, 0f) * EntityScale),
            NewChild(go.transform, "FirePoint_Right", new Vector3(0.35f, 0.45f, 0f) * EntityScale),
        };

        var player = go.AddComponent<PlayerController>();
        player.edgePadding = 0.8f * EntityScale;
        if (frames.Length >= 5) player.bankFrames = frames.Take(5).ToArray();

        return Save(go);
    }

    static Transform NewChild(Transform parent, string name, Vector3 localPos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPos;
        return t;
    }

    // ───────────────────────────── Waves ─────────────────────────────

    static List<WaveData> BuildWaves()
    {
        EnsureFolder(WaveDir);
        var waves = new List<WaveData>
        {
            Wave("Wave01", "First Contact", G("EnemyBasic", 6, 0.8f), G("EnemyBasic", 5, 1.5f, SpawnPattern.Line)),
            Wave("Wave02", "Wingmen", G("EnemyZigzag", 6, 0.6f), G("EnemyBasic", 6, 1.2f, SpawnPattern.Line), G("EnemyZigzag", 4, 0.35f, SpawnPattern.Column)),
            Wave("Wave03", "Crossfire", G("EnemyShooter", 3, 1.2f), G("EnemyBasic", 8, 0.4f), G("EnemyZigzag", 6, 1f, SpawnPattern.Line)),
            Wave("Wave04", "Asteroid Belt", G("Asteroid", 12, 0.45f), G("EnemyFighter", 4, 0.9f), G("EnemyShooter", 2, 1f, SpawnPattern.Line)),
            Wave("Wave05", "Heavy Metal", G("EnemyHeavy", 2, 2f, SpawnPattern.Line), G("EnemyFighter", 6, 0.7f), G("EnemyZigzag", 6, 0.3f, SpawnPattern.Column)),
            Wave("Wave06", "Pirate King", G("Boss", 1, 2f, SpawnPattern.Line), G("EnemyBasic", 6, 1.5f)),
        };
        AssetDatabase.SaveAssets();
        return waves;
    }

    static WaveData.EnemyGroup G(string tag, int count, float interval, SpawnPattern pattern = SpawnPattern.Random) =>
        new WaveData.EnemyGroup { poolTag = tag, count = count, spawnInterval = interval, pattern = pattern };

    static WaveData Wave(string file, string title, params WaveData.EnemyGroup[] groups)
    {
        string path = WaveDir + "/" + file + ".asset";
        var wave = AssetDatabase.LoadAssetAtPath<WaveData>(path);
        if (wave == null)
        {
            wave = ScriptableObject.CreateInstance<WaveData>();
            AssetDatabase.CreateAsset(wave, path);
        }
        wave.waveName = title;
        wave.groups = groups.ToList();
        wave.timeBetweenGroups = 1.5f;
        wave.waitUntilCleared = true;
        EditorUtility.SetDirty(wave);
        return wave;
    }

    // ───────────────────────────── Scene ─────────────────────────────

    static void BuildScene(Dictionary<string, (GameObject prefab, int size)> prefabs, List<WaveData> waves)
    {
        EnsureFolder(SceneDir);
        var scene = File.Exists(ScenePath)
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        foreach (var root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);

        // Camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.02f, 0.03f, 0.07f, 1f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraShake>();

        // Background
        new GameObject("Starfield").AddComponent<StarfieldScroller>();

        // Managers
        var managers = new GameObject("_Managers").transform;
        NewChild(managers, "GameManager", Vector3.zero).gameObject.AddComponent<GameManager>();
        NewChild(managers, "ScoreManager", Vector3.zero).gameObject.AddComponent<ScoreManager>();
        NewChild(managers, "AudioManager", Vector3.zero).gameObject.AddComponent<AudioManager>();

        var pool = NewChild(managers, "ObjectPool", Vector3.zero).gameObject.AddComponent<ObjectPool>();
        pool.pools = prefabs
            .Where(p => p.Value.size > 0)
            .Select(p => new ObjectPool.Pool { tag = p.Key, prefab = p.Value.prefab, size = p.Value.size })
            .ToList();

        var waveManager = NewChild(managers, "WaveManager", Vector3.zero).gameObject.AddComponent<WaveManager>();
        waveManager.waves = waves;

        // Player
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Player"].prefab, scene);
        player.transform.position = new Vector3(0f, -3.5f, 0f);

        // UI
        BuildUI();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    // ───────────────────────────── UI ─────────────────────────────

    // Orbitron (SIL Open Font License) in three weights; falls back to Unity's built-in font.
    const string FontDir = "Assets/Fonts";
    static Font TitleFont => LoadFont("Orbitron-Black");
    static Font BodyFont => LoadFont("Orbitron-Bold");
    static Font SmallFont => LoadFont("Orbitron-Medium");

    static Font LoadFont(string name)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/" + name + ".ttf");
        return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    static void BuildUI()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960f, 600f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        var ui = canvasGo.AddComponent<UIManager>();

        var eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();

        var root = canvasGo.transform;
        Vector2 center = new Vector2(0.5f, 0.5f);

        // HUD
        var hud = MakePanel(root, "HUD", Color.clear);
        ui.hudPanel = hud.gameObject;
        ui.scoreText = MakeLabel(hud, "Score", "0", 30, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(20f, -14f), Color.white);
        ui.multiplierText = MakeLabel(hud, "Multiplier", "", 22, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(20f, -50f), Amber);
        ui.waveText = MakeLabel(hud, "Wave", "", 22, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-20f, -14f), Neon);
        ui.livesText = MakeLabel(hud, "Lives", "SHIPS  3", 20, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(20f, 14f), Color.white);
        ui.weaponText = MakeLabel(hud, "Weapon", "WEAPON  SINGLE", 18, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-20f, 14f), Muted);
        ui.bannerText = MakeLabel(hud, "Banner", "WAVE 1", 44, TextAnchor.MiddleCenter, center, new Vector2(0f, 40f), Neon);

        var bossBar = NewRect(hud, "BossBar", new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(420f, 14f));
        bossBar.gameObject.AddComponent<Image>().color = new Color(0.25f, 0.05f, 0.05f, 0.85f);
        var fill = NewRect(bossBar, "Fill", Vector2.zero, Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = new Vector2(2f, 2f);
        fill.offsetMax = new Vector2(-2f, -2f);
        fill.gameObject.AddComponent<Image>().color = Danger;
        MakeLabel(bossBar, "BossLabel", "PIRATE KING", 14, TextAnchor.LowerCenter, new Vector2(0.5f, 1f), new Vector2(0f, 26f), Danger);
        ui.bossBar = bossBar.gameObject;
        ui.bossBarFill = fill;

        // Pause button: only shown on touch screens (UIManager toggles it).
        ui.pauseButton = MakeButton(hud, "PauseButton", "II", Vector2.zero, new Vector2(88f, 72f)); // big enough for a thumb
        var pauseRect = (RectTransform)ui.pauseButton.transform;
        pauseRect.anchorMin = pauseRect.anchorMax = pauseRect.pivot = new Vector2(0.5f, 1f);
        pauseRect.anchoredPosition = new Vector2(0f, -10f);
        ui.pauseButton.GetComponent<Image>().color = new Color(0f, 1f, 0.7f, 0.55f);
        ui.pauseButton.gameObject.SetActive(false);

        // Menu
        var menu = MakePanel(root, "Menu", new Color(0f, 0f, 0f, 0.55f));
        ui.menuPanel = menu.gameObject;
        MakeLabel(menu, "Title", "SPACE SHOOTER", 64, TextAnchor.MiddleCenter, center, new Vector2(0f, 140f), Neon);
        MakeLabel(menu, "Subtitle", "Survive the pirate fleet", 20, TextAnchor.MiddleCenter, center, new Vector2(0f, 85f), Muted);
        ui.startButton = MakeButton(menu, "StartButton", "PLAY", new Vector2(0f, 10f), new Vector2(220f, 56f));
        ui.menuHighScoreText = MakeLabel(menu, "HighScore", "BEST  0", 20, TextAnchor.MiddleCenter, center, new Vector2(0f, -55f), Amber);
        ui.menuControlsText = MakeLabel(menu, "Controls", "MOVE  WASD / ARROWS      SHOOT  SPACE / CLICK      PAUSE  P / ESC\n\nPRESS ENTER TO START",
            16, TextAnchor.MiddleCenter, center, new Vector2(0f, -150f), Muted);
        MakeLabel(menu, "Footer", "felixdoura.github.io", 14, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Color(1f, 1f, 1f, 0.35f));

        // Pause
        var pause = MakePanel(root, "Pause", new Color(0f, 0f, 0f, 0.6f));
        ui.pausePanel = pause.gameObject;
        MakeLabel(pause, "Title", "PAUSED", 52, TextAnchor.MiddleCenter, center, new Vector2(0f, 70f), Neon);
        ui.resumeButton = MakeButton(pause, "ResumeButton", "RESUME", new Vector2(0f, -10f), new Vector2(220f, 56f));
        ui.pauseHintText = MakeLabel(pause, "Hint", "P / ESC TO RESUME", 16, TextAnchor.MiddleCenter, center, new Vector2(0f, -80f), Muted);

        // Game Over
        var over = MakePanel(root, "GameOver", new Color(0f, 0f, 0f, 0.7f));
        ui.gameOverPanel = over.gameObject;
        MakeLabel(over, "Title", "GAME OVER", 60, TextAnchor.MiddleCenter, center, new Vector2(0f, 160f), Danger);
        ui.finalScoreText = MakeLabel(over, "FinalScore", "0", 48, TextAnchor.MiddleCenter, center, new Vector2(0f, 85f), Color.white);
        ui.highScoreText = MakeLabel(over, "HighScore", "BEST  0", 20, TextAnchor.MiddleCenter, center, new Vector2(0f, 40f), Muted);
        ui.newHighScoreLabel = MakeLabel(over, "NewHighScore", "NEW HIGH SCORE!", 22, TextAnchor.MiddleCenter, center, new Vector2(0f, 8f), Amber).gameObject;
        ui.restartButton = MakeButton(over, "RestartButton", "PLAY AGAIN", new Vector2(0f, -60f), new Vector2(240f, 56f));
        ui.menuButton = MakeButton(over, "MenuButton", "MENU", new Vector2(0f, -128f), new Vector2(160f, 44f));
        ui.gameOverHintText = MakeLabel(over, "Hint", "PRESS ENTER TO RESTART", 16, TextAnchor.MiddleCenter, center, new Vector2(0f, -190f), Muted);

        hud.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
        over.gameObject.SetActive(false);
    }

    static RectTransform NewRect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform MakePanel(Transform parent, string name, Color background)
    {
        var rt = NewRect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        if (background.a > 0f)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = background;
            img.raycastTarget = true;
        }
        return rt;
    }

    static Text MakeLabel(Transform parent, string name, string content, int size, TextAnchor align, Vector2 anchor, Vector2 position, Color color)
    {
        var rt = NewRect(parent, name, anchor, position, new Vector2(900f, size * 1.6f));
        var text = rt.gameObject.AddComponent<Text>();
        text.font = size >= 40 ? TitleFont : size >= 20 ? BodyFont : SmallFont;
        text.text = content;
        text.fontSize = size;
        text.alignment = align;
        text.color = color;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        var rt = NewRect(parent, name, new Vector2(0.5f, 0.5f), position, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = Neon;
        var button = rt.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.highlightedColor = new Color(0.85f, 1f, 0.95f, 1f);
        colors.pressedColor = new Color(0.6f, 0.8f, 0.75f, 1f);
        button.colors = colors;

        var text = MakeLabel(rt, "Label", label, Mathf.RoundToInt(size.y * 0.42f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero,
            new Color(0.03f, 0.05f, 0.08f, 1f));
        text.font = BodyFont;
        var shadow = text.GetComponent<Shadow>();
        if (shadow != null) Object.DestroyImmediate(shadow);
        return button;
    }

    // ───────────────────────────── Settings & cleanup ─────────────────────────────

    static void ConfigurePlayerSettings()
    {
        PlayerSettings.companyName = "Felix Doura";
        PlayerSettings.productName = "Space Shooter";
        PlayerSettings.runInBackground = true;
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 600;
        // GitHub Pages can't send the headers compressed Unity builds need, so ship uncompressed.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        if (File.Exists(ScenePath))
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    static void CleanupOldAssets()
    {
        // Left over from the first manual setup; no longer used.
        foreach (var path in new[] { "Assets/Animations/HitEffect.anim", "Assets/Animations/HitEffect.controller" })
            if (AssetDatabase.LoadMainAssetAtPath(path) != null) AssetDatabase.DeleteAsset(path);

        const string stray = "Assets/Scripts/{Player,Enemies,Weapons,Core,UI,VFX}";
        if (AssetDatabase.IsValidFolder(stray) && AssetDatabase.FindAssets("", new[] { stray }).Length == 0)
            AssetDatabase.DeleteAsset(stray);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}

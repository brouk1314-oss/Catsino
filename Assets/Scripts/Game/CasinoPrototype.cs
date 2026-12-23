using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using static CasinoText;
using UnityEngine.SceneManagement;

// 模板场景的运行时灰盒，无需预置场景对象或导入美术资源。
public sealed partial class CasinoPrototype : MonoBehaviour
{
    enum Phase { Loadout, Route, Fight, Clear, Reels, Loot, Replace, Event, Shop, Won, Lost, Gym, Home, Skills, Codex, Explore, Magician }
    enum Kind { Cards, Dice, Chip, Scale, Guard, Bruiser, Roulette }
    const int BattleFloorCount = CasinoRouteMap.BattleFloors;
    const float ArenaScale = 1.7320508f;
    float ReelPreviewSeconds => ui ? Mathf.Max(.05f,ui.reelSpinDuration) : 3;
    static readonly string[] Weapons = { "剑", "手枪", "法杖", "筹码旋刃", "小火球" };
    static readonly string[] EnemyNames = { "扑克牌堆", "六面骰子", "筹码", "天平", "羸弱赌场看守", "良子赌场看守", "轮盘魔" };
    static readonly string[] Rules = { "rule.fire", "rule.stillness", "rule.dash", "rule.shield", "rule.summon", "rule.rage" };
    static readonly string[] ReelNames = { "reel.buff", "reel.debuff", "reel.rule" };
    const int BuffCount = 5;
    static readonly string[] Debuffs = { "debuff.damage", "debuff.wear", "debuff.speed", "debuff.blood", "debuff.range" };
    static readonly Color Gold = new Color(1f, .69f, .24f);
    static readonly Color Purple = new Color(.45f, .24f, .73f);
    static readonly Color Red = new Color(.87f, .19f, .24f);
    Vector3 Sigil => CombatCenter + new Vector3(0, 0, 3);
    sealed class Weapon
    {
        public int type, variant, rounds;
        public WeaponRarity rarity;
        public float energy = 100, reloadAt, orbitAt, specialAt, nextAttackAt;
        public Transform orbit;
        public readonly List<Transform> extraOrbits = new List<Transform>();
        public float lastChipDamage, copiedChipDamage;
        public int contracts, chipSequence;
    }
    sealed class Enemy
    {
        public Transform body, warning;
        public Kind kind;
        public float hp, timer, windup;
        public int hits;
        public float elementalDamage, elementalBurstReadyAt;
        public CasinoHitFeedback feedback;
        public Vector3 pushVelocity;
        public float pushUntil;
    }
    sealed class Shot
    {
        public Transform body;
        public Vector3 velocity;
        public float life, blast, homing;
        public AttackDamage damage;
        public bool hostile, ignoreObstacles;
        public Weapon chipOwner;
        public HashSet<Enemy> chipHits;
        public int chipSequence;
        public bool chipEcho;
        public CasinoBalance.WeaponTuning source;
    }
    readonly List<Weapon> bag = new List<Weapon>();
    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<Shot> shots = new List<Shot>();
    readonly List<Transform> effects = new List<Transform>();
    readonly List<float> effectEnds = new List<float>();
    readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
    readonly Weapon[] offers = new Weapon[3];
    Phase phase;
    Transform arena, actors, cat, sigil, helper;
    Camera view;
    CasinoCameraFraming cameraFraming;
    Vector3 cameraHome;
    CasinoUiSettings ui;
    GUISkin appliedSkin;
    CasinoArt art;
    CasinoBalance balance;
    Transform artSlots;
    int slot, cleared, buff, debuff, rule, reel, score;
    int pendingOffer;
    bool boss, shield;
    bool eliteRoom;
    float dashLeft, hurtUntil, lastHurt, charge, sigilTime, rageDamage, rageUntil;
    float helperAt;
    float reelsEndAt;
    bool reelResultShown;
    CasinoReelResultNotice reelResultNotice;
    Vector3 dashDirection;
    GUIStyle heading, label;
    Font pixelFont;
    CasinoChoiceCanvas choiceCanvas;
    CasinoRoomClearBanner roomClearBanner;
    CasinoLowPowerWarning lowPowerWarning;
    CasinoHitFeedback playerHitFeedback;
    CasinoRouteMap routeMap;
    public CasinoCharacterStats PlayerStats { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (FindFirstObjectByType<CasinoPrototype>()) return;
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "GameScene" || sceneName == "WeaponWorkshop")
            new GameObject("九命猫 · 赌场原型").AddComponent<CasinoPrototype>();
    }

    void Awake()
    {
        weaponGym = gameObject.scene.name == "WeaponWorkshop";
        gym = weaponGym || gameObject.scene.name == "Gym";
        runSettings = Resources.Load<CasinoRunSettings>("CasinoRunSettings");
        if (!runSettings) runSettings = ScriptableObject.CreateInstance<CasinoRunSettings>();
        balance = Resources.Load<CasinoBalance>(CasinoBalance.ResourceName);
        if (!balance) balance = ScriptableObject.CreateInstance<CasinoBalance>();
        art = Resources.Load<CasinoArt>(CasinoArt.ResourceName);
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            if (root.name == "美术资源（拖入模型或 Prefab）") artSlots = root.transform;
            if (!view)
            {
                Camera sceneCamera = null;
                foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                    if (candidate.CompareTag("MainCamera")) { sceneCamera = candidate; break; }
                if (sceneCamera)
                {
                    view = sceneCamera;
                    continue;
                }
            }
            if (root.TryGetComponent(out CasinoUiSettings settings)) { ui = settings; continue; }
            if (gym && root.TryGetComponent(out CasinoGymTuning gymSettings)) { gymTuning = gymSettings; continue; }
            if (root.TryGetComponent(out CasinoChoiceCanvas canvas)) { choiceCanvas = canvas; continue; }
            if(weaponGym && (root.name=="练习空地" || root.name=="测试木偶" || root.GetComponent<Light>())) continue;
            if (root != gameObject) root.SetActive(false);
        }
        if (!weaponGym && art && art.interfaceSettings)
        {
            if (ui) ui.gameObject.SetActive(false);
            ui = Instantiate(art.interfaceSettings, transform, false);
            ui.gameObject.SetActive(true);
        }
        if (!weaponGym && art && art.interfacePrefab)
        {
            if (choiceCanvas) choiceCanvas.gameObject.SetActive(false);
            choiceCanvas = Instantiate(art.interfacePrefab, transform, false);
            choiceCanvas.gameObject.SetActive(true);
        }
        if (!ui) ui = gameObject.AddComponent<CasinoUiSettings>();
        CasinoText.Load(ui.textCatalog);
        pixelFont = Resources.Load<Font>(CasinoText.DefaultFont);
        if (choiceCanvas)
        {
            roomClearBanner = choiceCanvas.GetComponentInChildren<CasinoRoomClearBanner>(true);
            reelResultNotice = choiceCanvas.GetComponentInChildren<CasinoReelResultNotice>(true);
            lowPowerWarning = choiceCanvas.GetComponentInChildren<CasinoLowPowerWarning>(true);
            combatHud = choiceCanvas.GetComponentInChildren<CasinoCombatHud>(true);
            routeMap = choiceCanvas.GetComponentInChildren<CasinoRouteMap>(true);
            if (routeMap) routeMap.Initialize(EnterRouteRoom);
            var eventObject = new GameObject("选择界面输入");
            eventObject.transform.SetParent(transform, false);
            eventObject.AddComponent<EventSystem>();
            eventObject.AddComponent<InputSystemUIInputModule>();
        }
        arena = new GameObject(weaponGym?"练习场":"赌场灰盒").transform;
        arena.SetParent(transform);
        if (!view)
        {
            var cameraObject = new GameObject("赌场摄像机");
            cameraObject.transform.SetParent(transform);
            view = cameraObject.AddComponent<Camera>();
            view.orthographic = false;
            view.fieldOfView = 42f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.046f, .025f, .067f);
            view.transform.position = new Vector3(0, 20, -15);
            view.transform.LookAt(Vector3.zero);
        }
        if (!view.TryGetComponent(out cameraFraming)) cameraFraming = view.gameObject.AddComponent<CasinoCameraFraming>();
        if (choiceCanvas) choiceCanvas.Initialize(MenuFont());
        if (!weaponGym && art && art.environmentStyle && art.environmentStyle.lightingPrefab)
            art.environmentStyle.CreateLighting(transform, view);
        else if(!weaponGym)
        {
            var light = new GameObject("暖色主光").AddComponent<Light>();
            light.transform.SetParent(transform);
            light.type = LightType.Directional;
            light.color = new Color(1, .79f, .67f);
            light.intensity = 1.6f;
            light.transform.rotation = Quaternion.Euler(55, -30, 0);
            if (!weaponGym && art && art.environmentStyle) art.environmentStyle.ApplySettings(view);
        }
        cameraFraming.ResetZoom();
        cameraHome = view.transform.position;
        if(!weaponGym){ BuildArena(); LoadRoomPool(); }
        Restart();
    }

    Transform Shape(PrimitiveType type, string title, Vector3 pos, Vector3 size, Color color, Transform parent)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = title;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = size;
        Destroy(obj.GetComponent<Collider>());
        
        if (!materials.TryGetValue(color, out Material material))
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader)
                shader = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.defaultMaterial.shader;
            material = new Material(shader);
            material.SetColor("_BaseColor", color);
            materials.Add(color, material);
        }
        obj.GetComponent<Renderer>().sharedMaterial = material;
        return obj.transform;
    }

    Transform Box(string title, Vector3 pos, Vector3 size, Color color, Transform parent)
    {
        var result=Shape(PrimitiveType.Cube,title,pos,size,color,parent);
        if(art&&art.wall&&(title=="后墙"||title=="护栏"))
        {
            result.GetComponent<Renderer>().enabled=false;
            var visual=Instantiate(art.wall,result,false).transform;
            if(size.z>size.x)visual.localRotation=Quaternion.Euler(0,90,0);
        }
        return result;
    }

    void BuildArena()
    {
        if (AddVisual(VisualSource("赌场场景", art ? art.arena : null), arena))
        {
            arena.localScale = new Vector3(ArenaScale, 1, ArenaScale);
            return;
        }
        Color dark = new Color(.15f, .085f, .19f);
        Color wine = new Color(.29f, .064f, .12f);
        for (int x = -10; x <= 10; x++)
        for (int z = -7; z <= 7; z++)
        {
            Color tile = Mathf.Abs(x) < 7 && Mathf.Abs(z) < 5 ? wine : dark;
            Box("地砖", new Vector3(x, -.17f, z), new Vector3(.98f, .3f, .98f),
                tile * ((x + z) % 2 == 0 ? .85f : 1), arena);
        }
        for (int x = -10; x <= 10; x++)
        {
            Box("后墙", new Vector3(x, .82f, 7.6f), new Vector3(.96f, 1.7f, .75f), dark, arena);
            if (x % 4 == 0)
                Box("金色壁灯", new Vector3(x, 1.35f, 7.13f), new Vector3(.27f, .43f, .16f), Gold, arena);
        }
        foreach (int side in new[] { -1, 1 })
        {
            Box("护栏", new Vector3(side * 10.65f, .31f, 0), new Vector3(.34f, .65f, 15), Purple, arena);
            for (int i = 0; i < 3; i++)
            {
                var machine = Box("老虎机", new Vector3(side * (3 + i * 2), 1, 6.55f),
                    new Vector3(1, 1.9f, .7f), Purple, arena);
                for (int j = -1; j <= 1; j++)
                    Box("转轮", new Vector3(j * .28f, .12f, -.53f), new Vector3(.22f, .23f, .08f), Gold, machine);
            }
        }
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI / 16;
            Box("轮盘地面装饰", new Vector3(Mathf.Cos(angle) * 4, .005f, Mathf.Sin(angle) * 4),
                new Vector3(.21f, .02f, .21f), i % 2 == 0 ? Gold : Red, arena);
        }
        arena.localScale = new Vector3(ArenaScale, 1, ArenaScale);
    }

    void Restart()
    {
        CloseDeveloperMenu();
        ResetDeveloperRules();
        developerOneHitKill = false;
        if (roomClearBanner) roomClearBanner.Hide();
        ClearActors();
        cameraFraming.ResetZoom();
        ResetRoomDraw();
        bag.Clear();
        ResetRewards();
        cleared = reel = score = slot = 0;
        bankedPoints = 0;
        buff = debuff = rule = -1;
        PlayerStats = balance.CreateCharacterStats();
        ApplyPermanentSkills();
        gold = runSettings.startingGold;
        runSettled = false;
        rewardFromShop = false;
        ResetColumns();
        if (!gym && routeMap) routeMap.ResetMap();
        phase = gym ? Phase.Gym : Phase.Home;
        if(weaponGym) StartWeaponGym();
    }

    void ClearActors()
    {
        ResetDroppedCoins();
        ResetDungeonState();
        ClearRuleVisuals();
        if (actors) { actors.gameObject.SetActive(false); Destroy(actors.gameObject); }
        cat = null;
        playerHitFeedback = null;
        visualWeapon = null;
        heldModel = null;
        heldAnimator = null;
        view.transform.position = cameraHome;
        actors = new GameObject("房间实体").transform;
        actors.SetParent(transform);
        enemies.Clear();
        shots.Clear();
        damageNumbers.Clear();
        ResetBuildRoom();
        effects.Clear();
        effectEnds.Clear();
        helper = null;
        mouseHelperModel = null;
    }

    string WeaponName(Weapon w) => w.variant < 0 ? Weapons[w.type] : VariantNames[w.type][w.variant];
    static string WeaponDisplayName(int type, int variant) => T("weapon." + type + "." + (variant + 1));
    static string WeaponDisplayName(Weapon weapon) => WeaponDisplayName(weapon.type, weapon.variant);

    void Route()
    {
        if (routeMap) routeMap.BeginSelection();
        phase = Phase.Route;
    }

    void EnterRouteRoom(CasinoRouteMap.RoomType room)
    {
        if (phase != Phase.Route) return;
        if (room == CasinoRouteMap.RoomType.End) { boss=true; phase=Phase.Won; BankScore(); return; }
        if (!gym) { BeginDungeon(room); return; }
        switch (room)
        {
            case CasinoRouteMap.RoomType.Boss: StartFight(true); break;
            case CasinoRouteMap.RoomType.Battle: StartFight(false); break;
            case CasinoRouteMap.RoomType.ToughBattle: StartFight(false, risky: true); break;
            case CasinoRouteMap.RoomType.Event: phase = Phase.Event; break;
            case CasinoRouteMap.RoomType.Shop: EnterShop(); break;
        }
    }

    void StartFight(bool isBoss, bool risky = false, bool gymEncounter = false)
    {
        ClearActors();
        boss = isBoss;
        PrepareDeveloperRoomRule(isBoss);
        eliteRoom = risky;
        phase = Phase.Fight;
        BuildCat(weaponGym ? new Vector3(0,0,-1.6f) : CreateRoom(isBoss));
        ResetWeaponRoom();
        lastHurt = Time.time;
        hurtUntil = rageUntil = 0;
        foreach (Weapon weapon in bag) weapon.nextAttackAt = 0;
        PlayerStats.RefillDash();
        dashLeft = charge = sigilTime = rageDamage = 0;
        shield = false;
        ResetRoomRules();
        InitializeRuleVisuals();
        if (developerRoomRule == 0 && ActiveRule == 0) UpdateRoomRules(0);
        if (boss) Spawn(Kind.Roulette, Vector3.zero);
        else if (gymEncounter) SpawnGymEnemies();
        else
        {
            CasinoBalance.FloorEncounter encounter = balance.EncounterAt(cleared);
            int count = Mathf.Max(1, encounter?.enemyCount ?? (3 + cleared / 2));
            count += Mathf.Max(0, balance.globalEnemyCountBonus);
            if (risky) count += Mathf.Max(0, encounter?.extraEnemies ?? 2);
            for (int i = 0; i < count; i++)
                Spawn(SelectFloorEnemy(encounter, i), EnemySpawn(i, count));
        }
    }

    Kind SelectFloorEnemy(CasinoBalance.FloorEncounter encounter, int spawnIndex)
    {
        var pool = encounter?.enemies;
        if (pool != null && pool.Length > 0)
        {
            int index = encounter.spawnMode == CasinoBalance.EnemySpawnMode.InOrder
                ? spawnIndex % pool.Length : Random.Range(0, pool.Length);
            int kind = (int)pool[index].type;
            if (kind >= 0 && kind < (int)Kind.Roulette) return (Kind)kind;
        }
        return (Kind)Random.Range(0, Mathf.Min((int)Kind.Roulette, 3 + cleared));
    }

    void BuildCat(Vector3 position)
    {
        cat = new GameObject("只剩一命的猫").transform;
        cat.SetParent(actors);
        cat.position = position;
        CenterCameraOnCat();
        var model = new GameObject("主角模型").transform;
        model.SetParent(cat, false);
        if (!AddVisual(VisualSource("主角猫", art ? art.cat : null), model)) BuildCatGreybox(model);
        if (!model.GetComponentInChildren<CasinoCreatureOutline>(true))
            model.gameObject.AddComponent<CasinoCreatureOutline>();
        BindOcclusionSilhouette(model, true);
        playerHitFeedback = model.gameObject.AddComponent<CasinoHitFeedback>();
    }

    void BuildCatGreybox(Transform model)
    {
        Color fur = new Color(.19f, .17f, .25f);
        Box("身体", new Vector3(0, .35f, -.12f), new Vector3(.61f, .62f, .66f), fur, model);
        Box("头部", new Vector3(0, .78f, .18f), new Vector3(.68f, .48f, .53f), fur, model);
        foreach (int side in new[] { -1, 1 })
        {
            Box("耳朵", new Vector3(side * .23f, 1.08f, .17f), new Vector3(.17f, .26f, .2f), fur, model)
                .localRotation = Quaternion.Euler(0, 0, -side * 18);
            Box("眼睛", new Vector3(side * .16f, .81f, .46f), new Vector3(.1f, .09f, .035f), Gold, model);
        }
        Box("围巾", new Vector3(0, .57f, .01f), new Vector3(.66f, .13f, .68f), Red, model);
        Box("尾巴", new Vector3(0, .42f, -.61f), new Vector3(.16f, .17f, .55f), fur, model)
            .localRotation = Quaternion.Euler(32, 20, 0);
    }

    GameObject VisualSource(string slotName, GameObject fallback)
    {
        Transform slot = artSlots ? artSlots.Find(slotName) : null;
        if (fallback) return fallback;
        if (slot)
            foreach (Transform child in slot)
                if (child.gameObject.activeSelf) return child.gameObject;
        return fallback;
    }

    bool AddVisual(GameObject prefab, Transform parent)
    {
        if (!prefab) return false;
        Instantiate(prefab, parent, false);
        return true;
    }

    Transform Effect(GameObject prefab, PrimitiveType type, string title, Vector3 position,
        Vector3 greyboxSize, Vector3 artScale, Color color)
    {
        if (!prefab) return Shape(type, title, position, greyboxSize, color, actors);
        var root = new GameObject(title).transform;
        root.SetParent(actors, false);
        root.localPosition = position;
        root.localScale = artScale;
        AddVisual(prefab, root);
        return root;
    }

    void Spawn(Kind kind, Vector3 position)
    {
        var body = new GameObject(EnemyNames[(int)kind]).transform;
        body.SetParent(actors);
        body.position = position;
        var model = new GameObject("生物模型").transform;
        model.SetParent(body, false);
        float size = kind == Kind.Roulette ? 2.5f : kind == Kind.Bruiser ? 1.45f : .85f;
        Color color = kind == Kind.Chip ? Gold : kind == Kind.Dice ? new Color(.85f, .76f, .63f) :
            kind == Kind.Scale || kind == Kind.Roulette ? Purple : Red;
        GameObject visual = !art ? null : kind switch
        {
            Kind.Cards => art.cards, Kind.Dice => art.dice, Kind.Chip => art.chip, Kind.Scale => art.scale,
            Kind.Guard => art.guard, Kind.Bruiser => art.bruiser, Kind.Roulette => art.rouletteDemon,
            _ => null
        };
        if (!AddVisual(VisualSource(EnemyNames[(int)kind], visual), model))
        {
            Box("身体", Vector3.up * size * .5f, Vector3.one * size, color, model);
            Box("面部", new Vector3(0, size * .74f, -size * .51f), new Vector3(size * .63f, .15f, .03f), Gold, model);
            if (kind == Kind.Roulette)
                Shape(PrimitiveType.Cylinder, "轮盘", Vector3.up * 2.52f, new Vector3(2.9f, .15f, 2.9f), Gold, model);
        }
        model.gameObject.AddComponent<CasinoCreatureOutline>();
        BindOcclusionSilhouette(model, false);
        if (kind == Kind.Scale)
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI / 12;
                Box("保护范围", new Vector3(Mathf.Cos(angle) * 3.4f, .019f, Mathf.Sin(angle) * 3.4f),
                    new Vector3(.16f, .022f, .16f), Purple, body);
            }
        float health = kind == Kind.Roulette ? balance.bossHealth :
            (kind == Kind.Bruiser ? balance.bruiserHealth : balance.normalHealth + cleared * balance.healthPerRoom) +
            Mathf.Max(0, balance.globalEnemyHealthBonus);
        health *= 1 + difficulty * runSettings.difficultyHealthStep;
        enemies.Add(new Enemy { body = body, kind = kind, hp = health, timer = Random.Range(.6f, 1.7f),
            feedback = model.gameObject.AddComponent<CasinoHitFeedback>() });
    }

    Vector3 Clamp(Vector3 p) => dungeon != null ? ClampDungeon(p) : new Vector3(Mathf.Clamp(p.x, -9.6f * ArenaScale, 9.6f * ArenaScale), 0,
        Mathf.Clamp(p.z, -6.5f * ArenaScale, 6.1f * ArenaScale));

    void Update()
    {
        if (fullResetInProgress) return;
        if (HandleDeveloperInput()) return;
        if (phase==Phase.Fight||phase==Phase.Explore||phase==Phase.Clear||phase==Phase.Reels||phase==Phase.Loot||phase==Phase.Replace)
            TickDroppedCoins(Mathf.Min(Time.deltaTime,.05f));
        if (gym && Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
        {
            Restart();
            return;
        }
        if (phase == Phase.Clear || phase == Phase.Reels)
        {
            float clearDelta = Mathf.Min(Time.deltaTime, .05f);
            HandlePlayer(clearDelta);
            UpdateWeaponEffects(clearDelta);
            UpdateShots(clearDelta);
            for (int i = effects.Count - 1; i >= 0; i--)
                if (Time.time >= effectEnds[i])
                {
                    if (effects[i]) Destroy(effects[i].gameObject);
                    effects.RemoveAt(i); effectEnds.RemoveAt(i);
                }
            if (PlayerStats.Health <= 0)
            {
                if (roomClearBanner) roomClearBanner.Hide();
                phase = Phase.Lost;
                if (!gym) { gold = 0; BankScore(); }
                return;
            }
            if (phase == Phase.Clear && (!roomClearBanner || roomClearBanner.Advance(Time.unscaledDeltaTime)))
                ContinueRoomClear();
            else if (phase == Phase.Reels && Time.unscaledTime >= reelsEndAt)
            {
                if (!reelResultShown)
                {
                    reelResultShown = true;
                    if (reelResultNotice) reelResultNotice.Show(ReelResultEnglish());
                }
                else if (!reelResultNotice || reelResultNotice.Finished)
                {
                    if (dungeon != null) ResumeDungeon();
                    else OpenChest();
                }
            }
            return;
        }
        if (phase == Phase.Explore) { TickDungeon(Mathf.Min(Time.deltaTime, .05f)); return; }
        if (phase != Phase.Fight) return;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        for (int i = effects.Count - 1; i >= 0; i--)
            if (Time.time >= effectEnds[i])
            {
                if (effects[i]) Destroy(effects[i].gameObject);
                effects.RemoveAt(i);
                effectEnds.RemoveAt(i);
            }
        HandlePlayer(dt);
        UpdateRoomRules(dt);
        UpdateWeaponEffects(dt);
        UpdateRoulette(dt);
        if(!weaponGym) UpdateEnemies(dt);
        UpdateShots(dt);
        UpdateBuildEffects();
        if (PlayerStats.Health <= 0)
        {
            phase = Phase.Lost;
            if (!gym) { gold = 0; BankScore(); }
        }
        else if (enemies.Count == 0 && !promoCaptureActive)
        {
            foreach (Weapon weapon in bag) weapon.energy = MaxEnergy(weapon);
            MarkDungeonRoomClear();
            if (!gym)
            {
                if (boss) score += 500;
                else
                {
                    cleared++;
                    score += 100;
                }
                GainGold(boss ? runSettings.bossGold : runSettings.battleGold);
                if (eliteRoom) Discover("challenge.elite");
                if (boss) Discover("challenge.boss");
            }
            if (roomClearBanner && roomClearBanner.Play())
                phase = Phase.Clear;
            else
                ContinueRoomClear();
        }
    }

    void ContinueRoomClear()
    {
        if (gym) phase = Phase.Won;
        else
        {
            UpdateReel();
            rerollCount = 0;
            reelResultShown = false;
            if (reelResultNotice) reelResultNotice.Hide();
            StartReelAnimation();
            phase = Phase.Reels;
        }
    }

    void LateUpdate()
    {
        if (fullResetInProgress) return;
        cameraFraming.TickZoom(phase == Phase.Fight || phase == Phase.Clear || phase == Phase.Reels, Time.unscaledDeltaTime);
        if (cat) CenterCameraOnCat();
        UpdateCombatHud();
        if (lowPowerWarning)
            lowPowerWarning.Present(cat, view, phase == Phase.Fight && !developerMenu &&
                bag.Count > 0 && bag[slot].energy <= 0);
        damageNumbers.RemoveAll(number => Time.time >= number.EndTime);
        SyncHeldModel();
        UpdateRuleVisuals();
        cameraFraming.RouteBackdropActive = phase == Phase.Route;
        if (choiceCanvas) DrawChoices();
        HidePromoUi();
    }

    void CenterCameraOnCat()
    {
        cameraFraming.Follow(cat.position);
    }

    void OnDisable()
    {
        CloseDeveloperMenu();
        if (cameraFraming) cameraFraming.RouteBackdropActive = false;
    }

    void UpdateReel()
    {
        updatedColumn = reel++ % ReelNames.Length;
        RollColumn(updatedColumn);
    }

    string ReelValue(int column)
    {
        if (column == 0)
        {
            return BuffText();
        }
        if (column == 1) return DebuffText();
        return RoomRuleText(rule);
    }

    string RoomRuleText(int index) => index switch
    {
        -1 => T("common.inactive"),
        3 => T(Rules[index], balance.enemyDamageFreeSeconds),
        4 => T(Rules[index], balance.mouseSummonSeconds),
        _ => T(Rules[index])
    };

    void OpenChest()
    {
        RollWeaponOffers();
        phase = Phase.Loot;
    }

    void RollWeaponOffers()
    {
        var pool = new List<Weapon>();
        for (int type = 0; type < VariantNames.Length; type++)
            for (int variant = 0; variant < VariantNames[type].Length; variant++)
                pool.Add(CreateWeapon(type, variant));
        for (int i = 0; i < offers.Length; i++)
        {
            int index = Random.Range(0, pool.Count);
            offers[i] = pool[index];
            pool.RemoveAt(index);
        }
    }

    void HandlePlayer(float dt)
    {
        if (promoCaptureActive) { HandlePromoPlayer(dt); return; }
        var keys = Keyboard.current;
        var mouse = Mouse.current;
        Vector2 moveInput = Vector2.zero;
        int nextSlot = slot;
        if (mouse != null && bag.Count > 1)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0)
            {
                int direction = scroll > 0 ? -1 : 1;
                nextSlot = (slot + direction + bag.Count) % bag.Count;
            }
        }
        if (keys != null)
        {
            moveInput = new Vector2((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
            int numberSlot = keys.digit1Key.wasPressedThisFrame ? 0 :
                keys.digit2Key.wasPressedThisFrame ? 1 : keys.digit3Key.wasPressedThisFrame ? 2 : -1;
            if (numberSlot >= 0 && numberSlot < bag.Count) nextSlot = numberSlot;
        }
        if (nextSlot != slot)
        {
            ReleaseCerberus(bag[slot]);
            slot = nextSlot;
            charge = specialCharge = 0;
        }
        if (mouse != null)
        {
            Ray ray = view.ScreenPointToRay(mouse.position.ReadValue());
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance))
            {
                Vector3 aim = ray.GetPoint(distance) - cat.position;
                if (aim.sqrMagnitude > .01f) cat.rotation = Quaternion.LookRotation(aim);
            }
        }
        Vector3 move = CameraRelativeMove(moveInput);
        PlayerStats.RecoverDash(dt, balance.dashCooldown);
        if (keys != null && (keys.leftShiftKey.wasPressedThisFrame || keys.rightShiftKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)
            && dashLeft <= 0 && PlayerStats.TrySpendDash())
        {
            dashDirection = move == Vector3.zero ? cat.forward : move;
            dashLeft = balance.dashDuration;
            dashTargets.Clear();
        }
        float walk = PlayerStats.Get(CasinoStat.MoveSpeed) *
            Mathf.Max(.05f, 1 + (ActiveBuff == 1 ? runSettings.speedBuff : 0) -
                (ActiveDebuff == 2 ? runSettings.speedDebuff : 0));
        stillTime = move == Vector3.zero && dashLeft <= 0 ? stillTime + dt : 0;
        if (Time.time < rouletteEffectUntil && rouletteEffect == 2) walk *= 1.25f;
        if (Time.time < dashBoostUntil) walk *= 1 + balance.postDashSpeedBonus;
        Vector3 previous = cat.position;
        bool dashing = dashLeft > 0;
        cat.position = MovePlayerThroughMap(previous, previous + (dashing ? dashDirection * balance.dashSpeed : move * walk) * dt);
        if (dashing && ActiveRule == 2) PierceDash(previous, cat.position);
        UpdateBuildInput(keys, move == Vector3.zero);
        if (mouse != null && !dashing && !multiHandActive &&
            !(phase == Phase.Reels && UnityEngine.EventSystems.EventSystem.current &&
              UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
        {
            HandleWeaponInput(mouse, dt, move == Vector3.zero);
        }
        for (int i = 0; i < bag.Count; i++)
            if (i != slot && !multiHandActive)
                bag[i].energy = Mathf.Min(MaxEnergy(bag[i]), bag[i].energy + dt *
                    balance.spareRecoveryPerSecond);
        if (ActiveRule == 3 && Time.time - lastHurt >= balance.enemyDamageFreeSeconds) shield = true;
        if (ActiveRule == 4)
        {
            if (!helper)
            {
                sigilTime = Vector3.Distance(cat.position, Sigil) < 1.15f ? sigilTime + dt : 0;
                if (sigilTime >= balance.mouseSummonSeconds)
                {
                    helper = SpawnMouseHelper();
                    sigil.gameObject.SetActive(false);
                }
            }
            UpdateMouseHelper(dt);
        }
        dashLeft = Mathf.Max(0, dashLeft - dt);
        if (dashing && dashLeft <= 0 && Owns(Relic.DashRush))
            dashBoostUntil = Time.time + balance.postDashSpeedDuration;
    }

    Vector3 CameraRelativeMove(Vector2 input)
    {
        if (input == Vector2.zero) return Vector3.zero;
        Transform camera = view.transform;
        // Each axis lies on the floor and projects along just one screen axis.
        Vector3 right = Vector3.Cross(Vector3.up, camera.up);
        Vector3 up = Vector3.Cross(camera.right, Vector3.up);
        if (right.sqrMagnitude < .0001f) right = Vector3.ProjectOnPlane(camera.right, Vector3.up);
        if (up.sqrMagnitude < .0001f) up = Vector3.ProjectOnPlane(camera.up, Vector3.up);
        if (Vector3.Dot(right, camera.right) < 0) right = -right;
        if (Vector3.Dot(up, camera.up) < 0) up = -up;
        return (right.normalized * input.x + up.normalized * input.y).normalized;
    }

    void Attack(bool special, bool still)
    {
        if (Time.time < bag[slot].nextAttackAt) return;
        AttackWith(bag[slot], special, still);
    }

    float AttackWith(Weapon w, bool special, bool still, bool multiHand = false)
    {

        CasinoBalance.WeaponTuning tuning = Tuning(w);
        if (Is(w, 3, 0) && !special && !PayChipHealth(Mechanics(w).healthCost)) return 0;
        AttackDamage damage = WeaponPower(w, TunedValue(w.type == 4 ? 39 : w.type == 0 ? 27 : 23, tuning?.baseDamage), tuning);
        if (special) damage *= 1.65f;
        if (!multiHand && !special && UsesLeftCharge(w)) damage *= 1 + Mathf.Min(charge, 1.25f);
        if (still && ActiveRule == 1) damage *= 1 + Mathf.Min(runSettings.stillDamageLimit, stillTime * runSettings.stillDamagePerSecond);

        if (RuleRaging) damage *= 1.4f;
        if (Time.time < rouletteEffectUntil && rouletteEffect == 0) damage *= 1.25f;
        if (Owns(Relic.SpringFist) && Time.time - lastPlayerAttackAt >= 3) damage *= balance.springFistDamageMultiplier;
        lastPlayerAttackAt = Time.time;
        float wear = TunedValue(Wear(w, special), special ? tuning?.specialWear : tuning?.primaryWear);
        if (special && Is(w, 3, 2))
        {
            var config = Mechanics(w);
            wear = Mathf.Lerp(Mathf.Max(config.allInMinimumWear, wear), w.energy,
                Mathf.Clamp01(specialCharge / Mathf.Max(.01f, config.chargeTime)));
        }
        wear *= (tuning?.wearMultiplier ?? 1) * (ActiveDebuff == 1 ? 1 + runSettings.wearDebuff : 1);
        if (multiHand) wear = Mathf.Max(1, wear);
        w.energy = weaponGym ? MaxEnergy(w) : special && Is(w, 3, 2) && specialCharge >= Mechanics(w).chargeTime ? 0 :
            Mathf.Max(0, w.energy - wear);
        float interval = TunedValue(AttackInterval(w, special), special ? tuning?.specialInterval : tuning?.primaryInterval);
        if (Owns(Relic.Tempo))
        {
            if (Time.time - tempoLastAttackAt > Mathf.Max(1f, tempoPreviousInterval * 1.5f)) tempoStartedAt = Time.time;
            tempoLastAttackAt = Time.time;
        }
        float cooldown = Mathf.Max(.01f, interval * (tuning?.intervalMultiplier ?? 1) / WeaponAttackSpeed(w));
        tempoPreviousInterval = cooldown;
        w.nextAttackAt = Time.time + cooldown;
        PlayWeaponAttack(tuning, special, damage, w);
        return cooldown;
    }

    float HitEnemy(Enemy enemy, AttackDamage damage, CasinoBalance.WeaponTuning source = null, Vector3? hitDirection = null)
    {
        // Override the final hit so criticals, weapon modifiers and low Energy cannot scale it.
        if (developerOneHitKill) damage = new AttackDamage(DeveloperOneHitDamage, damage.Critical, damage.LowPower);
        if (enemy.hp <= 0 || damage.Amount <= 0) return 0;
        if (enemy.kind != Kind.Scale && enemies.Exists(other => other.kind == Kind.Scale &&
            Vector3.Distance(other.body.position, enemy.body.position) < 3.4f)) return 0;
        float dealt = Mathf.Min(enemy.hp, damage.Amount);
        if(weaponGym){
            if(labHits++==0) labStart=Time.time;
            labTotal+=dealt;
            labLast=dealt;
            LabSound(source?.hitSound,2);
        }
        else enemy.hp -= damage.Amount;
        if (dealt > 0)
        {
            AddDamageNumber(enemy, developerOneHitKill ? damage.Amount : dealt, damage.Critical, damage.LowPower);
            if (enemy.feedback) enemy.feedback.Play(balance.enemyHitColor, balance.enemyHitFlashDuration);
            Vector3 direction = hitDirection ?? (enemy.body.position - cat.position);
            direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = cat.forward;
            enemy.pushVelocity = direction.normalized * (balance.enemyHitPushDistance /
                Mathf.Max(.01f, balance.enemyHitPushDuration));
            enemy.pushUntil = Time.time + balance.enemyHitPushDuration;
        }
        source ??= executingWeapon;
        TrackElementalBurst(enemy, dealt, source);
        if (source != null)
            PlayWeaponEffect(source.hitEffect, enemy.body.position + Vector3.up * .45f, Quaternion.identity, source.effectLifetime);
        if (ActiveRule == 5 && Time.time >= rageUntil)
        {
            rageDamage += damage.Amount;
            if (rageDamage >= 100) { rageDamage = 0; rageUntil = Time.time + 7; }
        }
        if (enemy.hp > 0) return dealt;
        if (enemy.warning) Destroy(enemy.warning.gameObject);
        Flash(enemy.body.position, 1.2f, Gold, .2f);
        Destroy(enemy.body.gameObject, balance.enemyHitFlashDuration);
        if(!enemies.Remove(enemy))return dealt;
        score += 20;
        DropEnemyCoins(enemy.kind,enemy.body.position);
        return dealt;
    }

    void Hurt(float damage, Vector3 origin)
    {
        if (Time.time < hurtUntil || dashLeft > 0) return;
        if (BlockWithWeaponShield(origin)) return;
        damage = Mathf.Max(0, damage - PlayerStats.Get(CasinoStat.Defense) -
            (ActiveBuff == 2 ? runSettings.defenseBuff : 0));
        if (damage <= 0 || PlayerStats.RollDodge()) return;
        hurtUntil = Time.time + balance.playerHitInvulnerability;
        lastHurt = Time.time;
        if (shield) { shield = false; return; }
        PlayerStats.LoseHealth(damage);
        if (playerHitFeedback)
            playerHitFeedback.Play(balance.playerHitColor, balance.playerHitFlashDuration,
                balance.playerHitShakeDuration, balance.playerHitShakeDistance);
        Flash(cat.position, 1.4f, Red, .18f);
    }

    void UpdateEnemies(float dt)
    {
        foreach (Enemy enemy in enemies)
        {
            bool beingPushed = Time.time < enemy.pushUntil;
            if (beingPushed)
            {
                float pushStep = Mathf.Min(dt, enemy.pushUntil - Time.time);
                enemy.body.position = CasinoRoomCollision.Move(enemy.body.position, Clamp(enemy.body.position + enemy.pushVelocity * pushStep), enemy: true);
            }
            Vector3 pos = enemy.body.position;
            Vector3 toCat = cat.position - pos;
            float distance = toCat.magnitude;
            Vector3 direction = toCat.normalized;
            enemy.timer -= dt;
            if (enemy.windup > 0)
            {
                enemy.windup -= dt;
                if (enemy.kind == Kind.Dice && enemy.windup <= 2.65f && distance < AttackRadius(enemy.kind)
                    && enemy.timer <= 0)
                {
                    Hurt(7, pos);
                    enemy.timer = .75f;
                }
                if (enemy.windup > 0) continue;
                Vector3 target = enemy.warning.position;
                Destroy(enemy.warning.gameObject);
                enemy.warning = null;
                float radius = AttackRadius(enemy.kind);
                Flash(target, radius * 2, Gold, .17f);
                target.y = 0;
                if (enemy.kind != Kind.Dice && Vector3.Distance(cat.position, target) < radius)
                    Hurt(enemy.kind == Kind.Roulette ? 23 : enemy.kind == Kind.Bruiser ? 19 : 12, pos);
                if (enemy.kind == Kind.Dice || enemy.kind == Kind.Roulette)
                {
                    int count = enemy.kind == Kind.Dice ? Random.Range(1, 7) : enemy.hp < 225 ? 18 : 12;
                    for (int i = 0; i < count; i++)
                        Fire(pos, Quaternion.Euler(0, i * 360f / count + enemy.hits * 13, 0) * Vector3.forward,
                            6.5f, 9, true);
                }
                enemy.timer = enemy.kind == Kind.Dice ? 5 : enemy.kind == Kind.Roulette ? 1.2f : 1.1f;
                enemy.hits++;
                continue;
            }
            if (enemy.kind == Kind.Cards)
            {
                if (enemy.timer <= 0) { Fire(pos, direction, 8, 9, true); enemy.timer = 1.4f; }
                continue;
            }
            if (enemy.kind == Kind.Scale) continue;
            if (enemy.kind == Kind.Dice && enemy.hits > 0 && enemy.timer > 0) continue;
            if (enemy.kind == Kind.Roulette || distance < AttackRadius(enemy.kind) * .8f)
            {
                if (enemy.timer <= 0)
                {
                    enemy.windup = enemy.kind == Kind.Dice ? 3 : enemy.kind == Kind.Roulette ? .9f : .6f;
                    Vector3 target = enemy.kind == Kind.Roulette ? cat.position : pos;
                    if (enemy.kind == Kind.Bruiser)
                        target += direction * .6f + Vector3.Cross(Vector3.up, direction) * (enemy.hits % 2 == 0 ? -.65f : .65f);
                    enemy.warning = Disc(target,
                        AttackRadius(enemy.kind) * 2, Red, VisualSource("攻击预警", art ? art.attackWarning : null));
                }
            }
            else if (!beingPushed)
            {
                float pace = enemy.kind == Kind.Chip ? 3.8f : enemy.kind == Kind.Bruiser ? 2 : 2.7f;
                Vector3 separation = Vector3.zero;
                foreach (Enemy other in enemies)
                {
                    Vector3 gap = pos - other.body.position;
                    if (gap.sqrMagnitude > .001f && gap.sqrMagnitude < 1) separation += gap.normalized;
                }
                enemy.body.position = CasinoRoomCollision.Move(pos, Clamp(pos + (direction + separation * .6f) * (pace * dt)), enemy: true);
            }
        }
    }

    static float AttackRadius(Kind kind) => kind == Kind.Roulette ? 2.65f :
        kind == Kind.Dice ? 2.5f : kind == Kind.Bruiser ? 2.1f : 1.25f;

    Transform Disc(Vector3 position, float diameter, Color color, GameObject prefab)
    {
        position.y = .041f;
        return Effect(prefab, PrimitiveType.Cylinder, "地面提示", position,
            new Vector3(diameter, .025f, diameter), new Vector3(diameter, 1, diameter), color);
    }

    void Flash(Vector3 position, float diameter, Color color, float duration)
    {
        var effect = Disc(position, diameter, color, VisualSource("命中特效", art ? art.hitEffect : null));
        effect.position += Vector3.up * .025f;
        effects.Add(effect);
        effectEnds.Add(Time.time + duration);
    }

    Shot Fire(Vector3 from, Vector3 direction, float velocity, AttackDamage damage, bool hostile, float blast = 0, float homing = 0,
        CasinoBalance.WeaponTuning source = null, bool recordForAfterimage = true, bool ignoreObstacles = false)
    {
        if (!hostile && recordEcho && recordForAfterimage)
        {
            var echoSource = source ?? executingWeapon;
            float echoVelocity = velocity, echoBlast = blast;
            Vector3 echoOrigin = from;
            RecordAfterimageAttack(() => Fire(echoOrigin, direction, echoVelocity, damage, false, echoBlast, homing, echoSource, ignoreObstacles: ignoreObstacles));
        }
        if (!hostile)
        {
            source ??= executingWeapon;
            if (blast > 0) blast = Mathf.Max(.01f, blast * PlayerStats.Get(CasinoStat.Range) * (source?.rangeMultiplier ?? 1) * RangeRuleMultiplier);
            velocity *= Mathf.Max(.05f, source?.projectileSpeedMultiplier ?? 1);
        }
        from.y = .48f;
        GameObject projectile = !hostile && source != null && source.projectileModel ? source.projectileModel :
            VisualSource(hostile ? "敌方弹丸" : "玩家弹丸",
                art ? (hostile ? art.enemyProjectile : art.playerProjectile) : null);
        var body = Effect(projectile, PrimitiveType.Cube,
            hostile ? "敌方扑克牌" : "玩家射弹", from, new Vector3(.21f, .16f, .37f), Vector3.one, hostile ? Red : Gold);
        if (direction != Vector3.zero) body.rotation = Quaternion.LookRotation(direction);
        var shot = new Shot { body = body, velocity = direction * velocity, life = blast > 0 ? .62f : 1.65f,
            damage = damage, hostile = hostile, ignoreObstacles = ignoreObstacles, blast = blast, homing = homing, source = source };
        shots.Add(shot);
        return shot;
    }

    void UpdateShots(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot shot = shots[i];
            Vector3 previous = shot.body.position;
            SteerShot(shot, previous, dt);
            shot.body.position += shot.velocity * dt;
            Vector3 pos = shot.body.position;
            shot.life -= dt;
            CasinoBreakable directProp=null;
            bool hitCover = !shot.ignoreObstacles && CasinoRoomCollision.ClipShot(previous, ref pos, shot.hostile,out directProp);
            shot.body.position = pos;
            bool remove = hitCover || shot.life <= 0 || (dungeon != null ? !dungeon.Contains(pos) :
                Mathf.Abs(pos.x) > 10.5f * ArenaScale || Mathf.Abs(pos.z) > 7.5f * ArenaScale);
            if (shot.hostile)
            {
                if (SegmentDistance(cat.position, previous, pos) < .45f && (!hitCover || Vector3.Dot(cat.position - pos, shot.velocity) <= 0))
                {
                    Hurt(shot.damage.Amount, cat.position - shot.velocity.normalized);
                    remove = true;
                }
            }
            else
            {
                for (int j = enemies.Count - 1; j >= 0; j--)
                {
                    Enemy enemy = enemies[j];
                    if (hitCover && Vector3.Dot(enemy.body.position - pos, shot.velocity) > 0) continue;
                    if (shot.chipHits != null && shot.chipHits.Contains(enemy)) continue;
                    if (SegmentDistance(enemy.body.position, previous, pos) > (enemy.kind == Kind.Roulette ? 1.3f : .57f)) continue;
                    remove = shot.chipOwner == null || ResolveChipHit(shot, enemy);
                    remove |= hitCover;
                    if (shot.chipOwner == null && shot.blast <= 0) HitEnemy(enemy, shot.damage, shot.source, shot.velocity);
                    break;
                }
                if (remove && shot.blast > 0)
                {
                    Flash(pos, shot.blast * 2, Gold, .18f);
                    CasinoBreakable.HitArea(pos,shot.blast,directProp);
                    pos.y = 0;
                    for (int j = enemies.Count - 1; j >= 0; j--)
                        if (Vector3.Distance(enemies[j].body.position, pos) < shot.blast)
                            HitEnemy(enemies[j], shot.damage, shot.source, enemies[j].body.position - pos);
                }
            }
            if (remove) { Destroy(shot.body.gameObject); shots.RemoveAt(i); }
        }
    }

    static float SegmentDistance(Vector3 target, Vector3 start, Vector3 end)
    {
        target.y = start.y;
        Vector3 segment = end - start;
        float t = Vector3.Dot(target - start, segment) / Mathf.Max(.0001f, segment.sqrMagnitude);
        return Vector3.Distance(target, start + segment * Mathf.Clamp01(t));
    }

    void BankScore()
    {
        if (runSettled || gym) return;
        runSettled = true;
        bankedPoints = score / Mathf.Max(1, runSettings.scorePerPoint);
        PlayerPrefs.SetInt(PointsKey, PlayerPrefs.GetInt(PointsKey) + bankedPoints);
        if (boss && PlayerStats.Health > 0)
            PlayerPrefs.SetInt("NineLivesPrototype.DifficultyUnlocked",
                Mathf.Max(PlayerPrefs.GetInt("NineLivesPrototype.DifficultyUnlocked", 1),
                    Mathf.Min(runSettings.difficultyCount, difficulty + 2)));
        PlayerPrefs.Save();
    }

    Font MenuFont()
    {
        if (ui.font) return ui.font;
        if (ui.skin && ui.skin.font) return ui.skin.font;
        return pixelFont ? pixelFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    void OnGUI()
    {
        if (roomVisualTest) return;
        if (PromoHideUi) return;
        if(weaponGym) LabPanel();
        GUISkin previousSkin = GUI.skin;
        Matrix4x4 previousMatrix = GUI.matrix;
        if (ui.skin) GUI.skin = ui.skin;
        if (heading == null || appliedSkin != GUI.skin)
        {
            appliedSkin = GUI.skin;
            heading = new GUIStyle(appliedSkin.label) { fontStyle = FontStyle.Bold, wordWrap = true };
            label = new GUIStyle(appliedSkin.label) { wordWrap = true };
        }
        heading.font = label.font = MenuFont();
        CasinoPixelText.ApplyPointSampling(label.font);
        heading.fontSize = ui.headingSize;
        label.fontSize = ui.textSize;
        heading.normal.textColor = label.normal.textColor = ui.textColor;
        float scale = Mathf.Min(Screen.width / 1100f, Screen.height / 680f);
        DrawDamageNumbers(scale);
        DrawWorldMessages();
        GUI.matrix = previousMatrix;
        GUI.skin = previousSkin;
    }

    void DrawChoices()
    {
        if (roomVisualTest) return;
        if (developerMenu)
        {
            choiceCanvas.Begin(developerPage == DeveloperPage.Tools ? "Home" :
                "Developer");
            DrawDeveloperMenu();
            if (choiceCanvas.DeveloperClose()) CloseDeveloperMenu();
            choiceCanvas.End();
            return;
        }
        choiceCanvas.Begin(phase.ToString());
        switch (phase)
        {
            case Phase.Home: DrawHome(); break;
            case Phase.Skills: DrawSkills(); break;
            case Phase.Codex: DrawCodex(); break;
            case Phase.Gym:
                DrawGym();
                break;
            case Phase.Loadout:
                Title(T("loadout.title"));
                Describe(T("loadout.story"));
                for (int i = 0; i < Weapons.Length; i++)
                {
                    bool selected = bag.Exists(w => w.type == i);
                    string weapon = WeaponDisplayName(i, -1);
                    if (Choice(selected ? T("loadout.selected", weapon) : weapon, !selected))
                    {
                        bag.Add(CreateWeapon(i, -1));
                        Discover("weapon." + i + ".-1");
                        Discover("character.cat");
                        if (bag.Count == 2) BeginChapter();
                    }
                }
                break;
            case Phase.Route:
                Title("第一章 · 赌场路线");
                Describe("第一章 · 战斗层 " + (routeMap ? routeMap.CombatTier : 0) + "/8 · " + T("hud.gold", gold));
                Describe("选择相连的下一关 · 四层战斗后进入回血商店 · 击败最终 Boss 后结束");
                break;
            case Phase.Event:
                Title(T("event.title"));
                Describe(T("event.offer", runSettings.eventGold, runSettings.eventHealthCost));
                if (Choice(T("event.accept"), PlayerStats.Health > runSettings.eventHealthCost))
                {
                    PlayerStats.LoseHealth(runSettings.eventHealthCost);
                    GainGold(runSettings.eventGold);
                    Discover("challenge.risk");
                    LeaveDungeonService();
                }
                if (Choice(T("event.leave"))) LeaveDungeonService();
                break;
            case Phase.Magician:
                DrawBarMagician();
                break;
            case Phase.Shop:
                DrawShop();
                break;

            case Phase.Loot:
                Title(T("loot.title"));
                Describe(T("loot.body"));
                for (int i = 0; i < offers.Length; i++)
                    if (Choice(ColoredWeaponName(offers[i])))
                    {
                        if (bag.Count < 3) { bag.Add(offers[i]); FinishWeaponReward(); }
                        else { pendingOffer = i; phase = Phase.Replace; }
                    }

                break;
            case Phase.Replace:
                Title(T("replace.title"));
                Describe(T("replace.body", ColoredWeaponName(offers[pendingOffer])));
                for (int i = 0; i < bag.Count; i++)
                    if (Choice(T("replace.drop", ColoredWeaponName(bag[i])))) { RemoveWeaponVisuals(bag[i]); bag[i] = offers[pendingOffer]; FinishWeaponReward(); }
                if (Choice(T("replace.back")))
                {
                    if (gachaRewardPending) { gachaRewardPending = false; phase = Phase.Explore; }
                    else phase = Phase.Loot;
                }
                break;
            case Phase.Won:
            case Phase.Lost:
                if (gym)
                {
                    Title(T(phase == Phase.Won ? "gym.won" : "gym.lost"));
                    if (Choice(T("gym.back"))) Restart();
                    break;
                }
                Title(T(phase == Phase.Won ? "run.won" : "run.lost"));
                Describe(T("run.score", score, bankedPoints, PlayerPrefs.GetInt("NineLivesPrototype.Points")));
                if (Choice(T("run.restart"))) Restart();
                break;
        }
        choiceCanvas.End();
    }

    void DrawWorldMessages()
    {
        DrawChapterWorldMessage();
        if (phase != Phase.Fight || !cat || Time.time >= doubledUntil) return;
        Vector3 point = view.WorldToScreenPoint(cat.position + Vector3.up * 1.5f);
        GUI.matrix = Matrix4x4.identity;
        FitLabel(new Rect(point.x - 62, Screen.height - point.y - 28, 124, 28), T("chip.doubled"), heading);
    }
    static void FitLabel(Rect rect, string text, GUIStyle style)
    {
        Matrix4x4 layout = GUI.matrix;
        Vector3 origin = layout.MultiplyPoint3x4(new Vector3(rect.xMin, rect.yMin));
        Vector3 end = layout.MultiplyPoint3x4(new Vector3(rect.xMax, rect.yMax));
        float scale = layout.m00;
        // Rasterize the font at the final screen size instead of scaling an IMGUI text quad.
        rect = Rect.MinMaxRect(Mathf.Round(origin.x), Mathf.Round(origin.y), Mathf.Round(end.x), Mathf.Round(end.y));
        GUI.matrix = Matrix4x4.identity;
        int original = style.fontSize;
        style.fontSize = Mathf.Max(1, Mathf.RoundToInt(original * scale));
        int minimum = Mathf.Max(1, Mathf.RoundToInt(9 * scale));
        var content = new GUIContent(text);
        while (style.fontSize > minimum)
        {
            style.CalcMinMaxWidth(content, out float minWidth, out _);
            if (minWidth <= rect.width && style.CalcHeight(content, rect.width) <= rect.height) break;
            style.fontSize--;
        }
        GUI.Label(rect, content, style);
        style.fontSize = original;
        GUI.matrix = layout;
    }

    void Heal(float amount) => PlayerStats.Heal(amount);
    void Title(string value) => choiceCanvas.Title(value);
    void Describe(string value) => choiceCanvas.Describe(value);
    bool Choice(string value, bool enabled = true) => choiceCanvas.Choice(value, enabled);

    void OnDestroy()
    {
        ClearRuleVisuals();
        foreach (Material material in materials.Values) Destroy(material);
    }

    static void BindOcclusionSilhouette(Transform model,bool player)
    {
        var effect=model.GetComponentInChildren<CasinoOcclusionSilhouette>(true);
        if(!effect)effect=model.gameObject.AddComponent<CasinoOcclusionSilhouette>();
        if(effect.role!=CasinoOcclusionSilhouette.Role.Custom)effect.role=player?CasinoOcclusionSilhouette.Role.Player:CasinoOcclusionSilhouette.Role.Enemy;
        effect.characterRoot=model.parent;
        effect.RefreshRenderers();
    }
}

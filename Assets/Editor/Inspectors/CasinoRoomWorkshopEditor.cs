using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CasinoRoomWorkshopWindow : EditorWindow
{
    internal const string ScenePath = "Assets/Scenes/RoomWorkshop.unity";
    internal const string PoolFolder = "Assets/Resources/CasinoRooms";
    string report = "先往「房间内容（把物件放这里）」里添加物件，再校验、保存并加入房间库。";
    Vector2 scroll;
    bool failed;
    bool showEnvironment;
    Editor environmentEditor;
    void OnDisable() { if (environmentEditor) DestroyImmediate(environmentEditor); }

    [MenuItem("Tools/NinelifeCat/场景/房间工作台")]
    public static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(ScenePath)) CreateScene();
        else EditorSceneManager.OpenScene(ScenePath);
        ShowPanel();
        FocusRoom();
    }

    [MenuItem("Tools/NinelifeCat/工作台/房间制作")]
    public static void ShowPanel()
    {
        var inspector = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
        var window = GetWindow<CasinoRoomWorkshopWindow>("房间制作", true, inspector);
        window.minSize = new Vector2(340, 480);
        window.Show();
    }

    internal static CasinoRoomWorkshop Workshop => UnityEngine.Object.FindFirstObjectByType<CasinoRoomWorkshop>();

    void OnGUI()
    {
        NineStudio.Head(0);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if(NineStudio.Tips) EditorGUILayout.HelpBox("34 × 24 米 · 地面 Y=0 · 四边中央预留 4.5 米门口\n完整房型保存地板、墙、家具和局部灯光；走廊、战斗门与全局光影使用共享环境配置。", MessageType.Info);
        var workshop = Workshop;
        if (!workshop)
        {
            if (NineStudio.Action("打开房间工作台")) Open();
            EditorGUILayout.EndScrollView();
            return;
        }
        if (!workshop.room || !workshop.content)
        {
            EditorGUILayout.HelpBox("房间根节点或内容节点丢失。请选中工作台，在 Inspector 中恢复 Room / Content 引用。", MessageType.Error);
            if (NineStudio.Action("选中工作台以修复引用")) Selection.activeObject = workshop;
            EditorGUILayout.EndScrollView();
            return;
        }
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            EditorGUI.BeginChangeCheck();
            string id = EditorGUILayout.TextField("房型文件名", workshop.roomId);
            string title = EditorGUILayout.TextField("房型显示名称", workshop.room.roomName);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObjects(new UnityEngine.Object[] { workshop, workshop.room }, "修改房型名称");
                workshop.roomId = id;
                workshop.room.roomName = title;
                EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
            }
            EditorGUILayout.Space();
            if(NineStudio.Fold("结构与共享环境")) {
            if (NineStudio.Action("打开独立走廊工作台（编辑 / 拼接 / 试走）")) { CasinoCorridorWorkshopWindow.Open(); GUIUtility.ExitGUI(); }
            if (NineStudio.Action("打开独立墙体工作台")) { CasinoWallWorkshopWindow.Open(); GUIUtility.ExitGUI(); }
            bool hasShell = workshop.room.GetComponent<CasinoRoomShell>();
            if (!hasShell && NineStudio.Action("升级当前草稿：加入可编辑地板与四边墙", GUILayout.Height(30))) Run(() => CasinoEnvironmentWorkshop.Upgrade(workshop));
            if (hasShell && NineStudio.Action("应用到当前房型 · 读取已保存的墙体草稿")) Run(() => CasinoWallWorkshopWindow.ApplySaved(workshop.room.GetComponent<CasinoRoomShell>()));
            if (hasShell && NineStudio.Action("编辑当前房型的地板 / 外墙")) Selection.activeObject = workshop.room.GetComponent<CasinoRoomShell>();
            if (NineStudio.Action("添加房间局部灯光（随房型发布）")) Run(() => CasinoEnvironmentWorkshop.AddRoomLight(workshop));
            showEnvironment = EditorGUILayout.Foldout(showEnvironment, "共享环境：走廊、门、全局灯光和后处理", true);
            if (showEnvironment)
            {
                var style = CasinoEnvironmentWorkshop.Style;
                if (!style)
                {
                    if (NineStudio.Action("创建共享环境配置")) Run(() => CasinoEnvironmentWorkshop.EnsureStyle());
                }
                else
                {
                    Editor.CreateCachedEditor(style, null, ref environmentEditor);
                    environmentEditor.OnInspectorGUI();
                    if (style.corridorTile && NineStudio.Action("打开完整走廊短模块 Prefab（地板、墙、灯饰）")) AssetDatabase.OpenAsset(style.corridorTile);
                    if (style.fallbackRoomFloor && NineStudio.Action("打开旧房型 / 特殊房间默认地板 Prefab")) AssetDatabase.OpenAsset(style.fallbackRoomFloor);
                    if (style.fallbackWall && NineStudio.Action("打开旧房型 / 特殊房间默认墙 Prefab")) AssetDatabase.OpenAsset(style.fallbackWall);
                    if (style.corridorFloor && NineStudio.Action("打开走廊地面 Prefab")) AssetDatabase.OpenAsset(style.corridorFloor);
                    if (style.corridorRail && NineStudio.Action("打开走廊栏杆 / 墙 Prefab")) AssetDatabase.OpenAsset(style.corridorRail);
                    if (style.combatDoor && NineStudio.Action("打开战斗门 Prefab")) AssetDatabase.OpenAsset(style.combatDoor);
                    if (style.lightingPrefab && NineStudio.Action("打开全局灯光与后处理 Prefab")) AssetDatabase.OpenAsset(style.lightingPrefab);
                    if (NineStudio.PublishButton("保存共享环境并刷新工作台预览")) Run(() => { AssetDatabase.SaveAssets(); CasinoEnvironmentWorkshop.SyncPreview(workshop); EditorSceneManager.SaveScene(workshop.gameObject.scene); });
                }
                EditorGUILayout.HelpBox("房型改动需要发布。共享材质、模块和全局光影保存后，在下一次运行中生效。灯光效果需要使用 Lit 材质；Unlit 材质不受灯光影响。", MessageType.Info);
            }
            EditorGUILayout.Space();
            }
            if(NineStudio.Fold("物件摆放",true)) {
            if (NineStudio.Action("选中房间内容 · 开始摆放", GUILayout.Height(30))) Selection.activeTransform = workshop.content;
            if (NineStudio.Action("添加一个可碰撞方块（可移动、缩放）")) AddBlock(workshop);
            if (NineStudio.Action("框选整个房间")) FocusRoom();
            }
            EditorGUILayout.LabelField("已发布房型", workshop.publishedRoom ? AssetDatabase.GetAssetPath(workshop.publishedRoom) : "尚未发布", EditorStyles.wordWrappedLabel);
            if(NineStudio.Fold("拼接测试与房型库")) {
            if (NineStudio.Action("测试当前房型的随机拼接")) Run(() => Play(workshop, "current"));
            if (NineStudio.Action("测试整个房间库的随机拼接")) Run(() => Play(workshop, "pool"));
            EditorGUILayout.Space();
            if (NineStudio.Action("以当前房间为基础，新建下一个房型")) Run(() => NewDraft(workshop));
            if (NineStudio.Action("编辑已发布的其他房型…")) Run(() => LoadDraft(workshop));
            }
        }
        EditorGUILayout.HelpBox(report, failed ? MessageType.Error : MessageType.Info);
        if(NineStudio.Tips) EditorGUILayout.HelpBox("试走：WASD 移动、Shift 加速、R 回出生点。\n退出 Play 后修改。带 Collider 的物件会阻挡角色；装饰可移除 Collider。敌人仍使用原有追击逻辑，暂不自动绕行复杂迷宫；子弹仍沿用原有命中规则。", MessageType.None);
        EditorGUILayout.EndScrollView();
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        using(new EditorGUILayout.HorizontalScope(EditorStyles.helpBox)){
            if(NineStudio.Action("校验")) Run(()=>ValidateOrThrow(workshop));
            if(NineStudio.Action("试走")) Run(()=>Play(workshop,""));
            if(NineStudio.PublishButton("保存并发布")) Run(()=>Publish(workshop));
        }
    }

    void Run(Action action)
    {
        try { action(); failed = false; report = "操作完成。房型改动需发布；共享环境保存后，重新运行游戏生效。"; }
        catch (Exception error) { failed = true; report = error.Message; Debug.LogWarning(report); }
        Repaint();
    }

    internal static void FocusRoom()
    {
        var workshop = Workshop;
        if (!workshop) return;
        Selection.activeTransform = workshop.content;
        Tools.current = Tool.Move;
        var view = SceneView.lastActiveSceneView;
        // Frame the room while keeping the shared Scene view in Perspective.
        if (view) { view.orthographic = false; view.Frame(new Bounds(Vector3.zero, new Vector3(36, 2, 26)), false); view.Focus(); }
    }

    static Transform Child(string name, Transform parent, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    static Material Material(string name, Color color)
    {
        const string folder = "Assets/RoomWorkshop";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "RoomWorkshop");
        string path = folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collision = false)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
        return box;
    }

    public static void CreateScene()
    {
        if (File.Exists(ScenePath)) throw new InvalidOperationException("工作台已存在，使用打开工作台，不会覆盖现有草稿。");
        // Additively create/save, then open the saved scene. Dirty existing scenes
        // are handled by the caller before this method is invoked.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var workshop = new GameObject("房间工作台（选中可查看说明）").AddComponent<CasinoRoomWorkshop>();
        var room = Child("Room_001（保存的房间根节点）", workshop.transform, Vector3.zero).gameObject.AddComponent<CasinoRoomLayout>();
        room.roomName = "我的第一个房间";
        workshop.room = room;
        workshop.content = Child("房间内容（把物件放这里）", room.transform, Vector3.zero);
        var spawns = Child("出生点（可以移动，保留引用）", room.transform, Vector3.zero);
        room.playerSpawn = Child("玩家出生点", spawns, new Vector3(0, 0, -8));
        room.enemySpawns = new Transform[7];
        Vector3[] points = { new Vector3(-10,0,6), new Vector3(-5,0,6), new Vector3(0,0,6), new Vector3(5,0,6), new Vector3(10,0,6), new Vector3(-10,0,0), new Vector3(10,0,0) };
        for (int i = 0; i < points.Length; i++) room.enemySpawns[i] = Child("敌人出生点_" + (i + 1), spawns, points[i]);
        var gold = Material("SampleGold", new Color(.68f, .47f, .23f));
        Box("示例矮台（可删除）", workshop.content, new Vector3(-6, .5f, -2), new Vector3(3, 1, 2), gold, true);
        Box("示例矮台（可删除）", workshop.content, new Vector3(6, .5f, -2), new Vector3(3, 1, 2), gold, true);
        var helpers = Child("预览环境（不进入房间库）", null, Vector3.zero);
        var floor = Material("PreviewFloor", new Color(.12f, .15f, .2f));
        var grid = Material("PreviewGrid", new Color(.2f, .25f, .31f));
        var wall = Material("PreviewWall", new Color(.29f, .33f, .41f));
        var gate = Material("DoorReserve", new Color(.1f, .47f, .47f));
        Box("预览地板（由游戏生成）", helpers, new Vector3(0, -.17f, 0), new Vector3(34, .3f, 24), floor);
        for (int x = -16; x <= 16; x += 2) Box("2米参考网格", helpers, new Vector3(x, -.012f, 0), new Vector3(.025f, .015f, 24), grid);
        for (int z = -12; z <= 12; z += 2) Box("2米参考网格", helpers, new Vector3(0, -.012f, z), new Vector3(34, .015f, .025f), grid);
        foreach (int sign in new[] { -1, 1 })
        {
            foreach (int side in new[] { -1, 1 })
            {
                Box("预览外墙", helpers, new Vector3(side * 9.625f, .35f, sign * 12), new Vector3(14.75f, .7f, .22f), wall);
                Box("预览外墙", helpers, new Vector3(sign * 17, .35f, side * 7.125f), new Vector3(.22f, .7f, 9.75f), wall);
            }
            Box("门口预留（勿堵塞）", helpers, new Vector3(0, .005f, sign * 10.75f), new Vector3(4.5f, .02f, 2.5f), gate);
            Box("门口预留（勿堵塞）", helpers, new Vector3(sign * 15.75f, .005f, 0), new Vector3(2.5f, .02f, 4.5f), gate);
        }
        var camera = Child("预览相机", helpers, new Vector3(0, 28, -22)).gameObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.LookAt(Vector3.zero);
        camera.orthographic = false;
        camera.fieldOfView = 51f;
        camera.farClipPlane = 150;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.035f, .045f, .065f);
        camera.gameObject.AddComponent<AudioListener>();
        workshop.previewCamera = camera;
        var light = Child("预览灯光", helpers, Vector3.zero).gameObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(55, -30, 0);
        light.intensity = 1.4f;
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath);
        CasinoEnvironmentWorkshop.Upgrade(Workshop);
    }

    static void AddBlock(CasinoRoomWorkshop workshop)
    {
        var box = Box("新物件（可替换为模型）", workshop.content, new Vector3(0, .5f, 0), new Vector3(2, 1, 2), Material("SampleGold", Color.yellow), true);
        Undo.RegisterCreatedObjectUndo(box, "添加房间物件");
        Selection.activeGameObject = box;
        EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
    }

    internal static List<string> Validate(CasinoRoomWorkshop workshop)
    {
        var errors = new List<string>();
        if (!workshop || !workshop.room || !workshop.content) { errors.Add("房间根节点或内容节点丢失。"); return errors; }
        var room = workshop.room;
        float f=room.SizeFactor;
        Transform root = room.transform;
        if (!Regex.IsMatch(workshop.roomId ?? "", @"^[A-Za-z0-9_-]+$")) errors.Add("房型文件名只使用英文字母、数字、下划线或短横线。");
        if (string.IsNullOrWhiteSpace(room.roomName)) errors.Add("请填写房型显示名称。");
        if (root.position.sqrMagnitude > .0001f || Quaternion.Angle(root.rotation, Quaternion.identity) > .01f || (root.lossyScale - Vector3.one).sqrMagnitude > .0001f) errors.Add("房间根节点必须位于原点、无旋转且缩放为 1。");
        if (!workshop.content.IsChildOf(root)) errors.Add("房间内容节点必须位于房间根节点内。");
        var shell = room.GetComponent<CasinoRoomShell>();
        bool IsCap(Transform t) => shell && shell.sides != null && shell.sides.Any(s => s != null && s.closedCap && (t == s.closedCap.transform || t.IsChildOf(s.closedCap.transform)));
        bool IsShellGeometry(Transform t) => shell && ((shell.floor && (t == shell.floor || t.IsChildOf(shell.floor))) || shell.sides != null && shell.sides.Any(s => s != null && s.wall && (t == s.wall || t.IsChildOf(s.wall))));
        if (shell)
        {
            if (!shell.HasFloor) errors.Add("完整房间缺少地板引用。");
            foreach (var d in new[] {Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right})
                if (shell.FindSide(d) == null) errors.Add("完整房间的四边墙或封口引用丢失：" + d);
            if (shell.floor)
            {
                var surfaces = shell.floor.GetComponentsInChildren<Renderer>();
                if (surfaces.Length == 0) errors.Add("地板没有可见模型。");
                else
                {
                    Bounds b = surfaces[0].bounds;
                    foreach (var surface in surfaces) b.Encapsulate(surface.bounds);
                    if (b.min.x > -(16.9f*f) || b.max.x < (16.9f*f) || b.min.z > -(11.9f*f) || b.max.z < (11.9f*f) || Mathf.Abs(b.max.y) > .05f) errors.Add("地板应覆盖 所选尺寸 范围，顶面保持 Y=0。");
                }
            }
        }
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) errors.Add(t.name + " 存在丢失的脚本。");
            if (t.GetComponent<Camera>() || t.GetComponent<AudioListener>() || t.GetComponent<Canvas>() || t.GetComponent<CasinoPrototype>()) errors.Add(t.name + " 包含相机、UI 或全局逻辑，请移到预览环境。");
            var light = t.GetComponent<Light>();
            if (light && light.type != LightType.Point && light.type != LightType.Spot) errors.Add(t.name + " 房间局部灯光请使用 Point 或 Spot；主灯在共享全局光影中编辑。");
            var volume = t.GetComponent<UnityEngine.Rendering.Volume>();
            if (volume && volume.isGlobal) errors.Add(t.name + " 全局 Volume 请放到共享全局光影 Prefab，房型只放局部 Volume。");
        }
        var colliders = root.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger && !IsCap(c.transform)).ToArray();
        bool Supported(Collider c) => c is BoxCollider || c is SphereCollider || c is CapsuleCollider || c is MeshCollider mesh && mesh.convex;
        foreach (var c in colliders)
            if (!Supported(c)) errors.Add(c.name + " 请改用 Box / Sphere / Capsule Collider，或勾选 MeshCollider 的 Convex。");
        colliders = colliders.Where(Supported).ToArray();
        bool Blocked(Vector3 p)
        {
            foreach (var c in colliders)
                foreach (float height in new[] { .39f, .75f, 1f })
                {
                    Vector3 center = p + Vector3.up * height;
                    if ((c.ClosestPoint(center) - center).sqrMagnitude < .35f * .35f) return true;
                }
            return false;
        }
        void CheckPoint(Transform point, string title)
        {
            if (!point || !point.IsChildOf(root)) { errors.Add(title + " 缺失或不在房间内。"); return; }
            Vector3 p = root.InverseTransformPoint(point.position);
            if (Mathf.Abs(p.x) > (16.3f*f) || Mathf.Abs(p.z) > (11.3f*f) || Mathf.Abs(p.y) > .05f) errors.Add(title + " 应位于房间内，Y=0，并与边缘保留距离。");
            if (Blocked(point.position)) errors.Add(title + " 被碰撞物阻挡，请移到空地。");
        }
        Physics.SyncTransforms();
        if (shell)
            foreach (var d in new[] {Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right})
                foreach (float across in new[] {-1.8f, 0, 1.8f})
                    foreach (float depth in new[] {0f, 1f, 2f})
                    {
                        Vector3 p = d.y != 0 ? new Vector3(across,0,d.y * ((11.5f*f)-depth)) : new Vector3(d.x * ((16.5f*f)-depth),0,across);
                        if (Blocked(p)) errors.Add("墙体或物件挡住了门口通路：" + d);
                    }
        CheckPoint(room.playerSpawn, "玩家出生点");
        if (room.enemySpawns == null || room.enemySpawns.Length < 7) errors.Add("请至少保留 7 个敌人出生点。");
        else
        {
            var unique = new HashSet<Transform>();
            foreach (var point in room.enemySpawns)
            {
                CheckPoint(point, point ? point.name : "敌人出生点");
                if (point && !unique.Add(point)) errors.Add("敌人出生点引用重复：" + point.name);
            }
        }
        var gates = new[] { new Bounds(new Vector3(0, 1, (10.75f*f)), new Vector3(4.5f, 2, 2.5f)), new Bounds(new Vector3(0, 1, -(10.75f*f)), new Vector3(4.5f, 2, 2.5f)), new Bounds(new Vector3((15.75f*f), 1, 0), new Vector3(2.5f, 2, 4.5f)), new Bounds(new Vector3(-(15.75f*f), 1, 0), new Vector3(2.5f, 2, 4.5f)) };
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
        {
            if (IsCap(renderer.transform)) continue;
            var bounds = renderer.bounds;
            if (IsShellGeometry(renderer.transform) || (shell && shell.transform.Find("墙体工作台柱子") && renderer.transform.IsChildOf(shell.transform.Find("墙体工作台柱子"))))
            {
                if (bounds.min.x < -(17.6f*f) || bounds.max.x > (17.6f*f) || bounds.min.z < -(12.6f*f) || bounds.max.z > (12.6f*f)) errors.Add(renderer.name + " 超出房间结构外缘。");
                continue;
            }
            // Identity root is required above, so world and room bounds agree.
            if (bounds.min.x < -(17.05f*f) || bounds.max.x > (17.05f*f) || bounds.min.z < -(12.05f*f) || bounds.max.z > (12.05f*f)) errors.Add(renderer.name + " 超出 所选尺寸 房间边界。");
            if (gates.Any(g => g.Intersects(bounds))) errors.Add(renderer.name + " 占用了青色门口预留区。");
        }
        // Grid flood fill detects sealed spawns and disconnected doors. This is
        // an authoring check, not runtime pathfinding for enemies.
        if (errors.Count == 0)
        {
            int width = Mathf.RoundToInt(66*f)+1, height = Mathf.RoundToInt(46*f)+1;
            bool[,] visited = new bool[width, height];
            bool[,] blocked = new bool[width, height];
            Vector3 Position(int x, int z) => new Vector3(-(16.5f*f) + x * .5f, 0, -(11.5f*f) + z * .5f);
            Vector2Int Cell(Vector3 p) => new Vector2Int(Mathf.Clamp(Mathf.RoundToInt((p.x + (16.5f*f)) * 2), 0, width - 1), Mathf.Clamp(Mathf.RoundToInt((p.z + (11.5f*f)) * 2), 0, height - 1));
            for (int x = 0; x < width; x++) for (int z = 0; z < height; z++) blocked[x,z] = Blocked(Position(x,z));
            var queue = new Queue<Vector2Int>();
            var start = Cell(room.playerSpawn.position);
            if (!blocked[start.x,start.y]) { queue.Enqueue(start); visited[start.x,start.y] = true; }
            var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in directions)
                {
                    var n = p + d;
                    if (n.x < 0 || n.x >= width || n.y < 0 || n.y >= height || blocked[n.x,n.y] || visited[n.x,n.y]) continue;
                    visited[n.x,n.y] = true; queue.Enqueue(n);
                }
            }
            foreach (var point in room.enemySpawns)
            {
                var cell = Cell(point.position);
                if (!visited[cell.x,cell.y]) errors.Add(point.name + " 与玩家出生点不连通。");
            }
            foreach (var p in new[] { new Vector3(0,0,11*f), new Vector3(0,0,-11*f), new Vector3(16*f,0,0), new Vector3(-16*f,0,0) })
            {
                var cell = Cell(p);
                if (!visited[cell.x,cell.y]) errors.Add("有门口无法从玩家出生点到达。");
            }
        }
        return errors.Distinct().ToList();
    }

    internal static void ValidateOrThrow(CasinoRoomWorkshop workshop)
    {
        var errors = Validate(workshop);
        if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
    }

    internal static CasinoRoomLayout Publish(CasinoRoomWorkshop workshop)
    {
        ValidateOrThrow(workshop);
        string path = PoolFolder + "/" + workshop.roomId + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<CasinoRoomLayout>(path);
        if (File.Exists(path) && existing != workshop.publishedRoom) throw new InvalidOperationException("此文件名已被其他房型使用。请换一个文件名，或先载入该房型再更新。");
        // Capture the effective fallback pool BEFORE adding a prefab/explicit list.
        var art = CasinoArtMenu.GetArt();
        var pool = art.roomLayouts != null ? art.roomLayouts.Where(r => r).Distinct().ToList() : new List<CasinoRoomLayout>();
        if (pool.Count == 0) pool.AddRange(Resources.LoadAll<GameObject>(CasinoRoomLayout.PoolPath).Select(p => p.GetComponent<CasinoRoomLayout>()).Where(r => r));
        var asset = PrefabUtility.SaveAsPrefabAsset(workshop.room.gameObject, path);
        if (!asset) throw new InvalidOperationException("房间 Prefab 保存失败。");
        workshop.publishedRoom = asset.GetComponent<CasinoRoomLayout>();
        if (!pool.Contains(workshop.publishedRoom)) pool.Add(workshop.publishedRoom);
        Undo.RecordObject(art, "加入房间库");
        art.roomLayouts = pool.ToArray();
        EditorUtility.SetDirty(art);
        EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
        EditorSceneManager.SaveScene(workshop.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("房型已发布：" + path + "；房间库共 " + pool.Count + " 个房型。");
        return workshop.publishedRoom;
    }

    static void Play(CasinoRoomWorkshop workshop, string mode)
    {
        ValidateOrThrow(workshop);
        if (CasinoEnvironmentWorkshop.Style) CasinoEnvironmentWorkshop.SyncPreview(workshop);
        if (mode.Length > 0) Publish(workshop);
        else EditorSceneManager.SaveScene(workshop.gameObject.scene);
        SessionState.SetString("CasinoRoomWorkshop.PlayMode", mode);
        EditorApplication.isPlaying = true;
    }

    static void NewDraft(CasinoRoomWorkshop workshop)
    {
        if (!EditorSceneManager.SaveScene(workshop.gameObject.scene)) throw new InvalidOperationException("草稿保存失败。");
        string path = AssetDatabase.GenerateUniqueAssetPath(PoolFolder + "/Room_002.prefab");
        Undo.RecordObject(workshop, "新建房型草稿");
        Undo.RecordObject(workshop.room, "新建房型名称");
        workshop.roomId = Path.GetFileNameWithoutExtension(path).Replace(" ", "_");
        while (File.Exists(PoolFolder + "/" + workshop.roomId + ".prefab")) workshop.roomId += "_New";
        workshop.room.roomName = "我的新房间";
        workshop.room.roomNameKey = "";
        workshop.publishedRoom = null;
        EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
        EditorSceneManager.SaveScene(workshop.gameObject.scene);
        FocusRoom();
    }

    static void LoadDraft(CasinoRoomWorkshop workshop)
    {
        string absolute = EditorUtility.OpenFilePanel("选择已发布的房间 Prefab", PoolFolder, "prefab");
        if (string.IsNullOrEmpty(absolute)) return;
        string path = FileUtil.GetProjectRelativePath(absolute);
        var asset = AssetDatabase.LoadAssetAtPath<CasinoRoomLayout>(path);
        if (!asset || !path.StartsWith(PoolFolder + "/", StringComparison.Ordinal)) throw new InvalidOperationException("请选择房间库里的 CasinoRoomLayout Prefab。");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        // Keep an automatic backup of the previous draft before replacing it.
        Directory.CreateDirectory("output/room-workshop/backups");
        File.Copy(ScenePath, "output/room-workshop/backups/RoomWorkshop-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".unity", false);
        var copy = UnityEngine.Object.Instantiate(asset, workshop.transform);
        Undo.RegisterCreatedObjectUndo(copy.gameObject, "载入房型");
        Undo.DestroyObjectImmediate(workshop.room.gameObject);
        Undo.RecordObject(workshop, "载入房型引用");
        workshop.room = copy;
        workshop.content = copy.transform.Find("房间内容（把物件放这里）");
        if (!workshop.content) workshop.content = Child("房间内容（把物件放这里）", copy.transform, Vector3.zero);
        copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        copy.transform.localScale = Vector3.one;
        workshop.roomId = Path.GetFileNameWithoutExtension(path);
        workshop.publishedRoom = asset;
        if (CasinoEnvironmentWorkshop.Style) CasinoEnvironmentWorkshop.SyncPreview(workshop);
        EditorSceneManager.SaveScene(workshop.gameObject.scene);
        FocusRoom();
    }

    [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
    static void DrawGuides(CasinoRoomWorkshop workshop, GizmoType type)
    {
        if (!workshop.room) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(34, .03f, 24)*workshop.room.SizeFactor);
        void Marker(Transform point, Color color, string title)
        {
            if (!point) return;
            Gizmos.color = color;
            Gizmos.DrawWireSphere(point.position + Vector3.up * .4f, .4f);
            Handles.Label(point.position + Vector3.up, title);
        }
        Marker(workshop.room.playerSpawn, Color.cyan, "玩家出生点");
        if (workshop.room.enemySpawns != null)
            for (int i = 0; i < workshop.room.enemySpawns.Length; i++) Marker(workshop.room.enemySpawns[i], new Color(1,.4f,.4f), "敌人" + (i + 1));
        Handles.Label(new Vector3(-16,0,-11), "房间内容区域 34×24 · 网格 2米 · 青色区域预留门口");
    }
}

[CustomEditor(typeof(CasinoRoomWorkshop))]
sealed class CasinoRoomWorkshopInspector : Editor
{
    public override void OnInspectorGUI()
    {
        NineStudio.Head(0,true);
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("room"),new GUIContent("房间根节点"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("content"),new GUIContent("房间内容"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("roomId"),new GUIContent("房型编号"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("publishedRoom"),new GUIContent("已发布房型"),true);
        if(NineStudio.Fold("房间预览与高级引用")){
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewCamera"),new GUIContent("预览相机"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("authoringGuides"),new GUIContent("制作辅助线"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("sharedPreview"),new GUIContent("共享预览"),true);
        }
        serializedObject.ApplyModifiedProperties();
    }
}

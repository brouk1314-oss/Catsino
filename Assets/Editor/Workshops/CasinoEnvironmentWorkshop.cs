using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class CasinoEnvironmentWorkshop
{
    const string Folder = "Assets/CasinoEnvironment";
    public static CasinoEnvironmentStyle Style => CasinoArtMenu.GetArt().environmentStyle;

    public static CasinoEnvironmentStyle EnsureStyle()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "CasinoEnvironment");
        var art = CasinoArtMenu.GetArt();
        if (art.environmentStyle) return art.environmentStyle;
        const string path = "Assets/Resources/CasinoEnvironmentStyle.asset";
        var style = AssetDatabase.LoadAssetAtPath<CasinoEnvironmentStyle>(path);
        if (!style)
        {
            style = ScriptableObject.CreateInstance<CasinoEnvironmentStyle>();
            style.defaultFloorMaterial = Lit("RoomFloor", new Color(.19f,.16f,.23f));
            style.defaultWallMaterial = Lit("RoomWall", new Color(.21f,.22f,.29f));
            style.corridorFloor = art.corridorFloor ? art.corridorFloor : BlockPrefab("CorridorFloor", style.defaultFloorMaterial);
            style.corridorRail = art.corridorRail ? art.corridorRail : BlockPrefab("CorridorRail", style.defaultWallMaterial);
            style.combatDoor = art.combatDoor ? art.combatDoor : BlockPrefab("CombatDoor", Lit("CombatDoor", new Color(.65f,.09f,.14f)));
            style.fallbackRoomFloor = art.roomFloor;
            style.fallbackWall = art.wall;
            style.corridorTile = CorridorPrefab(style);
            style.lightingPrefab = LightingPrefab();
            AssetDatabase.CreateAsset(style, path);
        }
        Undo.RecordObject(art, "配置共享场景环境");
        art.environmentStyle = style;
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssets();
        return style;
    }

    static Material Lit(string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static GameObject BlockPrefab(string name, Material material)
    {
        string path = Folder + "/" + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing) return existing;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            go.name = name + "（单位模块，编辑模型和材质）";
            go.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return PrefabUtility.SaveAsPrefabAsset(go, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    static GameObject LightingPrefab()
    {
        string path = Folder + "/GlobalLighting.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing) return existing;
        var root = new GameObject("全局光影（编辑主灯和后处理）");
        try
        {
            var light = Child("主灯（方向、颜色、亮度、阴影）", root.transform).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(55,-30,0);
            light.color = new Color(1,.85f,.73f);
            light.intensity = 1.4f;
            light.shadows = LightShadows.Soft;
            var volume = Child("后处理（选择 Profile 调整调色与曝光）", root.transform).gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            string profilePath = Folder + "/EnvironmentPostProcessing.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
                var color = profile.Add<ColorAdjustments>(false);
                color.postExposure.Override(0);
                AssetDatabase.AddObjectToAsset(color, profile);
                var tone = profile.Add<Tonemapping>(false);
                tone.mode.Override(TonemappingMode.Neutral);
                AssetDatabase.AddObjectToAsset(tone, profile);
                EditorUtility.SetDirty(profile);
            }
            volume.sharedProfile = profile;
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static GameObject CorridorPrefab(CasinoEnvironmentStyle style)
    {
        string path = Folder + "/CorridorTile.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing) return existing;
        var root = new GameObject("走廊短模块（4.5米宽×2米长，沿+Z重复）");
        try
        {
            Box("地面（顶面Y=0）", root.transform, new Vector3(0,-.15f,0), new Vector3(4.5f,.3f,2), style.defaultFloorMaterial);
            foreach (int sign in new[] {-1,1}) Box("侧墙（可替换，可加灯饰）", root.transform, new Vector3(sign*2.25f,.2f,0), new Vector3(.25f,.4f,2), style.defaultWallMaterial);
            return PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Transform Child(string name, Transform parent)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static Transform Box(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent,false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        CasinoWallReplacement.ApplyToBox(box);
        return box.transform;
    }

    internal static void Backup(CasinoRoomWorkshop workshop)
    {
        if (!EditorSceneManager.SaveScene(workshop.gameObject.scene)) throw new InvalidOperationException("工作台保存失败，未继续修改。");
        string source = workshop.gameObject.scene.path;
        Directory.CreateDirectory("output/room-workshop/backups");
        File.Copy(source, "output/room-workshop/backups/BeforeEnvironment-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".unity");
    }

    public static void Upgrade(CasinoRoomWorkshop workshop)
    {
        if (!workshop || !workshop.room) throw new InvalidOperationException("请先打开房间工作台。");
        var style = EnsureStyle();
        if (!style.corridorTile && !File.Exists(Folder + "/CorridorTile.prefab"))
        {
            style.corridorTile = CorridorPrefab(style);
            EditorUtility.SetDirty(style);
            AssetDatabase.SaveAssets();
        }
        var shell = workshop.room.GetComponent<CasinoRoomShell>();
        if (!shell)
        {
            Backup(workshop);
            shell = Undo.AddComponent<CasinoRoomShell>(workshop.room.gameObject);
            var geometry = Child("房间结构（地板与四边墙，随房型保存）", workshop.room.transform);
            Undo.RegisterCreatedObjectUndo(geometry.gameObject, "创建完整房间结构");
            shell.floor = Box("地板（可替换模型和材质，顶面Y=0）", geometry, new Vector3(0,-.15f,0), new Vector3(34,.3f,24), style.defaultFloorMaterial);
            shell.sides = new CasinoRoomShell.Side[4];
            var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            string[] names = { "北墙 +Z", "南墙 -Z", "西墙 -X", "东墙 +X" };
            for (int i = 0; i < directions.Length; i++)
            {
                var d = directions[i];
                bool horizontal = d.y != 0;
                var wall = Child(names[i] + "（编辑两侧墙段与封口）", geometry);
                Vector3 center = new Vector3(d.x * 17, .5f, d.y * 12);
                float length = horizontal ? 34 : 24;
                float segment = (length - 4.5f) * .5f;
                Vector3 axis = horizontal ? Vector3.right : Vector3.forward;
                foreach (int sign in new[] {-1,1}) Box("固定墙段（可替换）", wall, center + axis * sign * (2.25f + segment * .5f), horizontal ? new Vector3(segment,1,.45f) : new Vector3(.45f,1,segment), style.defaultWallMaterial);
                var cap = Box("无连接时封口（由程序控制显隐）", wall, center, horizontal ? new Vector3(4.5f,1,.45f) : new Vector3(.45f,1,4.5f), style.defaultWallMaterial);
                shell.sides[i] = new CasinoRoomShell.Side { direction = d, wall = wall, closedCap = cap.gameObject };
            }
            Child("局部灯光（Point或Spot，随房型保存）", workshop.room.transform);
            shell.OpenAllDoors();
            EditorUtility.SetDirty(shell);
        }
        SyncPreview(workshop);
        EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
        EditorSceneManager.SaveScene(workshop.gameObject.scene);
        Selection.activeObject = shell;
    }

    public static void AddRoomLight(CasinoRoomWorkshop workshop)
    {
        var group = workshop.room.transform.Find("局部灯光（Point或Spot，随房型保存）");
        if (!group) group = Child("局部灯光（Point或Spot，随房型保存）", workshop.room.transform);
        var light = Child("房间局部点光（可调整位置、颜色、范围）", group).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.transform.localPosition = new Vector3(0,4,0);
        light.range = 12;
        light.intensity = 4;
        light.shadows = LightShadows.Soft;
        Undo.RegisterCreatedObjectUndo(light.gameObject, "添加房间局部灯光");
        Selection.activeObject = light;
        EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
    }

    public static void SyncPreview(CasinoRoomWorkshop workshop)
    {
        if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var style = EnsureStyle();
        var helpers = workshop.previewCamera ? workshop.previewCamera.transform.parent : null;
        if (!helpers) throw new InvalidOperationException("预览环境或相机丢失。");
        if (!workshop.authoringGuides)
        {
            var guides = Child("编辑辅助（网格与门口标记，不入库）", helpers);
            workshop.authoringGuides = guides.gameObject;
            foreach (var t in helpers.GetComponentsInChildren<Transform>(true).ToArray())
                if (t.name == "2米参考网格" || t.name == "门口预留（勿堵塞）") t.SetParent(guides, true);
        }
        bool hasShell = workshop.room && workshop.room.GetComponent<CasinoRoomShell>();
        foreach (var t in helpers.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "预览地板（由游戏生成）" || t.name == "预览外墙") t.gameObject.SetActive(!hasShell);
            if (t.name == "预览地板（由游戏生成）" && t.TryGetComponent<Renderer>(out var floorRenderer)) floorRenderer.sharedMaterial = style.defaultFloorMaterial;
            if (t.name == "预览外墙" && t.TryGetComponent<Renderer>(out var wallRenderer)) wallRenderer.sharedMaterial = style.defaultWallMaterial;
            if (t.name == "预览灯光") t.gameObject.SetActive(!style.lightingPrefab);
            if (t.name == "2米参考网格") t.position = new Vector3(t.position.x, .015f, t.position.z);
        }
        if (!workshop.sharedPreview) workshop.sharedPreview = Child("共享环境预览（编辑源Prefab后点刷新）", helpers);
        foreach (Transform child in workshop.sharedPreview.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
        style.CreateLighting(workshop.sharedPreview, workshop.previewCamera);
        if (!style.BuildCorridor(new Rect(22.75f,-5,4.5f,10), workshop.sharedPreview))
        {
            Module(style.corridorFloor, "走廊地面预览", workshop.sharedPreview, new Vector3(25,-.18f,0), new Vector3(4.5f,.3f,10));
            foreach (int sign in new[] {-1,1}) Module(style.corridorRail, "走廊栏杆预览", workshop.sharedPreview, new Vector3(25 + sign * 2.25f,.2f,0), new Vector3(.25f,.4f,10));
        }
        Module(style.combatDoor, "战斗门预览", workshop.sharedPreview, new Vector3(25,1,-5), new Vector3(4.5f,2,.5f));
        EditorUtility.SetDirty(workshop);
        EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
        SceneView.RepaintAll();
    }

    static void Module(GameObject prefab, string name, Transform parent, Vector3 position, Vector3 size)
    {
        if (!prefab) return;
        var wrapper = Child(name, parent);
        wrapper.localPosition = position;
        wrapper.localScale = size;
        PrefabUtility.InstantiatePrefab(prefab, wrapper);
    }
}

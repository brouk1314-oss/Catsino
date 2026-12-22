using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.IO;

[InitializeOnLoad]
static class CasinoArtMenu
{
    static CasinoArtMenu() { EditorApplication.update += PollExportRequest; }

    static void PollExportRequest()
    {
        const string request = "output/art-assets/export.request";
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request)) return;
        File.Delete(request);
        try
        {
            ExportSharedUi();
            File.WriteAllText("output/art-assets/export.result", "success");
        }
        catch (Exception error)
        {
            File.WriteAllText("output/art-assets/export.result", error.ToString());
            Debug.LogException(error);
        }
    }

    [MenuItem("Tools/NinelifeCat/工具/美术配置")]
    internal static void Open()
    {
        Selection.activeObject = GetArt();
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    internal static CasinoArt GetArt()
    {
        const string folder = "Assets/Resources";
        string path = folder + "/" + CasinoArt.ResourceName + ".asset";
        var art = AssetDatabase.LoadAssetAtPath<CasinoArt>(path);
        if (!art)
        {
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Resources");
            art = ScriptableObject.CreateInstance<CasinoArt>();
            AssetDatabase.CreateAsset(art, path);
            AssetDatabase.SaveAssets();
        }
        return art;
    }

    [MenuItem("Tools/NinelifeCat/工具/导出缺失的共享 UI 预制体")]
    public static void ExportSharedUi()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先退出运行模式。");
        var art = GetArt();
        if (art.interfacePrefab && art.interfaceSettings) return;
        const string folder = "Assets/CasinoUI";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "CasinoUI");
        const string scenePath = "Assets/Scenes/GameScene.unity";
        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            CasinoChoiceCanvas canvas = null;
            CasinoUiSettings settings = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (!canvas) canvas = root.GetComponentInChildren<CasinoChoiceCanvas>(true);
                if (!settings) settings = root.GetComponentInChildren<CasinoUiSettings>(true);
            }
            if (!canvas || !settings) throw new InvalidOperationException("GameScene 缺少界面或界面设置组件。");
            Undo.RecordObject(art, "配置共享 UI");
            if (!art.interfacePrefab)
            {
                string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/CasinoInterface.prefab");
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(canvas.gameObject, path);
                if (!prefab) throw new InvalidOperationException("无法导出界面 Prefab。");
                art.interfacePrefab = prefab.GetComponent<CasinoChoiceCanvas>();
            }
            if (!art.interfaceSettings)
            {
                string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/CasinoInterfaceSettings.prefab");
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(settings.gameObject, path);
                if (!prefab) throw new InvalidOperationException("无法导出界面设置 Prefab。");
                art.interfaceSettings = prefab.GetComponent<CasinoUiSettings>();
            }
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log("共享 UI 已导出并绑定 CasinoArt；正式局和 Gym 使用同一配置。");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}

sealed class CasinoArtWindow : EditorWindow
{
    Vector2 scroll;
    Editor artEditor;
    static readonly string[] WeaponArtFields = { "icon", "heldModel", "holdPosition", "holdRotation", "animatorController",
        "attackTrigger", "specialTrigger", "projectileModel", "deployedModel", "companionModel", "attackEffect", "specialEffect", "hitEffect", "effectLifetime" };

    [MenuItem("Tools/NinelifeCat/工作台/美术资源")]
    internal static void Open() => GetWindow<CasinoArtWindow>("美术资源替换");

    void OnDisable() { if (artEditor) DestroyImmediate(artEditor); }

    void OnGUI()
    {
        NineStudio.Head(6);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.HelpBox("拖入 Prefab、Sprite、字体或动画控制器。配置由正式局与 Gym 共用；留空使用原场景或灰盒。", MessageType.Info);
        CasinoArt art = CasinoArtMenu.GetArt();
        Editor.CreateCachedEditor(art, null, ref artEditor);
        if(NineStudio.Fold("共享美术配置",true))artEditor.OnInspectorGUI();
        if (NineStudio.PublishButton("导出缺失的共享 UI 预制体")) CasinoArtMenu.ExportSharedUi();
        if (art.interfacePrefab && NineStudio.Action("打开 UI 预制体（图片、按钮、HUD、图标）")) AssetDatabase.OpenAsset(art.interfacePrefab.gameObject);
        if (art.interfaceSettings && NineStudio.Action("打开 UI 字体与皮肤设置")) Selection.activeObject = art.interfaceSettings;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("武器 · 只编辑外观资源", EditorStyles.boldLabel);
        var balance = Resources.Load<CasinoBalance>(CasinoBalance.ResourceName);
        if (balance && NineStudio.Fold("外观资源列表"))
        {
            var data = new SerializedObject(balance);
            data.Update();
            var weapons = data.FindProperty("weapons");
            for (int i = 0; i < weapons.arraySize; i++)
            {
                var entry = weapons.GetArrayElementAtIndex(i);
                entry.isExpanded = EditorGUILayout.Foldout(entry.isExpanded, entry.FindPropertyRelative("weapon").stringValue, true);
                if (!entry.isExpanded) continue;
                EditorGUI.indentLevel++;
                foreach (string field in WeaponArtFields) EditorGUILayout.PropertyField(entry.FindPropertyRelative(field), true);
                EditorGUI.indentLevel--;
            }
            data.ApplyModifiedProperties();
        }
        var dungeon = Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");
        if (dungeon)
        {
            EditorGUILayout.LabelField("出口房 · 扭蛋机完整预制体", EditorStyles.boldLabel);
            var data = new SerializedObject(dungeon);
            data.Update();
            EditorGUILayout.PropertyField(data.FindProperty("exitRoomPrefab"));
            data.ApplyModifiedProperties();
        }
        EditorGUILayout.EndScrollView();
        if(NineStudio.PublishButton("保存美术配置")) AssetDatabase.SaveAssets();
    }
}

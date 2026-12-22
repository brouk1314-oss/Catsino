using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[CustomEditor(typeof(CasinoBreakableWorkshop))]
public sealed class CasinoBreakableWorkshopInspector : Editor
{
    public override void OnInspectorGUI()=>DrawStudio(false);
    internal void DrawStudio(bool panel)
    {
        if(!panel)NineStudio.Head(2,true);
        serializedObject.Update();
        if(NineStudio.Fold("测试资源与引用")){
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewRoot"),new GUIContent("预览根节点"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("stageCamera"),new GUIContent("工作台相机"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("testPrefabs"),new GUIContent("测试预制体"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("displayNames"),new GUIContent("中文显示名称"),true);
        }
        EditorGUILayout.PropertyField(serializedObject.FindProperty("selectedIndex"),new GUIContent("当前序号"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("overrideSeverity"),new GUIContent("覆盖破碎强度"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("testSeverity"),new GUIContent("测试破碎强度"));
        if(NineStudio.Fold("镜头与字体")){
        EditorGUILayout.PropertyField(serializedObject.FindProperty("orbitPitch"),new GUIContent("相机俯仰角"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("orbitYaw"),new GUIContent("相机水平角"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("cameraDistance"),new GUIContent("透视相机距离"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("fieldOfView"),new GUIContent("透视视角（FOV）"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("minimumDistance"),new GUIContent("最近距离"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maximumDistance"),new GUIContent("最远距离"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("orbitSensitivity"),new GUIContent("旋转灵敏度"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("zoomSensitivity"),new GUIContent("缩放灵敏度"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("chineseFont"),new GUIContent("中文界面字体"));
        }
        serializedObject.ApplyModifiedProperties();
        if(!panel)return;
        var workshop = (CasinoBreakableWorkshop)target;
        EditorGUILayout.Space();
        if(NineStudio.Tips)EditorGUILayout.HelpBox("把环境物件预制体拖入测试列表，再将选中的物件放到舞台。在层级窗口中编辑其破碎组件；进入播放模式可测试受击和碎块运动。", MessageType.Info);
        if (NineStudio.Action("在场景中显示选中预制体")) CasinoBreakableWorkshopBuilder.LoadPreview(workshop);
        if (NineStudio.Action("选中当前测试物件") && workshop.previewRoot && workshop.previewRoot.childCount > 0)
            Selection.activeGameObject = workshop.previewRoot.GetChild(0).gameObject;
        using (new EditorGUI.DisabledScope(Application.isPlaying || !workshop.previewRoot || workshop.previewRoot.childCount == 0))
        {
            if (NineStudio.PublishButton("将测试物件修改应用到预制体"))
                CasinoBreakableWorkshopBuilder.ApplyPreview(workshop);
        }
        using (new EditorGUI.DisabledScope(Application.isPlaying || !workshop.SelectedPrefab))
        {
            if (NineStudio.Action("为选中预制体添加破碎组件"))
                CasinoBreakableWorkshopBuilder.AddBreakableToSelected(workshop);
        }
    }
}

public static class CasinoBreakableWorkshopBuilder
{
    public const string ScenePath = "Assets/Scenes/BreakableWorkshop.unity";
    const string PropFolder = "Assets/CasinoDungeon/Obstacles";
    const string ArtFolder = "Assets/CasinoDungeon/BreakableWorkshop";

    [MenuItem("Tools/NinelifeCat/场景/破碎物件工作台")]
    public static void Open()
    {
        BuildMissing();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var workshop = UnityEngine.Object.FindFirstObjectByType<CasinoBreakableWorkshop>();
        if (workshop)
        {
            Selection.activeGameObject = workshop.gameObject;
            if (SceneView.lastActiveSceneView)
            {
                SceneView.lastActiveSceneView.in2DMode = false;
                SceneView.lastActiveSceneView.orthographic = false;
                SceneView.lastActiveSceneView.FrameSelected();
            }
        }
    }

    [MenuItem("Tools/NinelifeCat/工具/补全破碎工作台资源")]
    public static void BuildMissing()
    {
        if (Application.isPlaying) throw new InvalidOperationException("请先退出播放模式。");
        if (!AssetDatabase.IsValidFolder(ArtFolder))
            AssetDatabase.CreateFolder("Assets/CasinoDungeon", "BreakableWorkshop");
        var crate = Sample("BreakableCrate", "Assets/Synty/PolygonGeneric/Models/SM_Gen_Prop_Crate_01.fbx");
        var chair = Sample("BreakableChair", "Assets/Synty/PolygonGeneric/Models/SM_Gen_Prop_Chair_01.fbx");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) return;

        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            var workshopObject = new GameObject("破碎物件工作台（点击此处编辑）");
            var workshop = workshopObject.AddComponent<CasinoBreakableWorkshop>();
            workshop.displayNames = new[] { "示例方箱", "木箱", "椅子" };
            workshop.testPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder+"/BreakableBox.prefab"),
                crate,chair
            };
            var preview = new GameObject("预览根节点（当前预制体实例）").transform;
            preview.SetParent(workshopObject.transform, false);
            workshop.previewRoot = preview;

            var cameraObject = new GameObject("工作台相机");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = false;
            camera.fieldOfView = 50f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.045f,.035f,.075f);
            cameraObject.AddComponent<AudioListener>();
            workshop.stageCamera = camera;

            var lightObject = new GameObject("主光源");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.7f;
            light.color = new Color(1f,.88f,.75f);
            lightObject.transform.rotation = Quaternion.Euler(48f,-35f,0f);

            var fillObject = new GameObject("补光源");
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 12f;
            fill.intensity = 2.2f;
            fill.color = new Color(.7f,.5f,1f);
            fillObject.transform.position = new Vector3(-3,4,-2);

            Box("工作台地面",null,new Vector3(0,-.32f,0),new Vector3(18,.4f,18),
                ColorMat("Floor",new Color(.12f,.1f,.17f)));
            Box("测试台",null,new Vector3(0,-.08f,0),new Vector3(4,.12f,4),
                ColorMat("Stage",new Color(.26f,.13f,.23f)));
            var gold=ColorMat("Stage Rim",new Color(.9f,.6f,.22f));
            Box("台沿·北",null,new Vector3(0,-.01f,2),new Vector3(4,.08f,.09f),gold);
            Box("台沿·南",null,new Vector3(0,-.01f,-2),new Vector3(4,.08f,.09f),gold);
            Box("台沿·东",null,new Vector3(2,-.01f,0),new Vector3(.09f,.08f,4),gold);
            Box("台沿·西",null,new Vector3(-2,-.01f,0),new Vector3(.09f,.08f,4),gold);

            LoadPreview(workshop);
            workshop.FrameCurrent();
            EditorSceneManager.SaveScene(scene,ScenePath);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene,true);
        }
    }

    static GameObject Sample(string name,string modelPath)
    {
        string path=PropFolder+"/"+name+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(existing)return existing;
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if(!model)return null;
        var previewScene=EditorSceneManager.NewPreviewScene();
        var root=new GameObject(name);
        EditorSceneManager.MoveGameObjectToScene(root,previewScene);
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
        visual.name="外观模型";
        var component=root.AddComponent<CasinoBreakable>();
        component.FitColliderToVisuals();
        var saved=PrefabUtility.SaveAsPrefabAsset(root,path);
        EditorSceneManager.ClosePreviewScene(previewScene);
        return saved;
    }

    static Material ColorMat(string name,Color color)
    {
        string path=ArtFolder+"/"+name.Replace(' ','_')+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material)return material;
        var shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(!shader)shader=Shader.Find("Standard");
        material=new Material(shader);material.color=color;
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;
        if(parent)go.transform.SetParent(parent,false);
        go.transform.position=pos;
        go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=material;
        return go;
    }

    public static void LoadPreview(CasinoBreakableWorkshop workshop)
    {
        if(!workshop || !workshop.previewRoot)return;
        if(Application.isPlaying){workshop.SpawnSelected();return;}
        for(int i=workshop.previewRoot.childCount-1;i>=0;i--)
            Undo.DestroyObjectImmediate(workshop.previewRoot.GetChild(i).gameObject);
        var prefab=workshop.SelectedPrefab;
        if(!prefab)return;
        var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,workshop.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(instance,"预览破碎物件预制体");
        instance.transform.SetParent(workshop.previewRoot,false);
        instance.transform.localPosition=Vector3.zero;
        workshop.FrameCurrent();
        EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
        SceneView.RepaintAll();
    }

    public static void ApplyPreview(CasinoBreakableWorkshop workshop)
    {
        if(!workshop || !workshop.previewRoot || workshop.previewRoot.childCount==0)return;
        var instance=PrefabUtility.GetNearestPrefabInstanceRoot(workshop.previewRoot.GetChild(0).gameObject);
        if(!instance)return;
        PrefabUtility.ApplyPrefabInstance(instance,InteractionMode.AutomatedAction);
        AssetDatabase.SaveAssets();
    }

    public static void AddBreakableToSelected(CasinoBreakableWorkshop workshop)
    {
        var prefab=workshop.SelectedPrefab;
        if(!prefab)return;
        string path=AssetDatabase.GetAssetPath(prefab);
        if(!path.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("请先把这个模型保存为预制体，再添加破碎组件。");
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var component=root.GetComponent<CasinoBreakable>();
            if(!component)component=root.AddComponent<CasinoBreakable>();
            component.FitColliderToVisuals();
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        LoadPreview(workshop);
    }
}


[InitializeOnLoad]
public static class CasinoBreakableSceneViewMode
{
    static CasinoBreakableSceneViewMode()
    {
        EditorSceneManager.sceneOpened += (scene, mode) =>
        {
            if (scene.path == CasinoBreakableWorkshopBuilder.ScenePath)
                EditorApplication.delayCall += EnsurePerspective;
        };
        EditorApplication.delayCall += EnsurePerspective;
        EditorApplication.update += EnsurePerspective;
    }

    public static void EnsurePerspective()
    {
        if (Application.isPlaying ||
            SceneManager.GetActiveScene().path != CasinoBreakableWorkshopBuilder.ScenePath) return;
        var workshop = UnityEngine.Object.FindFirstObjectByType<CasinoBreakableWorkshop>();
        foreach (var view in Resources.FindObjectsOfTypeAll<SceneView>())
        {
            if (!view.in2DMode && !view.orthographic) continue;
            view.in2DMode = false;
            view.orthographic = false;
            if (workshop && workshop.previewRoot && workshop.stageCamera)
                view.LookAt(workshop.previewRoot.position + Vector3.up * .6f,
                    workshop.stageCamera.transform.rotation, 5f, false, true);
            view.Repaint();
        }
    }
}

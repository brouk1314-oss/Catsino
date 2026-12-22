using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class CasinoCorridorWorkshopWindow : EditorWindow
{
    public const string ScenePath = "Assets/Scenes/CorridorWorkshop.unity";
    public static CasinoCorridorWorkshop Workshop => UnityEngine.Object.FindFirstObjectByType<CasinoCorridorWorkshop>();
    string message = "编辑「走廊原稿」，在「拼接预览」查看整段效果；试走不需要发布。";
    bool failed;
    Vector2 scroll;

    [MenuItem("Tools/NinelifeCat/场景/走廊工作台")]
    public static void Open()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if(!File.Exists(ScenePath)) Create();
        else EditorSceneManager.OpenScene(ScenePath);
        ShowPanel();
    }
    [MenuItem("Tools/NinelifeCat/工作台/走廊制作")]
    public static void ShowPanel()
    {
        var window = GetWindow<CasinoCorridorWorkshopWindow>("走廊制作",true,typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow"));
        window.minSize = new Vector2(340,420);
        window.Show();
    }
    void OnGUI()
    {
        NineStudio.Head(1);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        if(NineStudio.Tips) EditorGUILayout.HelpBox("「走廊原稿」保存地板、侧墙、装饰和局部灯光。本地 +Z 是前进方向，两端保持畅通。正式地图沿连接方向重复铺设这个模块。",MessageType.Info);
        var w = Workshop;
        if(!w)
        {
            if(NineStudio.Action("打开走廊工作台")) Open();
            EditorGUILayout.EndScrollView(); return;
        }
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            EditorGUILayout.ObjectField("当前正式资源",w.sourcePrefab,typeof(GameObject),false);
            EditorGUI.BeginChangeCheck();
            float width = EditorGUILayout.FloatField("原稿宽度（米）",w.moduleWidth);
            float length = EditorGUILayout.FloatField("原稿长度（米）",w.moduleLength);
            float test = EditorGUILayout.FloatField("试走走廊总长（米）",w.testLength);
            bool preserve=EditorGUILayout.Toggle("保留模型比例 · 末端裁切",w.preserveModuleProportions);
            if(EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(w,"修改走廊调试尺寸");
                w.moduleWidth=width; w.moduleLength=length; w.testLength=test;
                w.preserveModuleProportions=preserve;
                EditorSceneManager.MarkSceneDirty(w.gameObject.scene);
            }
            if(NineStudio.Tips) EditorGUILayout.HelpBox("原稿尺寸是模块的实际尺寸。正式走廊会对齐当前门洞宽度 "+w.ActualWidth.ToString("0.##")+" 米；拼接预览和试走使用相同的生成代码。",MessageType.None);
            if(NineStudio.Action("选中走廊原稿 · 在此添加物件",GUILayout.Height(30))) Selection.activeGameObject=w.module;
            if(NineStudio.Action("校验地面、两端通路和碰撞")) Run(()=>ValidateOrThrow(w));
            if(NineStudio.Action("按 Floor_Tile_01_F 原始比例适配地板")) Run(()=>CasinoFloorTileTools.Adapt());
            if(NineStudio.Action("刷新整段拼接预览",GUILayout.Height(30))) Run(()=>Refresh(w));
            if(NineStudio.Fold("资源与光影")) {
            if(NineStudio.Action("重新载入正式走廊（先备份当前草稿）")) Run(()=>Reload(w));
            if(NineStudio.Action("打开共享光影配置")) Selection.activeObject=CasinoEnvironmentWorkshop.EnsureStyle();
            if(NineStudio.Action("返回房间工作台")) { CasinoRoomWorkshopWindow.Open(); GUIUtility.ExitGUI(); }
            }
        }
        EditorGUILayout.HelpBox(message,failed?MessageType.Error:MessageType.Info);
        if(NineStudio.Tips) EditorGUILayout.HelpBox("Ctrl+S 保存调试场景草稿。点击「保存并应用」才会更新正式走廊。退出 Play 后修改。WASD 移动、Shift 加速、R 回起点。",MessageType.None);
        EditorGUILayout.EndScrollView();
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        using(new EditorGUILayout.HorizontalScope(EditorStyles.helpBox)){
            if(NineStudio.Action("试走草稿",GUILayout.Height(30))) Run(()=>
            {
                ValidateOrThrow(w); Refresh(w); EditorSceneManager.SaveScene(w.gameObject.scene); EditorApplication.isPlaying=true;
            });
            if(NineStudio.PublishButton("保存并应用",GUILayout.Height(34))) Run(()=>Publish(w));
            
        }
    }
    void Run(Action action)
    {
        try {action(); failed=false; message="操作完成。试走只使用草稿；应用后正式地图加载更新的走廊资源。";}
        catch(Exception error) {failed=true;message=error.Message;Debug.LogWarning(message);}
    }
    static Transform Child(string name,Transform parent)
    {
        var t=new GameObject(name).transform; t.SetParent(parent,false); return t;
    }
    public static void Create()
    {
        if(File.Exists(ScenePath)) throw new InvalidOperationException("走廊工作台已存在，不会覆盖草稿。");
        var style=CasinoEnvironmentWorkshop.EnsureStyle();
        if(!style.corridorTile) throw new InvalidOperationException("共享环境尚未配置完整走廊模块。");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        var w=new GameObject("走廊工作台（独立类型）").AddComponent<CasinoCorridorWorkshop>();
        w.sourcePrefab=style.corridorTile;
        w.moduleWidth=style.corridorTileWidth; w.moduleLength=style.corridorTileLength;
        w.preserveModuleProportions=style.preserveCorridorTileProportions;
        LoadModule(w,style);
        w.assemblyPreview=Child("拼接预览（自动生成，编辑左侧原稿）",w.transform);
        w.lightingPreview=Child("共享光影预览（不进入走廊资源）",w.transform);
        var camera=Child("试走相机（不进入走廊资源）",w.transform).gameObject.AddComponent<Camera>();
        camera.tag="MainCamera"; camera.orthographic=false; camera.fieldOfView=50f;
        camera.transform.position=new Vector3(0,15,-12);camera.transform.LookAt(Vector3.zero);
        camera.gameObject.AddComponent<AudioListener>();w.previewCamera=camera;
        Refresh(w);
        EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenePath);
    }
    static void LoadModule(CasinoCorridorWorkshop w,CasinoEnvironmentStyle style)
    {
        w.module=UnityEngine.Object.Instantiate(style.corridorTile,w.transform,false);
        w.module.name="走廊原稿（地板、侧墙、装饰、局部灯光放这里）";
        w.module.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        w.module.transform.localScale=Vector3.one;
        if(!w.module.GetComponent<CasinoCorridorGeometry>()) w.module.AddComponent<CasinoCorridorGeometry>();
    }
    internal static void Refresh(CasinoCorridorWorkshop w)
    {
        if(Application.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode)return;
        CheckDimensions(w);
        var style=CasinoEnvironmentWorkshop.EnsureStyle();
        foreach(Transform t in w.assemblyPreview.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(t.gameObject);
        foreach(Transform t in w.lightingPreview.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(t.gameObject);
        var copy=UnityEngine.Object.Instantiate(style);
        try
        {
            copy.corridorTile=w.module;copy.corridorTileLength=w.moduleLength;copy.corridorTileWidth=w.moduleWidth;
            copy.preserveCorridorTileProportions=w.preserveModuleProportions;
            copy.BuildCorridor(new Rect(12-w.ActualWidth*.5f,-w.testLength*.5f,w.ActualWidth,w.testLength),w.assemblyPreview,true);
            style.CreateLighting(w.lightingPreview,w.previewCamera);
            foreach(var t in w.assemblyPreview.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags=HideFlags.NotEditable;
        }
        finally {UnityEngine.Object.DestroyImmediate(copy);}
        EditorSceneManager.MarkSceneDirty(w.gameObject.scene);SceneView.RepaintAll();
    }
    static void CheckDimensions(CasinoCorridorWorkshop w)
    {
        if(!w || !w.module) throw new InvalidOperationException("走廊原稿丢失，请恢复 Module 引用。");
        foreach(float value in new[]{w.moduleWidth,w.moduleLength,w.testLength})
            if(float.IsNaN(value)||float.IsInfinity(value)||value<1||value>100) throw new InvalidOperationException("原稿宽度、长度和测试长度应在 1～100 米之间。");
        if(w.testLength<2) throw new InvalidOperationException("试走总长度至少为 2 米。");
    }
    internal static List<string> Validate(CasinoCorridorWorkshop w)
    {
        var errors=new List<string>();
        try{CheckDimensions(w);}catch(Exception error){errors.Add(error.Message);return errors;}
        var root=w.module.transform;
        if(!w.module.activeSelf || root.position.sqrMagnitude>.0001f || Quaternion.Angle(root.rotation,Quaternion.identity)>.01f || (root.lossyScale-Vector3.one).sqrMagnitude>.0001f) errors.Add("原稿根节点应启用，位于原点、无旋转且缩放为1。");
        if(!w.sourcePrefab || !AssetDatabase.GetAssetPath(w.sourcePrefab).EndsWith(".prefab",StringComparison.OrdinalIgnoreCase)) errors.Add("正式走廊 Prefab 引用丢失。");
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
        {
            if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0) errors.Add(t.name+" 存在丢失脚本。");
            if(t.GetComponent<Camera>()||t.GetComponent<AudioListener>()||t.GetComponent<CasinoRoomLayout>()||t.GetComponent<CasinoPrototype>()||t.GetComponent<CasinoCorridorWorkshop>()||t.GetComponent<Canvas>()) errors.Add(t.name+" 包含相机、房型或全局逻辑，请移到走廊原稿以外。");
            var light=t.GetComponent<Light>();
            if(light && light.type!=LightType.Point && light.type!=LightType.Spot) errors.Add(t.name+" 局部灯光请使用 Point 或 Spot。");
            var volume=t.GetComponent<UnityEngine.Rendering.Volume>();
            if(volume&&volume.isGlobal) errors.Add(t.name+" Global Volume 请在共享光影中编辑。");
        }
        var renderers=root.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
        if(!renderers.Any(r=>Mathf.Abs(r.bounds.max.y)<.05f && r.bounds.min.x<=0 && r.bounds.max.x>=0 && r.bounds.min.z<=0 && r.bounds.max.z>=0)) errors.Add("原稿中央需要地面，地板顶面保持 Y=0。");
        foreach(var r in renderers)
            if(r.bounds.min.x < -w.moduleWidth*.5f-.6f || r.bounds.max.x>w.moduleWidth*.5f+.6f || r.bounds.min.z < -w.moduleLength*.5f-.05f || r.bounds.max.z>w.moduleLength*.5f+.05f) errors.Add(r.name+" 超出原稿尺寸，可能在重复拼接时重叠。");
        var colliders=root.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
        if(w.preserveModuleProportions)
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                if(filter.sharedMesh&&!filter.sharedMesh.isReadable)errors.Add(filter.name+" 保比例末端裁切需要模型开启 Read/Write。");
        foreach(var c in colliders)
            if(!(c is BoxCollider || c is CapsuleCollider || c is SphereCollider || c is MeshCollider mesh && mesh.convex)) errors.Add(c.name+" 请使用简单 Collider 或 Convex MeshCollider。");
        if(errors.Count>0) return errors.Distinct().ToList();
        Physics.SyncTransforms();
        bool Blocked(Vector3 p)
        {
            // Convert actual player radius into source X scale, so the check
            // also catches a passage made too narrow by production scaling.
            float radius=.35f*Mathf.Max(1,w.moduleWidth/w.ActualWidth);
            foreach(var c in colliders) foreach(float y in new[]{.39f,.75f,1f})
            {var center=p+Vector3.up*y;if((c.ClosestPoint(center)-center).sqrMagnitude<radius*radius)return true;}
            return false;
        }
        float margin=.4f*Mathf.Max(1,w.moduleWidth/w.ActualWidth);
        int width=Mathf.Max(2,Mathf.CeilToInt((w.moduleWidth-2*margin)/.25f)+1);
        int length=Mathf.Max(2,Mathf.CeilToInt((w.moduleLength-.8f)/.25f)+1);
        Vector3 Point(int x,int z)=>new Vector3(Mathf.Lerp(-w.moduleWidth*.5f+margin,w.moduleWidth*.5f-margin,(float)x/(width-1)),0,Mathf.Lerp(-w.moduleLength*.5f+.4f,w.moduleLength*.5f-.4f,(float)z/(length-1)));
        var visited=new bool[width,length];var queue=new Queue<Vector2Int>();
        int middle=width/2;
        if(!Blocked(Point(middle,0))){queue.Enqueue(new Vector2Int(middle,0));visited[middle,0]=true;}
        while(queue.Count>0)
        {
            var p=queue.Dequeue();foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
            {var n=p+d;if(n.x<0||n.x>=width||n.y<0||n.y>=length||visited[n.x,n.y]||Blocked(Point(n.x,n.y)))continue;visited[n.x,n.y]=true;queue.Enqueue(n);}
        }
        if(!visited[middle,length-1])errors.Add("走廊两端不连通，或入口被碰撞物阻挡。");
        return errors;
    }
    internal static void ValidateOrThrow(CasinoCorridorWorkshop w)
    {var errors=Validate(w);if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors));}

    internal static void Publish(CasinoCorridorWorkshop w)
    {
        ValidateOrThrow(w);
        var style=CasinoEnvironmentWorkshop.EnsureStyle();
        string path=AssetDatabase.GetAssetPath(w.sourcePrefab);
        Backup(w);
        Directory.CreateDirectory("output/corridor-workshop/backups");
        File.Copy(path,"output/corridor-workshop/backups/Module-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".prefab");
        var prefab=PrefabUtility.SaveAsPrefabAsset(w.module,path);
        if(!prefab)throw new InvalidOperationException("走廊 Prefab 保存失败。");
        Undo.RecordObject(style,"应用走廊模块");
        style.corridorTile=prefab;style.corridorTileWidth=w.moduleWidth;style.corridorTileLength=w.moduleLength;
        style.preserveCorridorTileProportions=w.preserveModuleProportions;
        w.sourcePrefab=prefab;EditorUtility.SetDirty(style);AssetDatabase.SaveAssets();
        Refresh(w);EditorSceneManager.SaveScene(w.gameObject.scene);
    }
    static void Backup(CasinoCorridorWorkshop w)
    {
        if(!EditorSceneManager.SaveScene(w.gameObject.scene))throw new InvalidOperationException("草稿保存失败。");
        Directory.CreateDirectory("output/corridor-workshop/backups");
        File.Copy(w.gameObject.scene.path,"output/corridor-workshop/backups/Draft-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".unity");
    }
    static void Reload(CasinoCorridorWorkshop w)
    {
        var style=CasinoEnvironmentWorkshop.EnsureStyle();
        if(!style.corridorTile)throw new InvalidOperationException("没有正式走廊资源。");
        Backup(w);Undo.DestroyObjectImmediate(w.module);
        Undo.RecordObject(w,"载入正式走廊");w.sourcePrefab=style.corridorTile;
        w.moduleWidth=style.corridorTileWidth;w.moduleLength=style.corridorTileLength;
        w.preserveModuleProportions=style.preserveCorridorTileProportions;
        LoadModule(w,style);Undo.RegisterCreatedObjectUndo(w.module,"载入走廊原稿");
        Refresh(w);EditorSceneManager.SaveScene(w.gameObject.scene);
    }
    [DrawGizmo(GizmoType.Selected|GizmoType.NonSelected)]
    static void Guides(CasinoCorridorWorkshop w,GizmoType type)
    {
        if(!w.module)return;
        Gizmos.color=Color.cyan;Gizmos.DrawWireCube(Vector3.zero,new Vector3(w.moduleWidth,.03f,w.moduleLength));
        Handles.Label(new Vector3(-w.moduleWidth*.5f,1,-w.moduleLength*.5f),"走廊原稿 · 编辑这里");
        Handles.Label(new Vector3(12,1,-w.testLength*.5f),"正式拼接预览 · 修改原稿后刷新");
    }
}

[CustomEditor(typeof(CasinoCorridorWorkshop))]
sealed class CasinoCorridorWorkshopInspector:Editor
{
    public override void OnInspectorGUI()
    {
        NineStudio.Head(1,true);
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("module"),new GUIContent("走廊原稿"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("sourcePrefab"),new GUIContent("正式预制体"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("moduleLength"),new GUIContent("模块长度"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("moduleWidth"),new GUIContent("模块宽度"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("testLength"),new GUIContent("试走长度"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("preserveModuleProportions"),new GUIContent("保留模型比例"),true);
        if(NineStudio.Fold("走廊预览与高级引用")){
        EditorGUILayout.PropertyField(serializedObject.FindProperty("assemblyPreview"),new GUIContent("拼接预览"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("lightingPreview"),new GUIContent("灯光预览"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewCamera"),new GUIContent("预览相机"),true);
        }
        serializedObject.ApplyModifiedProperties();
    }
}

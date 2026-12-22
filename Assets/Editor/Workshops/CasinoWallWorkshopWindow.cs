using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CasinoWallWorkshopWindow : EditorWindow
{
    public const string Path = "Assets/Scenes/WallWorkshop.unity";
    const string Decor = "墙体工作台装饰";
    Vector2 scroll;

    [MenuItem("Tools/NinelifeCat/场景/墙体工作台")]
    public static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Path);
        Panel();
        FocusWall();
    }

    [MenuItem("Tools/NinelifeCat/工作台/墙体工作台")]
    public static void Panel()
    {
        var w = GetWindow<CasinoWallWorkshopWindow>("墙体工作台", true, typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow"));
        w.minSize = new Vector2(340,480);
        w.Show();
    }

    static void FocusWall()
    {
        SceneView.lastActiveSceneView?.LookAt(new Vector3(0,1,0), Quaternion.Euler(16,-22,0), 5, false);
    }

    void OnEnable() => Undo.undoRedoPerformed += RefreshAfterUndo;
    void OnDisable() => Undo.undoRedoPerformed -= RefreshAfterUndo;
    void RefreshAfterUndo()
    {
        var scene = SceneManager.GetSceneByPath(Path);
        if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var w = scene.GetRootGameObjects().Select(g=>g.GetComponent<CasinoWallWorkshop>()).FirstOrDefault(x=>x);
        if (w && ValidModel(w.wallModel) && w.ornaments.All(o=>o.prefab && PrefabUtility.IsPartOfPrefabAsset(o.prefab))) Preview(w);
        Repaint();
    }

    void OnGUI()
    {
        NineStudio.Head(9);
        using var disabled = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode);
        var scene = SceneManager.GetSceneByPath(Path);
        var w = scene.isLoaded ? scene.GetRootGameObjects().Select(g=>g.GetComponent<CasinoWallWorkshop>()).FirstOrDefault(x=>x) : null;
        if (!w)
        {
            if (NineStudio.Action("打开墙体工作台")) Open();
            return;
        }
        using var view = new EditorGUILayout.ScrollViewScope(scroll);
        scroll = view.scrollPosition;
        var so = new SerializedObject(w);
        if (NineStudio.Fold("01   墙体尺寸与表面", true))
        {
            foreach (var key in new[]{"wallModel","height","thickness","surface"})
                EditorGUILayout.PropertyField(so.FindProperty(key));
        }
        EditorGUILayout.HelpBox("拖入静态 FBX 或模型预制体，X 长、Y 高、Z 厚。按 2.5 米重复，余量均分。清空模型恢复旧墙。", MessageType.None);
        if (NineStudio.Fold("02   柱子", true))
        {
            foreach (var key in new[]{"pillarPrefab","pillarWidth","pillarDepth","pillarAboveWall","wallOverlap"})
                EditorGUILayout.PropertyField(so.FindProperty(key));
        }
        if (NineStudio.Fold("03   墙面装饰", true))
        {
            EditorGUILayout.HelpBox("拖入 Project 中的预制体。装饰沿每个固定墙段重复，封口留空。位置 0 为段中心，高度 1 为墙顶。",MessageType.None);
            EditorGUILayout.PropertyField(so.FindProperty("ornaments"), true);
        }
        bool changed = so.ApplyModifiedProperties();
        if (!ValidModel(w.wallModel)) { EditorGUILayout.HelpBox("请使用 Project 中的静态模型根对象。",MessageType.Error); return; }
        if (w.ornaments.Any(o=>!o.prefab || !PrefabUtility.IsPartOfPrefabAsset(o.prefab) || o.prefab.transform.parent))
        {
            EditorGUILayout.HelpBox("请为每一项指定预制体根对象，或移除空项。",MessageType.Warning);
            return;
        }
        if (NineStudio.Action("刷新预览") || changed) Preview(w);
        if (NineStudio.Action("聚焦墙面")) FocusWall();
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("保存后返回房间制作，在「结构与共享环境」中应用到当前房型。旧草稿需先升级结构。",MessageType.Info);
        if (NineStudio.Action("保存墙体草稿",GUILayout.Height(30))) { Preview(w); EditorSceneManager.SaveScene(scene); }
        if (NineStudio.Action("返回房间工作台")) { CasinoRoomWorkshopWindow.Open(); GUIUtility.ExitGUI(); }
    }

    public static void Preview(CasinoWallWorkshop w)
    {
        var wall = w.transform.Find("固定墙段");
        Style(wall,w,Vector2Int.up,false,false);
        BuildPreviewPillars(w,wall);
        EditorSceneManager.MarkSceneDirty(w.gameObject.scene);
        SceneView.RepaintAll();
    }

    public static void ApplySaved(CasinoRoomShell shell)
    {
        var scene = EditorSceneManager.OpenPreviewScene(Path);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        try
        {
            var w = scene.GetRootGameObjects().Select(g=>g.GetComponent<CasinoWallWorkshop>()).First(x=>x);
            if (!ValidModel(w.wallModel)) throw new InvalidOperationException("请检查墙体模型。");
            if (w.ornaments.Any(o=>!o.prefab || !PrefabUtility.IsPartOfPrefabAsset(o.prefab) || o.prefab.transform.parent))
                throw new InvalidOperationException("请先修复墙体草稿中的装饰引用。");
            foreach (var dir in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
            {
                var side = shell.FindSide(dir);
                if (side == null) throw new InvalidOperationException("房型缺少墙段或封口。");
                var parts = side.wall.Cast<Transform>().Where(t=>t.name.StartsWith("固定墙段") || t.gameObject==side.closedCap).ToArray();
                if (parts.Length!=3 || !parts.Contains(side.closedCap.transform)) throw new InvalidOperationException("仅支持标准的两段墙与中央封口。");
                foreach (var part in parts) Style(part,w,dir,part.gameObject==side.closedCap,true);
            }
            BuildRoomPillars(shell,w);
            Undo.SetCurrentGroupName("应用房间墙体");
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(shell.gameObject.scene);
        }
        catch { Undo.RevertAllDownToGroup(group); throw; }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    const string Pillars = "墙体工作台柱子";
    static void BuildPreviewPillars(CasinoWallWorkshop w, Transform wall)
    {
        var old=w.transform.Find(Pillars);
        if(old) DestroyImmediate(old.gameObject);
        if(!w.pillarPrefab) return;
        var root=new GameObject(Pillars).transform;
        SceneManager.MoveGameObjectToScene(root.gameObject,w.gameObject.scene);
        root.SetParent(w.transform,false);
        float half=wall.localScale.x*.5f;
        for(int i=-1;i<=1;i++)
            AddPillar(root,w,new Vector3(i==0?0:i*(half-w.pillarWidth*.5f+w.wallOverlap),0,0),false);
    }

    static void BuildRoomPillars(CasinoRoomShell shell,CasinoWallWorkshop w)
    {
        var old=shell.transform.Find(Pillars);
        if(old) Undo.DestroyObjectImmediate(old.gameObject);
        if(!w.pillarPrefab) return;
        var root=new GameObject(Pillars).transform;
        SceneManager.MoveGameObjectToScene(root.gameObject,shell.gameObject.scene);
        root.SetParent(shell.transform,false);
        Undo.RegisterCreatedObjectUndo(root.gameObject,"创建房间柱子");
        var corners=new System.Collections.Generic.List<Vector3>();
        foreach(var side in shell.sides)
        {
            var d=side.direction;
            bool x=d.y!=0;
            var cap=side.closedCap.transform;
            float center=x?cap.localPosition.x:cap.localPosition.z;
            float half=(x?cap.localScale.x:cap.localScale.z)*.5f;
            float fixedAxis=x?cap.localPosition.z:cap.localPosition.x;
            var key=d.x+"_"+d.y;
            var doors=new GameObject("门边柱_"+key).transform;
            SceneManager.MoveGameObjectToScene(doors.gameObject,shell.gameObject.scene);
            doors.SetParent(root,false);
            Undo.RegisterCreatedObjectUndo(doors.gameObject,"创建门边柱");
            foreach(int sign in new[]{-1,1})
            {
                var local=x?new Vector3(center+sign*(half+w.pillarWidth*.5f),0,fixedAxis):
                    new Vector3(fixedAxis,0,center+sign*(half+w.pillarWidth*.5f));
                AddPillar(doors,w,side.wall.TransformPoint(local),true);
            }
            var middle=new GameObject("无门中柱_"+key).transform;
            SceneManager.MoveGameObjectToScene(middle.gameObject,shell.gameObject.scene);
            middle.SetParent(root,false);
            Undo.RegisterCreatedObjectUndo(middle.gameObject,"创建无门中柱");
            AddPillar(middle,w,side.wall.TransformPoint(cap.localPosition-Vector3.up*cap.localPosition.y),true);
            doors.gameObject.SetActive(!side.closedCap.activeSelf);
            middle.gameObject.SetActive(side.closedCap.activeSelf);
            foreach(var t in side.wall.Cast<Transform>().Where(t=>t.name.StartsWith("固定墙段")))
            {
                float axis=x?t.localPosition.x:t.localPosition.z;
                float extent=(x?t.localScale.x:t.localScale.z)*.5f;
                float outer=axis+Mathf.Sign(axis)*(extent-w.wallOverlap);
                var dims=shell.GetComponent<CasinoRoomLayout>().Dimensions;
                corners.Add(new Vector3(Mathf.Sign(x?outer:fixedAxis)*(dims.x*.5f-w.pillarWidth*.5f),0,
                    Mathf.Sign(x?fixedAxis:outer)*(dims.y*.5f-w.pillarDepth*.5f)));
            }
        }
        foreach(var p in corners)
            if(!root.Cast<Transform>().Any(t=>t.name=="柱子"&&Vector3.Distance(t.localPosition,p)<.01f))
                AddPillar(root,w,p,true);
    }

    static void AddPillar(Transform root,CasinoWallWorkshop w,Vector3 position,bool record)
    {
        var holder=new GameObject("柱子").transform;
        SceneManager.MoveGameObjectToScene(holder.gameObject,root.gameObject.scene);
        holder.SetParent(root,false);
        holder.localPosition=position;
        var model=(GameObject)PrefabUtility.InstantiatePrefab(w.pillarPrefab,holder);
        var bounds=model.GetComponentInChildren<Renderer>().bounds;
        foreach(var r in model.GetComponentsInChildren<Renderer>())bounds.Encapsulate(r.bounds);
        if(Mathf.Min(bounds.size.x,bounds.size.y,bounds.size.z)<.001f)throw new InvalidOperationException("柱子预制体尺寸无效。");
        model.transform.position+=holder.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        holder.localScale=new Vector3(w.pillarWidth/bounds.size.x,(w.height+w.pillarAboveWall)/bounds.size.y,w.pillarDepth/bounds.size.z);
        if(record)Undo.RegisterCreatedObjectUndo(holder.gameObject,"创建柱子");
    }

    const string Modules = "墙体工作台模块";

    static void BuildModules(Transform part, CasinoWallWorkshop w, Vector2Int dir, bool record)
    {
        var old = part.Find(Modules);
        if (old)
        {
            if (record) Undo.DestroyObjectImmediate(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }
        var legacy = part.Find("墙面模型（Wall_Tile_01）");
        if (legacy)
        {
            if (record) Undo.RecordObject(legacy.gameObject,"切换墙体模型");
            legacy.gameObject.SetActive(!w.wallModel);
            if (PrefabUtility.IsPartOfPrefabInstance(legacy)) PrefabUtility.RecordPrefabInstancePropertyModifications(legacy.gameObject);
        }
        else if (part.TryGetComponent<Renderer>(out var box))
        {
            if (record) Undo.RecordObject(box,"切换墙体模型");
            box.enabled = !w.wallModel;
        }
        if (!w.wallModel) return;
        var root = new GameObject(Modules).transform;
        SceneManager.MoveGameObjectToScene(root.gameObject,part.gameObject.scene);
        root.SetParent(part,false);
        var s = part.localScale;
        root.localScale = new Vector3(1/s.x,1/s.y,1/s.z);
        if (record) Undo.RegisterCreatedObjectUndo(root.gameObject,"拼接墙体");
        float length = dir.y!=0 ? s.x : s.z;
        int count = Mathf.Max(1,Mathf.RoundToInt(length/2.5f));
        float step = length/count;
        var rotation = Quaternion.LookRotation(new Vector3(dir.x,0,dir.y));
        for (int i=0;i<count;i++)
        {
            var holder = new GameObject("墙块 "+(i+1)).transform;
            SceneManager.MoveGameObjectToScene(holder.gameObject,part.gameObject.scene);
            holder.SetParent(root,false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(w.wallModel,holder);
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers)
            {
                bounds.Encapsulate(r.bounds);
                if (!w.surface) continue;
                r.sharedMaterials = Enumerable.Repeat(w.surface,r.sharedMaterials.Length).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            var size = bounds.size;
            if (Mathf.Min(size.x,size.y,size.z)<.0001f) { DestroyImmediate(root.gameObject); throw new InvalidOperationException("墙体模型必须有长、高和厚度。"); }
            model.transform.position += holder.position-bounds.center;
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
            holder.localScale = new Vector3(step/size.x,w.height/size.y,w.thickness/size.z);
            holder.localRotation = rotation;
            holder.localPosition = rotation * Vector3.right * ((i+.5f)*step-length*.5f);
            if (record) Undo.RegisterCreatedObjectUndo(holder.gameObject,"拼接墙块");
        }
    }

    static bool ValidModel(GameObject model)
    {
        if (!model) return true;
        if (!PrefabUtility.IsPartOfPrefabAsset(model) || model.transform.parent) return false;
        var meshes = model.GetComponentsInChildren<MeshFilter>();
        return model.GetComponentsInChildren<MeshRenderer>().Length>0 && meshes.Any(f=>f.sharedMesh && f.sharedMesh.bounds.size.sqrMagnitude>0);
    }

    static void Style(Transform part,CasinoWallWorkshop w,Vector2Int dir,bool cap,bool record)
    {
        bool alongX = dir.y!=0;
        var s = part.localScale;
        if (record && !cap && w.pillarPrefab)
        {
            var shell = part.GetComponentInParent<CasinoRoomShell>();
            var door = part.parent.Cast<Transform>().First(t=>t.name.StartsWith("无连接时封口"));
            if (shell)
            {
                float total = alongX ? shell.GetComponent<CasinoRoomLayout>().Dimensions.x :
                    shell.GetComponent<CasinoRoomLayout>().Dimensions.y;
                float opening = alongX ? door.localScale.x : door.localScale.z;
                float authoredLength = (total - opening) * .5f - w.pillarWidth * .5f - 2f * w.wallOverlap;
                if (alongX) s.x = authoredLength;
                else s.z = authoredLength;
            }
        }
        if (record) Undo.RecordObject(part,"调整墙体");
        var pos = part.localPosition;
        if (record && !cap && w.pillarPrefab)
        {
            var door = part.parent.Cast<Transform>().First(t=>t.name.StartsWith("无连接时封口"));
            float center = alongX ? door.localPosition.x : door.localPosition.z;
            float half = (alongX ? door.localScale.x : door.localScale.z) * .5f;
            float length = alongX ? s.x : s.z;
            float axis = alongX ? pos.x : pos.z;
            float target = center + Mathf.Sign(axis-center) * (half + w.wallOverlap + (length+w.wallOverlap)*.5f);
            if (alongX) pos.x = target;
            else pos.z = target;
        }
        pos.y += (w.height-s.y)*.5f;
        part.localPosition = pos;
        part.localScale = alongX ? new Vector3(s.x+(!cap&&record&&w.pillarPrefab?w.wallOverlap:0),w.height,w.thickness) : new Vector3(w.thickness,w.height,s.z+(!cap&&record&&w.pillarPrefab?w.wallOverlap:0));
        var visual = part.Find("墙面模型（Wall_Tile_01）");
        var renderers = visual ? visual.GetComponentsInChildren<Renderer>(true) : part.GetComponents<Renderer>();
        foreach (var r in renderers)
        {
            if (record) Undo.RecordObject(r,"墙面材质");
            var original = PrefabUtility.GetCorrespondingObjectFromSource(r);
            r.sharedMaterials = w.surface ? Enumerable.Repeat(w.surface,r.sharedMaterials.Length).ToArray()
                : original ? original.sharedMaterials : new[]{AssetDatabase.LoadAssetAtPath<Material>("Assets/CasinoEnvironment/RoomWall.mat")};
            if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        BuildModules(part,w,dir,record);
        var old = part.Find(Decor);
        if (old)
        {
            if (record) Undo.DestroyObjectImmediate(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }
        if (cap || w.ornaments.Count==0) return;
        var root = new GameObject(Decor).transform;
        SceneManager.MoveGameObjectToScene(root.gameObject,part.gameObject.scene);
        root.SetParent(part,false);
        var scale = part.localScale;
        root.localScale = new Vector3(1/scale.x,1/scale.y,1/scale.z);
        if (record) Undo.RegisterCreatedObjectUndo(root.gameObject,"添加墙饰");
        var facing = Quaternion.LookRotation(new Vector3(-dir.x,0,-dir.y));
        foreach (var o in w.ornaments)
        {
            var item = ((GameObject)PrefabUtility.InstantiatePrefab(o.prefab,root)).transform;
            item.localPosition = facing * new Vector3(-o.offset*(alongX?s.x:s.z)*.5f,(o.elevation-.5f)*w.height,w.thickness*.5f+o.depth);
            item.localRotation = facing * Quaternion.Euler(o.rotation);
            item.localScale = o.prefab.transform.localScale * o.scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            if (record) Undo.RegisterCreatedObjectUndo(item.gameObject,"添加墙饰");
        }
    }
}
[CustomEditor(typeof(CasinoWallWorkshop))]
public sealed class CasinoWallWorkshopInspector : Editor
{
    public override void OnInspectorGUI()
    {
        NineStudio.Head(9,true);
        if (NineStudio.Action("编辑墙体与装饰")) CasinoWallWorkshopWindow.Panel();
    }
}

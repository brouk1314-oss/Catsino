using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CasinoFloorTileTools
{
    const string Folder="output/floor-adaptation";
    internal const string ModelGuid="6b38e9733df1c9c4d98663df2d5accc9";
    [Serializable] public sealed class InstanceInfo
    {
        public string hierarchy;
        public bool editableDraft;
        public Vector3 localScale,worldScale,boundsSize,boundsCenter;
    }
    [Serializable] public sealed class Report
    {
        public string asset;
        public float importScale;
        public Vector3 nativeSize,nativeCenter;
        public float moduleWidth,moduleLength,actualWidth;
        public List<InstanceInfo> instances=new List<InstanceInfo>();
    }
    static CasinoFloorTileTools()
    {
        EditorApplication.update+=Poll;
        EditorSceneManager.sceneOpened+=(_,__)=>EditorApplication.delayCall+=RestorePreview;
        EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=RestorePreview;};
        EditorApplication.delayCall+=RestorePreview;
    }
    static void RestorePreview()
    {
        if(Application.isPlaying||EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var w=CasinoCorridorWorkshopWindow.Workshop;
        if(w&&w.preserveModuleProportions&&w.assemblyPreview)CasinoCorridorWorkshopWindow.Refresh(w);
        var room=CasinoRoomWorkshopWindow.Workshop;
        var style=CasinoEnvironmentWorkshop.Style;
        if(room&&style&&style.preserveCorridorTileProportions)CasinoEnvironmentWorkshop.SyncPreview(room);
    }
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        string path=Folder+"/editor.request";
        if(!File.Exists(path))return;
        string command;
        try{command=File.ReadAllText(path).Trim();File.Delete(path);}catch(IOException){return;}
        try
        {
            Directory.CreateDirectory(Folder);
            if(command=="inspect")File.WriteAllText(Folder+"/inspect.json",JsonUtility.ToJson(Inspect(),true));
            else if(command=="adapt")Adapt();
            else if(command=="verify")Verify();
            else throw new InvalidOperationException("Unknown floor request: "+command);
        }
        catch(Exception error){File.WriteAllText(Folder+"/failure.result",error.ToString());Debug.LogException(error);}
    }
    internal static Bounds NativeBounds(GameObject asset)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        GameObject instance=null;
        try
        {
            instance=UnityEngine.Object.Instantiate(asset);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(instance,scene);
            instance.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            instance.transform.localScale=Vector3.one;
            return BoundsOf(instance);
        }
        finally {if(instance)UnityEngine.Object.DestroyImmediate(instance);EditorSceneManager.ClosePreviewScene(scene);}
    }
    internal static Bounds BoundsOf(GameObject go)
    {
        var renderers=go.GetComponentsInChildren<Renderer>(true);
        if(renderers.Length==0)throw new InvalidOperationException(go.name+" 没有可测量的模型。");
        var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);return bounds;
    }
    static string Hierarchy(Transform t)=>t.parent?Hierarchy(t.parent)+"/"+t.name:t.name;
    internal static Report Inspect()
    {
        string path=AssetDatabase.GUIDToAssetPath(ModelGuid);
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!asset)throw new InvalidOperationException("找不到 Floor_Tile_01_F 模型。");
        var bounds=NativeBounds(asset);
        var report=new Report{asset=path,importScale=((ModelImporter)AssetImporter.GetAtPath(path)).globalScale,nativeSize=bounds.size,nativeCenter=bounds.center};
        var workshop=CasinoCorridorWorkshopWindow.Workshop;
        if(workshop)
        {
            report.moduleWidth=workshop.moduleWidth;report.moduleLength=workshop.moduleLength;report.actualWidth=workshop.ActualWidth;
            foreach(var t in workshop.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)))
            {
                if(!t.name.StartsWith("Floor_Tile_01_F",StringComparison.OrdinalIgnoreCase))continue;
                var b=BoundsOf(t.gameObject);
                report.instances.Add(new InstanceInfo{hierarchy=Hierarchy(t),editableDraft=t.IsChildOf(workshop.module.transform),localScale=t.localScale,worldScale=t.lossyScale,boundsSize=b.size,boundsCenter=b.center});
            }
        }
        return report;
    }

    [MenuItem("Tools/NinelifeCat/工具/适配当前走廊地板")]
    public static void Adapt()
    {
        var w=CasinoCorridorWorkshopWindow.Workshop;
        if(!w||!w.module)throw new InvalidOperationException("请先打开走廊工作台。");
        string path=AssetDatabase.GUIDToAssetPath(ModelGuid);
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);var native=NativeBounds(asset);
        var floor=w.module.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Floor_Tile_01_F");
        if(!floor)throw new InvalidOperationException("走廊原稿中没有 Floor_Tile_01_F，请先把模型放进原稿。");
        Directory.CreateDirectory(Folder+"/backups");
        EditorSceneManager.SaveScene(w.gameObject.scene);
        string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        File.Copy(w.gameObject.scene.path,Folder+"/backups/BeforeFloor-"+stamp+".unity");
        File.Copy(path+".meta",Folder+"/backups/FloorModel-"+stamp+".meta");
        // Runtime geometric clipping needs CPU mesh access; geometry and import
        // scale stay unchanged.
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
        Undo.RecordObjects(new UnityEngine.Object[]{w,floor},"按地砖原始比例适配走廊");
        float uniform=w.ActualWidth/native.size.x;
        floor.gameObject.SetActive(true);
        floor.localScale=Vector3.one*uniform;
        floor.localRotation=Quaternion.identity;
        floor.localPosition=Vector3.zero;
        var measured=BoundsOf(floor.gameObject);
        floor.position-=new Vector3(measured.center.x,measured.max.y,measured.center.z);
        w.moduleWidth=w.ActualWidth;w.moduleLength=native.size.z*uniform;w.preserveModuleProportions=true;
        foreach(Transform t in w.module.transform)
        {
            if(t.name=="地面（顶面Y=0）"){Undo.RecordObject(t.gameObject,"隐藏重复灰盒地板");t.gameObject.SetActive(false);}
            if(!t.name.StartsWith("侧墙",StringComparison.Ordinal))continue;
            Undo.RecordObject(t,"对齐侧墙与地砖节长");
            var b=BoundsOf(t.gameObject);var scale=t.localScale;scale.z*=w.moduleLength/b.size.z;t.localScale=scale;
            var position=t.localPosition;position.x=Mathf.Sign(position.x)*w.moduleWidth*.5f;position.z=0;t.localPosition=position;
        }
        CasinoCorridorWorkshopWindow.ValidateOrThrow(w);
        CasinoCorridorWorkshopWindow.Publish(w);
        File.WriteAllText(Folder+"/after.json",JsonUtility.ToJson(Inspect(),true));
        Verify();Selection.activeGameObject=floor.gameObject;CasinoCorridorWorkshopWindow.ShowPanel();
        File.WriteAllText(Folder+"/adapt.result","PASS: native floor "+native.size+", uniform scale "+uniform+", corridor module "+w.moduleWidth+" × "+w.moduleLength+", floor top Y=0, published with proportion-preserving end cuts.");
    }

    public static void Verify()
    {
        var style=CasinoEnvironmentWorkshop.Style;
        if(!style||!style.preserveCorridorTileProportions)throw new InvalidOperationException("保比例模式未应用到共享环境。");
        var results=new List<string>();
        foreach(float length in new[]{3f,9f,10f,12f,24.14f})
            foreach(bool horizontal in new[]{false,true})
            {
                var fixture=new GameObject("Temporary floor proportion check");fixture.transform.position=new Vector3(10000,0,10000);
                try
                {
                    var rect=horizontal?new Rect(-length*.5f,-2.25f,length,4.5f):new Rect(-2.25f,-length*.5f,4.5f,length);
                    style.BuildCorridor(rect,fixture.transform,!horizontal);
                    Physics.SyncTransforms();
                    var floors=fixture.GetComponentsInChildren<Transform>().Where(t=>t.name=="Floor_Tile_01_F").ToArray();
                    Require(floors.Length==Mathf.CeilToInt(length/4.5f-.00001f),"Unexpected floor count at "+length+"m "+(horizontal?"horizontal":"vertical")+": "+floors.Length);
                    var bounds=BoundsOf(floors[0].gameObject);
                    foreach(var tile in floors)
                    {
                        Vector3 s=tile.lossyScale;Require(Mathf.Abs(s.x-s.y)<.00001f&&Mathf.Abs(s.x-s.z)<.00001f,"Floor stretched non-uniformly");
                        bounds.Encapsulate(BoundsOf(tile.gameObject));
                        Require(Mathf.Abs(BoundsOf(tile.gameObject).max.y)<.0001f,"Floor top is not Y=0");
                    }
                    Require(Mathf.Abs((horizontal?bounds.size.x:bounds.size.z)-length)<.001f,"End cut overshoots or leaves a gap");
                    Require(Mathf.Abs((horizontal?bounds.size.z:bounds.size.x)-4.5f)<.001f,"Floor width changed");
                    foreach(var collider in fixture.GetComponentsInChildren<Collider>().Where(c=>c.enabled))
                    {
                        var b=collider.bounds;float min=horizontal?b.min.x-10000:b.min.z-10000,max=horizontal?b.max.x-10000:b.max.z-10000;
                        Require(min>=-length*.5f-.002f&&max<=length*.5f+.002f,"Collider exceeds trimmed corridor");
                    }
                    results.Add("PASS: "+length+"m "+(horizontal?"horizontal":"vertical")+"; uniform floor scale, exact coverage, Y=0, collider trim");
                }
                finally{UnityEngine.Object.DestroyImmediate(fixture);}
            }
        File.WriteAllLines(Folder+"/verify.result",results);
    }
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}

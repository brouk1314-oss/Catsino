using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CasinoWallReplacement
{
    const string Folder="output/wall-replacement",SurfacePath="Assets/CasinoEnvironment/WallSurface.prefab",Visual="墙面模型（Wall_Tile_01）";
    static CasinoWallReplacement(){EditorApplication.update+=Poll;}
    static bool Wall(string name)=>name.Contains("墙")&&!name.Contains("灯")&&!name.Contains("墙面模型")||name.Contains("护栏")||name.Contains("封口")||name=="Wall"||name=="Corridor Rail";
    static GameObject Model()=>AssetDatabase.FindAssets("Wall_Tile_01 t:Model").Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)=="Wall_Tile_01").Select(AssetDatabase.LoadAssetAtPath<GameObject>).First();
    static string Hash(string path){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));}
    static Dictionary<string,string> Materials(GameObject model)=>model.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(AssetDatabase.GetAssetPath).Where(p=>File.Exists(p)&&p.EndsWith(".mat")).Distinct().ToDictionary(p=>p,Hash);
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        string request=Folder+"/editor.request";if(!File.Exists(request))return;
        string command;try{command=File.ReadAllText(request).Trim();File.Delete(request);}catch(IOException){return;}
        try
        {
            Directory.CreateDirectory(Folder);var model=Model();var bounds=CasinoFloorTileTools.NativeBounds(model);
            File.WriteAllText(Folder+"/model.txt",AssetDatabase.GetAssetPath(model)+"\nNative size: "+bounds.size+"\nMaterials:\n"+string.Join("\n",Materials(model).Keys));
            if(command=="apply")Apply(model);
            else if(command=="verify")Verify(model);
            else if(command=="restore")EditorSceneManager.OpenScene("Assets/Scenes/RoomWorkshop.unity");
        }
        catch(Exception error){File.WriteAllText(Folder+"/failure.result",error.ToString());Debug.LogException(error);}
    }
    static GameObject CreateSurface(GameObject model)
    {
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(SurfacePath);if(existing)return existing;
        var root=new GameObject("WallSurface（保留模型原材质）");
        try
        {
            var child=UnityEngine.Object.Instantiate(model,root.transform,false);
            child.transform.localPosition=Vector3.zero;child.transform.localRotation=Quaternion.identity;child.transform.localScale=Vector3.one;
            var b=CasinoFloorTileTools.BoundsOf(child);
            if(b.size.x<b.size.z){child.transform.localRotation=Quaternion.Euler(0,90,0);b=CasinoFloorTileTools.BoundsOf(child);}
            var fit=new GameObject("尺寸适配").transform;fit.SetParent(root.transform,false);child.transform.SetParent(fit,false);
            child.transform.localPosition-=b.center;
            fit.localScale=new Vector3(1/b.size.x,1/b.size.y,1/b.size.z);
            return PrefabUtility.SaveAsPrefabAsset(root,SurfacePath);
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    public static bool ApplyToBox(GameObject go)
    {
        if(!Wall(go.name)||go.transform.Find(Visual)||!go.TryGetComponent<Renderer>(out var renderer))return false;
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(SurfacePath);if(!prefab)return false;
        var filter=go.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)return false;
        var bounds=filter.sharedMesh.bounds;
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(prefab,go.transform);visual.name=Visual;
        visual.transform.localPosition=bounds.center;visual.transform.localScale=bounds.size;
        // The old transform carries the segment dimensions. Rotate the unit
        // model before that scaling so vertical walls face the right way.
        Vector3 size=Vector3.Scale(bounds.size,go.transform.lossyScale);
        if(Mathf.Abs(size.z)>Mathf.Abs(size.x))visual.transform.localRotation=Quaternion.Euler(0,90,0);
        renderer.enabled=false;return true;
    }
    static int Replace(GameObject root)
    {
        int count=0;foreach(var renderer in root.GetComponentsInChildren<Renderer>(true).ToArray())if(ApplyToBox(renderer.gameObject))count++;return count;
    }
    static void Verify(GameObject model)
    {
        int count=0;var surface=AssetDatabase.LoadAssetAtPath<GameObject>(SurfacePath);
        var expected=model.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
        Action<GameObject> check=root=>
        {
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if(!Wall(renderer.name))continue;
                var visual=renderer.transform.Find(Visual);
                if(renderer.enabled||!visual)throw new Exception("仍有旧墙面："+renderer.name);
                var materials=visual.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
                if(!materials.SequenceEqual(expected))throw new Exception("墙面材质引用不同："+renderer.name);
                count++;
            }
        };
        string active=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        EditorSceneManager.SaveOpenScenes();
        foreach(var path in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/Scenes"}).Select(AssetDatabase.GUIDToAssetPath))
        {
            var scene=EditorSceneManager.OpenScene(path);foreach(var root in scene.GetRootGameObjects())check(root);
        }
        foreach(var path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/CasinoRooms","Assets/CasinoEnvironment"}).Select(AssetDatabase.GUIDToAssetPath))
        {
            if(path==SurfacePath)continue;var root=PrefabUtility.LoadPrefabContents(path);
            try{check(root);}finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        var art=CasinoArtMenu.GetArt();var style=CasinoEnvironmentWorkshop.EnsureStyle();
        if(art.wall!=surface||art.corridorRail!=surface||style.fallbackWall!=surface||style.corridorRail!=surface)throw new Exception("运行时墙面引用错误");
        if(!string.IsNullOrEmpty(active))EditorSceneManager.OpenScene(active);
        File.WriteAllText(Folder+"/verify.result",$"PASS: {count} wall segments across all project scenes and room/environment prefabs use Wall_Tile_01 with the source material references; runtime bindings match.");
    }
    static void Apply(GameObject model)
    {
        var materialHashes=Materials(model);
        string backup=Folder+"/backups/"+DateTime.Now.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
        foreach(var path in materialHashes.Keys)File.Copy(path,backup+"/"+Path.GetFileName(path));
        if(!EditorSceneManager.SaveOpenScenes())throw new Exception("当前场景保存失败，未替换墙体。");
        string active=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        var sourcePath=AssetDatabase.GetAssetPath(model);var importer=(ModelImporter)AssetImporter.GetAtPath(sourcePath);
        if(!importer.isReadable){File.Copy(sourcePath+".meta",backup+"/WallModel.meta");importer.isReadable=true;importer.SaveAndReimport();}
        var surface=CreateSurface(model);int prefabs=0,scenes=0,segments=0;
        foreach(string path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/CasinoRooms","Assets/CasinoEnvironment"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".prefab")&&p!=SurfacePath).ToArray())
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                int changed=Replace(root);if(changed==0)continue;
                File.Copy(path,backup+"/Prefab-"+(prefabs++)+"-"+Path.GetFileName(path));
                PrefabUtility.SaveAsPrefabAsset(root,path);segments+=changed;
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        foreach(string path in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/Scenes"}).Select(AssetDatabase.GUIDToAssetPath).ToArray())
        {
            File.Copy(path,backup+"/"+Path.GetFileName(path));
            var scene=EditorSceneManager.OpenScene(path);int changed=0;
            foreach(var root in scene.GetRootGameObjects())changed+=Replace(root);
            if(changed>0){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);scenes++;segments+=changed;}
        }
        var art=CasinoArtMenu.GetArt();art.wall=surface;art.corridorRail=surface;EditorUtility.SetDirty(art);
        var style=CasinoEnvironmentWorkshop.EnsureStyle();style.fallbackWall=surface;style.corridorRail=surface;EditorUtility.SetDirty(style);AssetDatabase.SaveAssets();
        foreach(var pair in materialHashes)if(Hash(pair.Key)!=pair.Value)
        {
            File.Copy(backup+"/"+Path.GetFileName(pair.Key),pair.Key,true);
            AssetDatabase.ImportAsset(pair.Key,ImportAssetOptions.ForceUpdate);
            if(Hash(pair.Key)!=pair.Value)throw new Exception("墙面材质文件发生变化："+pair.Key);
        }
        var expected=model.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
        var actual=surface.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
        if(!actual.SequenceEqual(expected))throw new Exception("墙面材质引用不一致。");
        if(!string.IsNullOrEmpty(active))EditorSceneManager.OpenScene(active);
        var room=CasinoRoomWorkshopWindow.Workshop;if(room){CasinoEnvironmentWorkshop.SyncPreview(room);EditorSceneManager.SaveScene(room.gameObject.scene);}
        var corridor=CasinoCorridorWorkshopWindow.Workshop;if(corridor){CasinoCorridorWorkshopWindow.Refresh(corridor);EditorSceneManager.SaveScene(corridor.gameObject.scene);}
        File.WriteAllText(Folder+"/apply.result",$"PASS: {scenes} scenes, {prefabs} prefabs, {segments} wall segments replaced; production fallback and corridor wall bound; original material references and file hashes unchanged. Backups: {backup}");
        Debug.Log("墙面已替换为 Wall_Tile_01，原材质保持不变。");
    }
}

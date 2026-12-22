using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
public static class CasinoCarpetWorkshop
{
    public const string MaterialPath="Assets/CasinoEnvironment/DefaultRedCarpet.mat";
    public static Material EnsureMaterial()
    {
        var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if(material)return material;
        var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Standard");
        material=new Material(shader);material.color=new Color(.72f,.055f,.09f,1);
        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",material.color);
        AssetDatabase.CreateAsset(material,MaterialPath);return material;
    }
    public static CasinoCarpetRoute Ensure(CasinoRoomWorkshop w)
    {
        if(!w||!w.room)throw new System.Exception("请先打开房间工作台。");
        var carpet=w.room.GetComponent<CasinoCarpetRoute>();
        if(!carpet)carpet=Undo.AddComponent<CasinoCarpetRoute>(w.room.gameObject);
        if(!carpet.fallbackMaterial){Undo.RecordObject(carpet,"默认红地毯");carpet.fallbackMaterial=EnsureMaterial();EditorUtility.SetDirty(carpet);}
        return carpet;
    }
    public static void Preview(CasinoRoomWorkshop w,Vector2Int[] exits)
    {
        var carpet=Ensure(w);
        var old=w.transform.Find("地毯预览（不发布）");
        if(old)Object.DestroyImmediate(old.gameObject);
        var root=new GameObject("地毯预览（不发布）").transform;
        root.SetParent(w.transform,false);
        CasinoCarpetRoute.Build(carpet,root,exits,w.room.Dimensions);
        EditorSceneManager.MarkSceneDirty(w.gameObject.scene);
    }
}
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CasinoGachaAssetBuilder
{
    const string Folder="Assets/CasinoDungeon";
    const string MachinePath="Assets/Resources/CasinoGachaMachine.prefab";
    const string OrbPath=Folder+"/WeaponOrb.prefab";

    [MenuItem("Tools/NinelifeCat/工具/补全扭蛋资源与武器图标")]
    public static void BuildMissing()
    {
        Directory.CreateDirectory(Folder+"/Materials");Directory.CreateDirectory(Folder+"/WeaponIcons");AssetDatabase.Refresh();
        var balance=Resources.Load<CasinoBalance>(CasinoBalance.ResourceName);
        foreach(var weapon in balance.weapons)
            if(!weapon.icon&&weapon.heldModel)weapon.icon=MakeIcon(weapon.heldModel);
        EditorUtility.SetDirty(balance);
        var glow=Material("GachaGlow",Color.white,true);
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(OrbPath))BuildOrb(glow,balance.weapons.First(w=>w.icon).icon);
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath))BuildMachine(glow);
        var settings=Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");
        if(!settings.exitRoomPrefab){settings.exitRoomPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath).GetComponent<CasinoGachaMachine>();EditorUtility.SetDirty(settings);}
        AssetDatabase.SaveAssets();
    }
    public static void BuildBatch()
    {
        BuildMissing();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Gym.unity");
        if(!scene.GetRootGameObjects().Any(o=>o.name=="出口房扭蛋机 · 共享预制体"))
        {
            var machine=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MachinePath));
            machine.name="出口房扭蛋机 · 共享预制体";machine.transform.position=new Vector3(21,0,-22);
            var orb=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(OrbPath));
            orb.name="武器光球 · 共享预制体";orb.transform.position=new Vector3(25,1,-22);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("Gacha resources, weapon icons and Gym displays saved.");
    }
    static Material Material(string name,Color color,bool glow=false)
    {
        string path=Folder+"/Materials/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material)return material;
        material=new Material(Shader.Find(glow?"NineLives/Gacha Glow":"Universal Render Pipeline/Unlit"));
        material.SetColor(glow?"_GlowColor":"_BaseColor",color);
        if(glow){material.SetFloat("_GlowIntensity",.3f);material.SetFloat("_RimPower",2.4f);}
        AssetDatabase.CreateAsset(material,path);return material;
    }
    static GameObject Shape(Transform parent,string name,PrimitiveType shape,Vector3 pos,Vector3 size,Material material)
    {
        var go=GameObject.CreatePrimitive(shape);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=size;
        Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;return go;
    }
    static Transform Node(Transform parent,string name,Vector3 position)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;
    }
    static void BuildOrb(Material glow,Sprite defaultIcon)
    {
        var root=new GameObject("Weapon Orb");var orb=root.AddComponent<CasinoGachaOrb>();
        orb.glow=Shape(root.transform,"Soft glowing shell",PrimitiveType.Sphere,Vector3.zero,Vector3.one*1.5f,glow).GetComponent<Renderer>();
        orb.billboard=Node(root.transform,"Icon Billboard",Vector3.zero);
        orb.icon=orb.billboard.gameObject.AddComponent<SpriteRenderer>();orb.icon.sprite=defaultIcon;orb.icon.sortingOrder=8;
        PrefabUtility.SaveAsPrefabAsset(root,OrbPath);Object.DestroyImmediate(root);
    }
    static void BuildMachine(Material glow)
    {
        var dark=Material("MachineBody",new Color(.15f,.11f,.23f));var gold=Material("MachineTrim",new Color(.78f,.49f,.18f));
        var black=Material("MachineSlot",new Color(.045f,.035f,.075f));var cyan=Material("ExitMark",new Color(.25f,.65f,.62f));
        var root=new GameObject("Exit Room - Gacha and Exit");var machine=root.AddComponent<CasinoGachaMachine>();
        machine.machineVisual=Node(root.transform,"Gacha Machine Visual",Vector3.zero);
        Shape(machine.machineVisual,"Body",PrimitiveType.Cube,new Vector3(0,.7f,0),new Vector3(1.65f,1.4f,1.25f),dark);
        Shape(machine.machineVisual,"Base Trim",PrimitiveType.Cube,new Vector3(0,.12f,0),new Vector3(1.8f,.24f,1.4f),gold);
        Shape(machine.machineVisual,"Globe Seat",PrimitiveType.Cube,new Vector3(0,1.35f,0),new Vector3(1.6f,.16f,1.3f),gold);
        var globe=Shape(machine.machineVisual,"Capsule Globe",PrimitiveType.Sphere,new Vector3(0,1.95f,0),Vector3.one*1.6f,glow);
        Shape(machine.machineVisual,"Top Cap",PrimitiveType.Cylinder,new Vector3(0,2.7f,0),new Vector3(1.15f,.1f,1.15f),gold);
        Shape(machine.machineVisual,"Collection Slot",PrimitiveType.Cube,new Vector3(0,.58f,.65f),new Vector3(.85f,.38f,.09f),black);
        Shape(machine.machineVisual,"Tray",PrimitiveType.Cube,new Vector3(0,.36f,.77f),new Vector3(1,.12f,.45f),gold);
        var knob=Shape(machine.machineVisual,"Turn Handle",PrimitiveType.Cylinder,new Vector3(.5f,1,.71f),new Vector3(.3f,.08f,.3f),gold);knob.transform.localRotation=Quaternion.Euler(90,0,0);
        for(int i=0;i<3;i++)Shape(machine.machineVisual,"Display Capsule "+i,PrimitiveType.Sphere,new Vector3((i-1)*.33f,1.8f,.15f),Vector3.one*.45f,i==1?cyan:gold);
        machine.glowingEdges=new[]{globe.GetComponent<Renderer>()};machine.outline=machine.machineVisual.gameObject.AddComponent<CasinoCreatureOutline>();
        var outlineData=new SerializedObject(machine.outline);var exclusions=outlineData.FindProperty("excludedRenderers");exclusions.arraySize=1;exclusions.GetArrayElementAtIndex(0).objectReferenceValue=globe.GetComponent<Renderer>();outlineData.ApplyModifiedPropertiesWithoutUndo();
        machine.launchPoint=Node(root.transform,"Orb Launch Point",new Vector3(0,2.2f,.45f));
        machine.orbPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(OrbPath).GetComponent<CasinoGachaOrb>();
        machine.exitMarker=Node(root.transform,"Exit Interaction Marker",new Vector3(0,0,-5.7f));
        foreach(int side in new[]{-1,1})Shape(machine.exitMarker,"Exit Pillar",PrimitiveType.Cube,new Vector3(side*1.1f,1.25f,0),new Vector3(.3f,2.5f,.4f),gold);
        Shape(machine.exitMarker,"Exit Beam",PrimitiveType.Cube,new Vector3(0,2.55f,0),new Vector3(2.5f,.25f,.4f),gold);
        Shape(machine.exitMarker,"Exit Step",PrimitiveType.Cube,new Vector3(0,.1f,.15f),new Vector3(2.3f,.2f,1.2f),cyan);
        Shape(machine.exitMarker,"Exit Sign",PrimitiveType.Cube,new Vector3(0,1.1f,-.05f),new Vector3(1.8f,1.8f,.12f),black);
        Shape(machine.exitMarker,"Exit Arrow Stem",PrimitiveType.Cube,new Vector3(0,1.1f,.05f),new Vector3(.75f,.16f,.12f),cyan);
        foreach(int side in new[]{-1,1})
        {var arrow=Shape(machine.exitMarker,"Exit Arrow",PrimitiveType.Cube,new Vector3(.33f,1.1f+side*.17f,.05f),new Vector3(.5f,.14f,.12f),cyan);arrow.transform.localRotation=Quaternion.Euler(0,0,side*45);}
        var canvasNode=new GameObject("Interaction Prompt",typeof(RectTransform),typeof(Canvas));canvasNode.transform.SetParent(root.transform,false);
        var canvas=canvasNode.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.sortingOrder=30;canvas.pixelPerfect=true;
        machine.promptRoot=canvasNode.GetComponent<RectTransform>();machine.promptRoot.sizeDelta=new Vector2(520,85);machine.promptRoot.localScale=Vector3.one*.01f;
        var textNode=new GameObject("Prompt Text",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));textNode.transform.SetParent(canvasNode.transform,false);
        var rect=textNode.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.sizeDelta=Vector2.zero;
        machine.prompt=textNode.GetComponent<Text>();machine.prompt.font=Resources.Load<Font>("BoldPixels");machine.prompt.fontSize=28;machine.prompt.resizeTextForBestFit=true;machine.prompt.resizeTextMinSize=14;machine.prompt.resizeTextMaxSize=28;machine.prompt.alignment=TextAnchor.MiddleCenter;machine.prompt.raycastTarget=false;machine.prompt.color=Color.white;machine.prompt.text="[E] Use Gacha Machine";
        var shadow=textNode.AddComponent<Shadow>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(2,-2);
        canvasNode.SetActive(false);
        PrefabUtility.SaveAsPrefabAsset(root,MachinePath);Object.DestroyImmediate(root);
    }
    static Sprite MakeIcon(GameObject model)
    {
        string path=Folder+"/WeaponIcons/"+model.name+".png";
        if(!File.Exists(path))
        {
            var scene=EditorSceneManager.NewPreviewScene();
            var instance=Object.Instantiate(model);SceneManager.MoveGameObjectToScene(instance,scene);
            var renderers=instance.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            var cameraObject=new GameObject("Weapon icon camera");SceneManager.MoveGameObjectToScene(cameraObject,scene);
            var camera=cameraObject.AddComponent<Camera>();camera.scene=scene;camera.orthographic=false;camera.fieldOfView=Mathf.Clamp(2f*Mathf.Atan(Mathf.Max(.3f,bounds.extents.magnitude*1.12f)/10f)*Mathf.Rad2Deg,5f,80f);
            camera.transform.position=bounds.center+new Vector3(3,4,-6).normalized*10;camera.transform.LookAt(bounds.center);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.allowHDR=false;
            var rt=new RenderTexture(192,192,24,RenderTextureFormat.ARGB32);rt.Create();camera.targetTexture=rt;
            RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt});
            var old=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(192,192,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,192,192),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());RenderTexture.active=old;
            Object.DestroyImmediate(texture);rt.Release();Object.DestroyImmediate(rt);EditorSceneManager.ClosePreviewScene(scene);
        }
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.spritePixelsPerUnit=192;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}

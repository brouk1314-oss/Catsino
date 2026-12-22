using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class CasinoRelicChestAssetBuilder
{
    const string Root = "Assets/Resources/CasinoRelicChestArt";
    const string PrefabPath = "Assets/Resources/CasinoRelicChest.prefab";

    [MenuItem("Nine Lives/Build Missing Relic Chest Assets")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Root))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            AssetDatabase.CreateFolder("Assets/Resources", "CasinoRelicChestArt");
        }
        var icons = new Sprite[7];
        for (int i = 0; i < icons.Length; i++) icons[i] = BuildIcon(i);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath)) return;

        var root = new GameObject("Relic Chest", typeof(CasinoRelicChest));
        var chest = root.GetComponent<CasinoRelicChest>();
        var visual = new GameObject("Chest Visual").transform;
        visual.SetParent(root.transform, false);
        chest.chestVisual = visual;
        var wood = MaterialAt("Chest Wood", new Color(.25f,.12f,.19f));
        var trim = MaterialAt("Chest Gold Trim", new Color(.95f,.66f,.25f));
        var inset = MaterialAt("Chest Interior Glow", new Color(1f,.77f,.29f));

        Box("Chest Base", visual, new Vector3(0,.42f,0), new Vector3(1.45f,.72f,1.08f), wood);
        Box("Front Latch", visual, new Vector3(0,.59f,.56f), new Vector3(.24f,.34f,.08f), trim);
        Box("Lower Trim", visual, new Vector3(0,.18f,.56f), new Vector3(1.5f,.11f,.09f), trim);
        var interior = Box("Lit Interior", visual, new Vector3(0,.8f,0), new Vector3(1.16f,.04f,.82f), inset);
        chest.interiorGlow = interior.GetComponent<Renderer>();
        var lid = new GameObject("Springy Lid Pivot").transform;
        lid.SetParent(visual, false);
        lid.localPosition = new Vector3(0,.85f,-.52f);
        chest.lidPivot = lid;
        Box("Chest Lid", lid, new Vector3(0,.08f,.52f), new Vector3(1.55f,.2f,1.13f), wood);
        Box("Lid Gold Strip", lid, new Vector3(0,.2f,.52f), new Vector3(1.58f,.05f,1.16f), trim);
        var lightObj = new GameObject("Interior Point Light");
        lightObj.transform.SetParent(visual, false);
        lightObj.transform.localPosition = new Vector3(0,1.02f,0);
        chest.glowLight = lightObj.AddComponent<Light>();
        chest.glowLight.type = LightType.Point;
        chest.glowLight.range = 4f;
        chest.glowLight.intensity = 0f;
        chest.glowLight.enabled = false;

        var canvasObj = new GameObject("Relic Reward Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.transform.SetParent(root.transform, false);
        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = .5f;

        var panel = UI("Reward Card", canvasObj.transform, new Vector2(288,186), new Vector2(1,1), new Vector2(1,1), new Vector2(1,1), new Vector2(-24,-210));
        chest.panelRoot = panel;
        var panelImage = panel.gameObject.AddComponent<Image>(); panelImage.color = new Color(.075f,.055f,.105f,.97f);
        var panelOutline = panel.gameObject.AddComponent<Outline>(); panelOutline.effectColor = new Color(.98f,.69f,.28f);
        chest.panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
        TextAt("Title", panel, "RELIC FOUND", new Vector2(0,-20), new Vector2(260,28), 22, TextAnchor.MiddleCenter, new Color(1,.77f,.34f));
        var iconSlot = UI("Relic Icon Hover", panel, new Vector2(86,86), new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(0,-60));
        var hit = iconSlot.gameObject.AddComponent<Image>(); hit.color = new Color(.19f,.14f,.25f,1f);
        var hover = iconSlot.gameObject.AddComponent<CasinoRelicChestHover>(); hover.chest = chest;
        var iconRect = UI("Replaceable Relic Icon", iconSlot, new Vector2(68,68), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(.5f,.5f), Vector2.zero);
        chest.iconImage = iconRect.gameObject.AddComponent<Image>(); chest.iconImage.raycastTarget = false;
        chest.iconFallback = TextAt("Icon Fallback", iconSlot, "?", Vector2.zero, new Vector2(64,64), 36, TextAnchor.MiddleCenter, Color.white);
        chest.iconFallback.raycastTarget = false;
        TextAt("Hover Hint", panel, "Hover for details", new Vector2(0,-119), new Vector2(260,20), 13, TextAnchor.MiddleCenter, new Color(.8f,.75f,.83f));
        chest.takeButton = ButtonAt("Take Relic", panel, "TAKE", new Vector2(-67,-157), new Vector2(124,36), new Color(.3f,.47f,.34f));
        chest.leaveButton = ButtonAt("Leave Relic", panel, "NOT NOW", new Vector2(67,-157), new Vector2(124,36), new Color(.38f,.24f,.35f));

        var tooltip = UI("Relic Tooltip", canvasObj.transform, new Vector2(360,166), new Vector2(1,1), new Vector2(1,1), new Vector2(1,1), new Vector2(-338,-205));
        chest.tooltipRoot = tooltip;
        var tipImage = tooltip.gameObject.AddComponent<Image>(); tipImage.color = new Color(.05f,.04f,.08f,.98f);
        var tipOutline = tooltip.gameObject.AddComponent<Outline>(); tipOutline.effectColor = new Color(.93f,.65f,.31f);
        chest.tooltipTitle = TextAt("Relic Name", tooltip, "Relic", new Vector2(0,-22), new Vector2(330,34), 21, TextAnchor.MiddleCenter, new Color(1,.78f,.36f));
        chest.tooltipBody = TextAt("Relic Effect", tooltip, "Effect", new Vector2(0,-90), new Vector2(324,94), 17, TextAnchor.UpperLeft, Color.white);
        chest.tooltipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        chest.tooltipBody.verticalOverflow = VerticalWrapMode.Truncate;

        chest.relicIcons = icons;
        panel.gameObject.SetActive(false);
        tooltip.gameObject.SetActive(false);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
    }

    static Material MaterialAt(string name, Color color)
    {
        var path = Root + "/" + name.Replace(' ','_') + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        material = new Material(shader); material.color = color;
        AssetDatabase.CreateAsset(material,path);
        return material;
    }

    static Sprite BuildIcon(int index)
    {
        string path = Root + "/Relic_" + index + ".png";
        if (!File.Exists(path))
        {
            Color[] palette = {new Color(.92f,.69f,.3f),new Color(.93f,.32f,.34f),new Color(.4f,.86f,.88f),
                new Color(.68f,.43f,.98f),new Color(.73f,.81f,1f),new Color(.46f,.9f,.55f),new Color(1f,.56f,.29f)};
            var tex = new Texture2D(32,32,TextureFormat.RGBA32,false); tex.filterMode=FilterMode.Point;
            var pixels = new Color[32*32];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float dx=x-15.5f,dy=y-15.5f;
                float d=Mathf.Abs(dx)+Mathf.Abs(dy);
                bool ring=d>15&&d<19;
                bool motif=false;
                switch(index)
                {
                    case 0: motif=(Mathf.Abs(dx)<4&&Mathf.Abs(dy)<7)||(dy>3&&dy<9&&Mathf.Abs(dx)<8);break;
                    case 1: motif=(dy> -9&&dy<10&&Mathf.Abs(dx)<(9-Mathf.Abs(dy+2)*.48f));break;
                    case 2: motif=Mathf.Abs(dx)<8&&Mathf.Abs(dy)<9&&(Mathf.Abs(dx)+Mathf.Abs(dy)>7||Mathf.Abs(dy)<2);break;
                    case 3: motif=Mathf.Abs(dx)<2||Mathf.Abs(dy)<2||Mathf.Abs(Mathf.Abs(dx)-Mathf.Abs(dy))<2;break;
                    case 4: motif=(dx*dx+dy*dy<68&&dy> -8)||(Mathf.Abs(dx)<7&&dy< -5&&dy> -11);break;
                    case 5: motif=(Mathf.Abs(dx)<9&&Mathf.Abs(dy)<4)||(Mathf.Abs(dy)<9&&Mathf.Abs(dx)<4);break;
                    case 6: motif=(dy<3&&dy> -7&&dx> -10&&dx<8)||(dy>1&&dy<9&&dx>1&&dx<11);break;
                }
                pixels[y*32+x]=ring?new Color(.16f,.09f,.2f):motif?palette[index]:Color.clear;
            }
            tex.SetPixels(pixels);tex.Apply();
            File.WriteAllBytes(path,tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer && (importer.textureType!=TextureImporterType.Sprite || importer.filterMode!=FilterMode.Point))
        { importer.textureType=TextureImporterType.Sprite;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static GameObject Box(string name,Transform parent,Vector3 pos,Vector3 size,Material material)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=size;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial=material;
        return go;
    }

    static RectTransform UI(string name,Transform parent,Vector2 size,Vector2 min,Vector2 max,Vector2 pivot,Vector2 pos)
    {
        var go=new GameObject(name,typeof(RectTransform));
        go.transform.SetParent(parent,false);
        var rect=(RectTransform)go.transform;
        rect.anchorMin=min;rect.anchorMax=max;rect.pivot=pivot;rect.sizeDelta=size;rect.anchoredPosition=pos;
        return rect;
    }

    static Text TextAt(string name,Transform parent,string value,Vector2 pos,Vector2 size,int fontSize,TextAnchor anchor,Color color)
    {
        var rect=UI(name,parent,size,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(.5f,.5f),pos);
        var text=rect.gameObject.AddComponent<Text>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text=value;text.fontSize=fontSize;text.alignment=anchor;text.color=color;
        return text;
    }

    static Button ButtonAt(string name,Transform parent,string label,Vector2 pos,Vector2 size,Color color)
    {
        var rect=UI(name,parent,size,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(.5f,.5f),pos);
        var image=rect.gameObject.AddComponent<Image>();image.color=color;
        var button=rect.gameObject.AddComponent<Button>();
        var text=TextAt("Label",rect,label,Vector2.zero,size,16,TextAnchor.MiddleCenter,Color.white);
        text.rectTransform.anchorMin=text.rectTransform.anchorMax=new Vector2(.5f,.5f);
        return button;
    }
}

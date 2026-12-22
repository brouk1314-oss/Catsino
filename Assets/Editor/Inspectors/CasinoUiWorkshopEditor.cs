using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System;
using System.Linq;

public static class CasinoUiWorkshopEditor
{
    public const string ScenePath="Assets/Scenes/UIWorkshop.unity";
    public const string GoldPath="Assets/Resources/CasinoGoldCounter.prefab";
    const string OldScenePath="Assets/Scenes/GoldUIWorkshop.unity";
    static void CopyRect(RectTransform from,RectTransform to)
    {
        to.anchorMin=from.anchorMin;to.anchorMax=from.anchorMax;to.pivot=from.pivot;
        to.sizeDelta=from.sizeDelta;to.anchoredPosition3D=from.anchoredPosition3D;
        to.localRotation=from.localRotation;to.localScale=from.localScale;
    }
    public static void SaveGold(CasinoGoldCounter gold)
    {
        gold.ResetPulse();gold.ApplyAppearance();
        var instance=PrefabUtility.GetNearestPrefabInstanceRoot(gold.gameObject);
        if(!instance||PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gold.gameObject)!=GoldPath)throw new Exception("金币对象不是共用 Prefab 实例");
        foreach(var c in gold.GetComponentsInChildren<Component>(true))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        PrefabUtility.ApplyPrefabInstance(instance,InteractionMode.AutomatedAction);
        // Unity treats root Rect Transform values as default overrides; copy them explicitly.
        var contents=PrefabUtility.LoadPrefabContents(GoldPath);
        try{CopyRect((RectTransform)gold.transform,(RectTransform)contents.transform);PrefabUtility.SaveAsPrefabAsset(contents,GoldPath);}
        finally{PrefabUtility.UnloadPrefabContents(contents);}
        AssetDatabase.SaveAssets();
    }
    static void RecordHierarchy(GameObject root)
    {
        foreach(var c in root.GetComponentsInChildren<Component>(true))
        {EditorUtility.SetDirty(c);if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
    }
    static void AdaptDeletedUiNodes(CasinoChoiceCanvas canvas)
    {
        foreach(var panel in canvas.Panels)
        {
            if(panel==null)continue;
            panel.descriptions=(panel.descriptions??Array.Empty<Text>()).Where(x=>x).ToArray();
            var buttons=panel.buttons??Array.Empty<Button>();
            var labels=panel.buttonLabels??Array.Empty<Text>();
            if(labels.Length!=buttons.Length)Array.Resize(ref labels,buttons.Length);
            for(int i=0;i<buttons.Length;i++)
                if(!buttons[i])labels[i]=null;
            panel.buttonLabels=labels;
        }
        EditorUtility.SetDirty(canvas);
        PrefabUtility.RecordPrefabInstancePropertyModifications(canvas);
    }
    public static void SaveAll(CasinoUiWorkshop workshop)
    {
        if(Application.isPlaying)throw new InvalidOperationException("请退出 Play 后保存");
        workshop.StopAnimation();
        AdaptDeletedUiNodes(workshop.interfaceView);
        var hud=workshop.Hud;
        if(hud){hud.SetGoldCounterEnabled(workshop.gold);EditorUtility.SetDirty(hud);PrefabUtility.RecordPrefabInstancePropertyModifications(hud);}
        var gold=workshop.gold;Transform parent=gold?gold.transform.parent:null;
        int sibling=gold?gold.transform.GetSiblingIndex():0;
        Vector2 position=gold?((RectTransform)gold.transform).anchoredPosition:Vector2.zero;
        if(gold)SaveGold(gold);
        var previewCanvas=workshop.interfaceView.GetComponent<Canvas>();
        int previewOrder=previewCanvas.sortingOrder;
        var sourceCanvas=PrefabUtility.GetCorrespondingObjectFromSource(previewCanvas);
        previewCanvas.sortingOrder=workshop.gameCanvasSortingOrder;
        try
        {
            if(gold)gold.transform.SetParent(workshop.transform,false);
            RecordHierarchy(workshop.interfaceView.gameObject);
            PrefabUtility.ApplyPrefabInstance(PrefabUtility.GetNearestPrefabInstanceRoot(workshop.interfaceView.gameObject),InteractionMode.AutomatedAction);
            RecordHierarchy(workshop.settings.gameObject);
            PrefabUtility.ApplyPrefabInstance(PrefabUtility.GetNearestPrefabInstanceRoot(workshop.settings.gameObject),InteractionMode.AutomatedAction);
        }
        finally
        {
            previewCanvas.sortingOrder=previewOrder;
            if(gold){gold.transform.SetParent(parent,false);((RectTransform)gold.transform).anchoredPosition=position;gold.transform.SetSiblingIndex(sibling);}
        }
        SaveRelicChest(workshop);
        SaveGachaWeaponPopup(workshop);
        workshop.Refresh();EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
        EditorSceneManager.SaveScene(workshop.gameObject.scene);AssetDatabase.SaveAssets();
        Debug.Log("全 UI 布局、美术引用、动画参数已保存到正式资源。");
    }
    public static void SaveRelicChest(CasinoUiWorkshop workshop)
    {
        if(workshop.relicChest)
        {
            var chest=workshop.relicChest;
            var chestRoot=PrefabUtility.GetNearestPrefabInstanceRoot(chest.gameObject);
            if(!chestRoot||PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(chest.gameObject)!="Assets/Resources/CasinoRelicChest.prefab")
                throw new InvalidOperationException("Relic chest preview is not a shared prefab instance.");
            var chestCanvas=chest.GetComponentInChildren<Canvas>(true);
            bool wasActive=chest.gameObject.activeSelf;
            int chestPreviewOrder=chestCanvas.sortingOrder;
            chest.PreviewClosed();
            chest.gameObject.SetActive(true);
            var chestSourceCanvas=PrefabUtility.GetCorrespondingObjectFromSource(chestCanvas);
            if(chestSourceCanvas)chestCanvas.sortingOrder=chestSourceCanvas.sortingOrder;
            try
            {
                RecordHierarchy(chest.gameObject);
                PrefabUtility.ApplyPrefabInstance(chestRoot,InteractionMode.AutomatedAction);
            }
            finally
            {
                chestCanvas.sortingOrder=chestPreviewOrder;
                chest.gameObject.SetActive(wasActive);
            }
        }
    }

    static T MapChild<T>(T value,Transform original,Transform clone) where T:Component
    {
        if(!value)return null;
        var names=new System.Collections.Generic.List<string>();var t=value.transform;
        while(t!=original&&t){names.Add(t.name);t=t.parent;}
        names.Reverse();var target=names.Count==0?clone:clone.Find(string.Join("/",names.ToArray()));
        return target?target.GetComponent<T>():null;
    }
    static void PrepareInterface(GameObject prefab)
    {
        var root=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
        try
        {
            var canvas=root.GetComponent<CasinoChoiceCanvas>();
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            typeof(CasinoChoiceCanvas).GetMethod("PrepareBarPanel",flags).Invoke(canvas,null);
            if(!canvas.Panels.Any(p=>p.key=="Magician"))
            {
                var source=canvas.Panels.First(p=>p.key=="Shop");
                var clone=UnityEngine.Object.Instantiate(source.root,source.root.transform.parent,false);clone.name="Magician";
                var added=new CasinoChoiceCanvas.Panel {
                    key="Magician",root=clone,
                    title=MapChild(source.title,source.root.transform,clone.transform),
                    descriptions=source.descriptions.Select(x=>MapChild(x,source.root.transform,clone.transform)).ToArray(),
                    buttons=source.buttons.Select(x=>MapChild(x,source.root.transform,clone.transform)).ToArray(),
                    buttonLabels=source.buttonLabels.Select(x=>MapChild(x,source.root.transform,clone.transform)).ToArray(),
                    closeButton=MapChild(source.closeButton,source.root.transform,clone.transform)
                };
                typeof(CasinoChoiceCanvas).GetField("panels",flags).SetValue(canvas,canvas.Panels.Concat(new[]{added}).ToArray());
            }
            foreach(var panel in canvas.Panels)
            {
                if(!panel.root)continue;
                if(!panel.root.GetComponent<CanvasGroup>())panel.root.AddComponent<CanvasGroup>();
                if(!panel.root.GetComponent<CasinoUiPanelMotion>())panel.root.AddComponent<CasinoUiPanelMotion>();
            }
            var hud=root.GetComponentInChildren<CasinoCombatHud>(true);
            var serialized=new SerializedObject(hud);
            serialized.FindProperty("goldCounter").objectReferenceValue=null;
            serialized.FindProperty("goldCounterPrefab").objectReferenceValue=AssetDatabase.LoadAssetAtPath<CasinoGoldCounter>(GoldPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,AssetDatabase.GetAssetPath(prefab));
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    static bool EnsureRelicChest(CasinoUiWorkshop workshop)
    {
        if (!workshop.relicChest)
            workshop.relicChest=workshop.GetComponentInChildren<CasinoRelicChest>(true);
        if (!workshop.relicChest)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/CasinoRelicChest.prefab");
            if (!source) throw new Exception("Relic chest prefab is missing.");
            workshop.relicChest=((GameObject)PrefabUtility.InstantiatePrefab(source,workshop.transform)).GetComponent<CasinoRelicChest>();
            workshop.relicChest.name="Relic Chest UI and Art - Shared Prefab";
            workshop.relicChest.GetComponentInChildren<Canvas>(true).sortingOrder=10002;
            EditorUtility.SetDirty(workshop);
            return true;
        }
        workshop.relicChest.GetComponentInChildren<Canvas>(true).sortingOrder=10002;
        return false;
    }

    public static void SaveGachaWeaponPopup(CasinoUiWorkshop workshop)
    {
        if(!workshop.gachaWeaponPopup)return;
        var popup=workshop.gachaWeaponPopup;
        var root=PrefabUtility.GetNearestPrefabInstanceRoot(popup.gameObject);
        if(!root||PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(popup.gameObject)!="Assets/Resources/CasinoGachaWeaponNamePopup.prefab")
            throw new InvalidOperationException("扭蛋武器提示不是共用预制体实例。");
        var canvas=popup.GetComponent<Canvas>();
        int previewOrder=canvas.sortingOrder;
        bool previewActive=popup.gameObject.activeSelf;
        canvas.sortingOrder=35;
        popup.gameObject.SetActive(false);
        try
        {
            RecordHierarchy(root);
            PrefabUtility.ApplyPrefabInstance(root,InteractionMode.AutomatedAction);
        }
        finally{canvas.sortingOrder=previewOrder;popup.gameObject.SetActive(previewActive);}
    }
    static bool EnsureGachaWeaponPopup(CasinoUiWorkshop workshop)
    {
        if(!workshop.gachaWeaponPopup)
            workshop.gachaWeaponPopup=workshop.GetComponentInChildren<CasinoGachaWeaponNamePopup>(true);
        bool added=false;
        if(!workshop.gachaWeaponPopup)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/CasinoGachaWeaponNamePopup.prefab");
            if(!source)throw new Exception("扭蛋武器名称预制体缺失。");
            workshop.gachaWeaponPopup=((GameObject)PrefabUtility.InstantiatePrefab(source,workshop.transform)).GetComponent<CasinoGachaWeaponNamePopup>();
            added=true;EditorUtility.SetDirty(workshop);
        }
        workshop.gachaWeaponPopup.GetComponent<Canvas>().sortingOrder=10003;
        return added;
    }
    static void EnsureBackground(CasinoUiWorkshop workshop)
    {
        var existing=workshop.transform.Find("仅预览 · 隔离其他场景 UI");
        if(!existing)
        {
            var root=new GameObject("仅预览 · 隔离其他场景 UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            root.transform.SetParent(workshop.transform,false);
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=9999;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1100,680);scaler.matchWidthOrHeight=.5f;
            var image=new GameObject("Preview Backdrop",typeof(RectTransform),typeof(Image));image.transform.SetParent(root.transform,false);
            var rect=image.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            image.GetComponent<Image>().color=new Color(.035f,.02f,.06f,1);image.GetComponent<Image>().raycastTarget=false;
        }
        if(workshop.damageRoot)workshop.damageRoot.GetComponentInParent<Canvas>().sortingOrder=10001;
    }
    static Text MakeDamage(string name,string value,Transform parent,float x)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(Text));obj.transform.SetParent(parent,false);
        var text=obj.GetComponent<Text>();text.font=Resources.Load<Font>(CasinoText.DefaultFont);text.fontSize=25;
        text.text=value;text.color=Color.white;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
        text.rectTransform.sizeDelta=new Vector2(240,100);text.rectTransform.anchoredPosition=new Vector2(x,0);return text;
    }
    public static string Install()
    {
        if(Application.isPlaying)throw new InvalidOperationException("请先退出 Play");
        var art=Resources.Load<CasinoArt>(CasinoArt.ResourceName);
        if(!art||!art.interfacePrefab||!art.interfaceSettings)throw new Exception("正式 UI 资源未配置");
        PrepareInterface(art.interfacePrefab.gameObject);
        if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)&&AssetDatabase.LoadAssetAtPath<SceneAsset>(OldScenePath))
        {
            string error=AssetDatabase.MoveAsset(OldScenePath,ScenePath);
            if(!string.IsNullOrEmpty(error))throw new Exception(error);
        }
        var scene=SceneManager.GetSceneByPath(ScenePath);
        if(!scene.isLoaded)scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var existing=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CasinoUiWorkshop>(true)).FirstOrDefault();
        if(existing){bool added=EnsureRelicChest(existing);added=EnsureGachaWeaponPopup(existing)||added;EnsureBackground(existing);existing.Refresh();if(added){EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}return ScenePath;}
        var roots=scene.GetRootGameObjects();
        var gold=roots.SelectMany(r=>r.GetComponentsInChildren<CasinoGoldCounter>(true)).FirstOrDefault();
        Vector2 goldPosition=gold?((RectTransform)gold.transform).anchoredPosition:new Vector2(24,-74);
        Vector2 goldSize=gold?((RectTransform)gold.transform).sizeDelta:new Vector2(210,46);
        if(gold)gold.transform.SetParent(null,false);
        foreach(var r in roots)if(r&&r.GetComponent<Canvas>())UnityEngine.Object.DestroyImmediate(r);
        var controller=new GameObject("UI 调试台",typeof(CasinoUiWorkshop));var workshop=controller.GetComponent<CasinoUiWorkshop>();
        workshop.interfaceView=((GameObject)PrefabUtility.InstantiatePrefab(art.interfacePrefab.gameObject,controller.transform)).GetComponent<CasinoChoiceCanvas>();
        workshop.settings=((GameObject)PrefabUtility.InstantiatePrefab(art.interfaceSettings.gameObject,controller.transform)).GetComponent<CasinoUiSettings>();
        var hud=workshop.Hud;
        if(!gold)gold=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GoldPath),hud.transform)).GetComponent<CasinoGoldCounter>();
        else gold.transform.SetParent(hud.transform,false);
        ((RectTransform)gold.transform).anchoredPosition=goldPosition;((RectTransform)gold.transform).sizeDelta=goldSize;workshop.gold=gold;EnsureRelicChest(workshop);EnsureGachaWeaponPopup(workshop);
        var helper=new GameObject("仅预览 · 不保存到正式资源",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        helper.transform.SetParent(controller.transform,false);
        helper.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;helper.GetComponent<Canvas>().sortingOrder=100;
        var scaler=helper.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1100,680);scaler.matchWidthOrHeight=.5f;
        var damage=new GameObject("伤害跳字预览",typeof(RectTransform));damage.transform.SetParent(helper.transform,false);
        workshop.damageRoot=damage.GetComponent<RectTransform>();workshop.damageRoot.sizeDelta=new Vector2(800,200);
        workshop.normalDamage=MakeDamage("普通伤害","25",damage.transform,-140);
        workshop.criticalDamage=MakeDamage("暴击伤害","120!!",damage.transform,0);
        workshop.lowPowerDamage=MakeDamage("低能量伤害","8",damage.transform,140);
        EnsureBackground(workshop);workshop.Refresh();EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
        Selection.activeGameObject=controller;return ScenePath;
    }
    [MenuItem("Tools/NinelifeCat/场景/UI 与金币工作台")]
    public static void Open()
    {
        var path=Install();var scene=SceneManager.GetSceneByPath(path);SceneManager.SetActiveScene(scene);
        var workshop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CasinoUiWorkshop>(true)).First();
        if(SceneView.lastActiveSceneView)
        {
            Selection.activeGameObject=workshop.interfaceView.gameObject;
            SceneView.lastActiveSceneView.in2DMode=true;SceneView.lastActiveSceneView.FrameSelected();
        }
        Selection.activeGameObject=workshop.gameObject;EditorGUIUtility.PingObject(workshop);
        CasinoUiWorkshopWindow.ShowWindow();
    }
}

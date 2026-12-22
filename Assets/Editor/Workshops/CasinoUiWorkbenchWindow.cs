using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class CasinoUiWorkbench
{
    public static readonly string[] Names={"战斗 HUD","主菜单","初始武器","章节地图","小酒吧商店","魔法师","随机事件","战利品选择","替换武器","通关结算","失败结算","永久成长","图鉴","训练场","开发者菜单","悬浮说明","通关横幅","低能量提示","伤害跳字","遗物宝箱","老虎机","扭蛋武器提示"};
    public static string Name(CasinoUiWorkshop.View view)=>Names[(int)view];
    public static string Group(CasinoUiWorkshop.View view)
    {
        int i=(int)view;
        return i==(int)CasinoUiWorkshop.View.RelicChest?Group(CasinoUiWorkshop.View.HUD):i==0||i>=16?"战斗与反馈":i==3?"地图":i>=4&&i<=9?"房间与奖励":"菜单与成长";
    }
    public static GameObject Root(CasinoUiWorkshop w)
    {
        if(w.view==CasinoUiWorkshop.View.RelicChest&&w.relicChest)return w.CurrentPanel;
        if(w.view==CasinoUiWorkshop.View.RoomClear)return w.Banner?w.Banner.gameObject:null;
        if(w.view==CasinoUiWorkshop.View.LowPower)return w.Warning?w.Warning.gameObject:null;
        if(w.view==CasinoUiWorkshop.View.DamageNumbers)return w.damageRoot?w.damageRoot.gameObject:null;
        if(w.view==CasinoUiWorkshop.View.Tooltip&&w.Hud)
        {var tooltip=new SerializedObject(w.Hud).FindProperty("tooltip").objectReferenceValue as RectTransform;return tooltip?tooltip.gameObject:null;}
        return w.CurrentPanel;
    }
    public static void Show(CasinoUiWorkshop w,CasinoUiWorkshop.View view)
    {
        Undo.RecordObject(w,"切换 UI 工作页");w.view=view;w.Refresh();
        EditorUtility.SetDirty(w);Focus(Root(w));
    }
    public static void Focus(Object target)
    {
        if(!target)return;
        Selection.activeObject=target;EditorGUIUtility.PingObject(target);
        if(SceneView.lastActiveSceneView){SceneView.lastActiveSceneView.in2DMode=true;SceneView.lastActiveSceneView.FrameSelected();}
    }
    public static string Path(Transform t,Transform root)
    {
        if(t==root)return "页面根节点";
        var names=new List<string>();while(t&&t!=root){names.Add(t.name);t=t.parent;}names.Reverse();return string.Join("/",names);
    }
    public static List<string> Validate(CasinoUiWorkshop w)
    {
        var result=new List<string>();
        if(!w||!w.interfaceView||!w.settings){result.Add("缺少正式界面或全局设置引用。");return result;}
        var keys=new HashSet<string>();
        foreach(var p in w.interfaceView.Panels)
        {
            if(!keys.Add(p.key))result.Add("页面 key 重复："+p.key);
            // 删除的布局节点允许留空；保存时清理说明引用并保留按钮槽位索引。
            if(p.buttons==null||p.buttonLabels==null||p.descriptions==null)result.Add(p.key+"：页面数组未初始化。");
        }
        foreach(CasinoUiWorkshop.View view in Enum.GetValues(typeof(CasinoUiWorkshop.View)))
            if((int)view>0&&(int)view<16&&view!=CasinoUiWorkshop.View.Tooltip&&!keys.Contains(view.ToString()))result.Add(Name(view)+"：缺少页面绑定。");
        foreach(var t in w.interfaceView.GetComponentsInChildren<Transform>(true))
        {
            if(t.GetComponents<Component>().Any(c=>!c)){result.Add(Path(t,w.interfaceView.transform)+"：存在丢失脚本。");continue;}

        }
        return result;
    }
}

public sealed class CasinoUiWorkbenchWindow : EditorWindow
{
    Vector2 pagesScroll,navigationScroll,propertiesScroll;
    string search="",elementSearch="";int tab;Object editing;
    List<string> validation;
    float controlWidth;
    [MenuItem("Tools/NinelifeCat/工作台/页面改造")]
    public static void OpenWindow()
    {
        var window=GetWindow<CasinoUiWorkbenchWindow>("UI 页面工作台");
        window.minSize=new Vector2(720,520);window.Show();
    }
    void OnEnable(){minSize=new Vector2(720,520);Selection.selectionChanged+=Repaint;}
    void OnDisable(){Selection.selectionChanged-=Repaint;}
    CasinoUiWorkshop Find()=>Object.FindFirstObjectByType<CasinoUiWorkshop>(FindObjectsInactive.Include);
    void Edit(Object value){if(!value)return;editing=value;propertiesScroll=Vector2.zero;Selection.activeObject=value;EditorGUIUtility.PingObject(value);}
    bool ActionButton(string label)=>NineStudio.Action(label,GUILayout.Width(Mathf.Max(100,controlWidth)),GUILayout.MinHeight(25));
    void Link(string label,Object value){using(new EditorGUI.DisabledScope(!value))if(ActionButton(label))Edit(value);}

    public static void LayoutPanes(float width,float height,out Rect pages,out Rect header,out Rect navigation,out Rect properties)
    {
        float left=width<1000?154:174,x=left+6,w=Mathf.Max(300,width-x-6),top=61,bodyTop=top+104;
        pages=new Rect(4,top,left-4,Mathf.Max(100,height-top-4));
        header=new Rect(x,top,w,100);
        float h=Mathf.Max(160,height-bodyTop-6);
        if(width>=1100)
        {
            float nav=Mathf.Clamp(w*.35f,275,360);
            navigation=new Rect(x,bodyTop,nav,h);
            properties=new Rect(x+nav+6,bodyTop,w-nav-6,h);
        }
        else
        {
            float nav=Mathf.Clamp(h*.36f,140,220);
            navigation=new Rect(x,bodyTop,w,nav);
            properties=new Rect(x,bodyTop+nav+6,w,Mathf.Max(100,h-nav-6));
        }
    }
    void OnGUI()
    {
        NineStudio.Head(4);
        var w=Find();
        if(!w){EditorGUILayout.HelpBox("先打开 UI 调试场景。",MessageType.Info);if(GUILayout.Button("打开 UI 调试场景"))CasinoUiWorkshopEditor.Open();return;}
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.FlexibleSpace();
        if(GUILayout.Button("检查绑定",EditorStyles.toolbarButton))validation=CasinoUiWorkbench.Validate(w);
        using(new EditorGUI.DisabledScope(Application.isPlaying))
            if(NineStudio.PublishToolbar("保存全部改造"))
            {validation=CasinoUiWorkbench.Validate(w);if(validation.Count==0){CasinoUiWorkshopEditor.SaveAll(w);ShowNotification(new GUIContent("已同步正式游戏"));}}
        if(w.view==CasinoUiWorkshop.View.RelicChest)
            using(new EditorGUI.DisabledScope(Application.isPlaying))
                if(NineStudio.PublishToolbar("保存遗物宝箱"))
                {CasinoUiWorkshopEditor.SaveRelicChest(w);w.Refresh();UnityEditor.SceneManagement.EditorSceneManager.SaveScene(w.gameObject.scene);}
        EditorGUILayout.EndHorizontal();
        LayoutPanes(position.width,position.height,out var pages,out var header,out var navigation,out var properties);
        GUILayout.BeginArea(pages,EditorStyles.helpBox);controlWidth=pages.width-16;DrawPages(w);GUILayout.EndArea();
        GUILayout.BeginArea(header);controlWidth=header.width-12;
        EditorGUILayout.LabelField(CasinoUiWorkbench.Name(w.view),EditorStyles.largeLabel);
        EditorGUILayout.BeginHorizontal();
        float button=(header.width-16)/4;
        if(GUILayout.Button("定位页面",GUILayout.Width(button)))CasinoUiWorkbench.Focus(CasinoUiWorkbench.Root(w));
        if(GUILayout.Button("刷新示例",GUILayout.Width(button)))w.Refresh();
        if(GUILayout.Button("播放动画",GUILayout.Width(button)))w.PlayAnimation();
        if(GUILayout.Button("停止动画",GUILayout.Width(button))){w.StopAnimation();w.Refresh();}
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox(w.view==CasinoUiWorkshop.View.Route?"外框用布局字段调整；节点排版、图标、间距在地图配置中调整。":"先选组件，再在独立属性区修改。布局、美术和动画参数分别显示，列表不会挤占属性区。",MessageType.None);
        GUILayout.EndArea();
        GUILayout.BeginArea(navigation,EditorStyles.helpBox);controlWidth=navigation.width-24;
        tab=GUILayout.Toolbar(tab,new[]{"组件","基础","美术","动画","状态"});
        navigationScroll=EditorGUILayout.BeginScrollView(navigationScroll,GUIStyle.none,GUI.skin.verticalScrollbar);
        GUILayout.BeginVertical(GUILayout.Width(controlWidth));
        if(tab==0)Tree(w);else if(tab==1)Basic(w);else if(tab==2)Art(w);else if(tab==3)Animation(w);else State(w);
        if(validation!=null)
        {
            if(validation.Count==0)EditorGUILayout.HelpBox("引用检查通过。",MessageType.Info);
            else foreach(var issue in validation)EditorGUILayout.HelpBox(issue,MessageType.Error);
        }
        GUILayout.EndVertical();EditorGUILayout.EndScrollView();GUILayout.EndArea();
        var selected=Selection.activeGameObject;
        if(selected&&w.interfaceView&&(selected.transform.IsChildOf(w.interfaceView.transform)||(w.relicChest&&selected.transform.IsChildOf(w.relicChest.transform))||(w.gachaWeaponPopup&&selected.transform.IsChildOf(w.gachaWeaponPopup.transform))||selected==w.settings.gameObject)&&Selection.activeObject is GameObject&&editing!=selected)editing=selected;
        if(!editing)editing=CasinoUiWorkbench.Root(w);
        GUILayout.BeginArea(properties,EditorStyles.helpBox);controlWidth=properties.width-26;
        DrawProperties();GUILayout.EndArea();
    }
    void DrawPages(CasinoUiWorkshop w)
    {
        search=EditorGUILayout.TextField(search,EditorStyles.toolbarSearchField);
        pagesScroll=EditorGUILayout.BeginScrollView(pagesScroll,GUIStyle.none,GUI.skin.verticalScrollbar);
        foreach(var group in new[]{"战斗与反馈","地图","房间与奖励","菜单与成长"})
        {
            EditorGUILayout.LabelField(group,EditorStyles.boldLabel,GUILayout.Width(controlWidth-10));
            foreach(CasinoUiWorkshop.View view in Enum.GetValues(typeof(CasinoUiWorkshop.View)))
            {
                string name=CasinoUiWorkbench.Name(view);
                if(CasinoUiWorkbench.Group(view)!=group||(!string.IsNullOrEmpty(search)&&!name.Contains(search)&&!view.ToString().ToLowerInvariant().Contains(search.ToLowerInvariant())))continue;
                var color=GUI.backgroundColor;if(w.view==view)GUI.backgroundColor=new Color(.5f,.85f,.7f);
                if(GUILayout.Button(name,GUILayout.Width(controlWidth-12),GUILayout.Height(27))){CasinoUiWorkbench.Show(w,view);Edit(CasinoUiWorkbench.Root(w));validation=null;}
                GUI.backgroundColor=color;
            }
        }
        EditorGUILayout.EndScrollView();
    }
    void Tree(CasinoUiWorkshop w)
    {
        var root=CasinoUiWorkbench.Root(w);if(!root)return;
        elementSearch=EditorGUILayout.TextField(elementSearch,EditorStyles.toolbarSearchField);
        var roles=CasinoUiWorkbenchLabels.Roles(w);
        var style=new GUIStyle(EditorStyles.miniButtonLeft){alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip};
        foreach(var t in root.GetComponentsInChildren<RectTransform>(true))
        {
            string path=CasinoUiWorkbenchLabels.Path(t,root.transform,roles);
            string actualPath=CasinoUiWorkbench.Path(t,root.transform);
            if(!string.IsNullOrEmpty(elementSearch)&&path.IndexOf(elementSearch,StringComparison.OrdinalIgnoreCase)<0)continue;
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button(new GUIContent(path,"当前用途："+path+"\n原始对象路径："+actualPath),style,GUILayout.Width(controlWidth-48),GUILayout.Height(23)))Edit(t.gameObject);
            if(GUILayout.Button("定位",EditorStyles.miniButtonRight,GUILayout.Width(42),GUILayout.Height(23)))CasinoUiWorkbench.Focus(t.gameObject);
            EditorGUILayout.EndHorizontal();
        }
    }
    void DrawProperties()
    {
        if(!editing){EditorGUILayout.HelpBox("选择一个组件开始修改。",MessageType.Info);return;}
        var workshop=Find();
        var root=workshop?CasinoUiWorkbench.Root(workshop):null;
        var node=editing is GameObject item?item.transform:editing is Component part?part.transform:null;
        string caption=root&&node&&node.IsChildOf(root.transform)?CasinoUiWorkbenchLabels.Path(node,root.transform,CasinoUiWorkbenchLabels.Roles(workshop)):editing.name;
        EditorGUILayout.LabelField(new GUIContent("正在编辑："+caption,editing.name),EditorStyles.boldLabel,GUILayout.Width(controlWidth));
        GameObject go=editing as GameObject;
        if(!go&&editing is Component component)go=component.gameObject;
        if(go)
        {
            EditorGUILayout.BeginHorizontal();float width=(controlWidth-12)/4;
            using(new EditorGUI.DisabledScope(!go.GetComponent<RectTransform>()))if(GUILayout.Button("布局",GUILayout.Width(width)))Edit(go.GetComponent<RectTransform>());
            using(new EditorGUI.DisabledScope(!go.GetComponent<Image>()))if(GUILayout.Button("图片",GUILayout.Width(width)))Edit(go.GetComponent<Image>());
            using(new EditorGUI.DisabledScope(!go.GetComponent<Text>()))if(GUILayout.Button("文字",GUILayout.Width(width)))Edit(go.GetComponent<Text>());
            using(new EditorGUI.DisabledScope(!go.GetComponent<Button>()))if(GUILayout.Button("按钮",GUILayout.Width(width)))Edit(go.GetComponent<Button>());
            EditorGUILayout.EndHorizontal();
        }
        if(go&&workshop&&((workshop.interfaceView&&go!=workshop.interfaceView.gameObject&&go.transform.IsChildOf(workshop.interfaceView.transform))||(workshop.gachaWeaponPopup&&go!=workshop.gachaWeaponPopup.gameObject&&go.transform.IsChildOf(workshop.gachaWeaponPopup.transform))))
        {
            if(GUILayout.Button("删除选中节点",GUILayout.Width(controlWidth)))
            {
                var parent=go.transform.parent;
                Undo.DestroyObjectImmediate(go);
                editing=parent?parent.gameObject:workshop.interfaceView.gameObject;
                workshop.Refresh();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(workshop.gameObject.scene);
                return;
            }
        }
        if(GUILayout.Button("在 Unity Inspector 中打开",GUILayout.Width(controlWidth)))CasinoUiWorkbench.Focus(editing);
        propertiesScroll=EditorGUILayout.BeginScrollView(propertiesScroll,GUIStyle.none,GUI.skin.verticalScrollbar);
        GUILayout.BeginVertical(GUILayout.Width(controlWidth));
        Object target=editing is GameObject obj?(Object)obj.transform:editing;
        float oldLabel=EditorGUIUtility.labelWidth;bool oldWide=EditorGUIUtility.wideMode;int oldIndent=EditorGUI.indentLevel;
        try
        {
            EditorGUIUtility.labelWidth=Mathf.Clamp(controlWidth*.34f,95,145);
            EditorGUIUtility.wideMode=false;EditorGUI.indentLevel=0;
            if(target is RectTransform rect)RectProperties(rect);
            else SerializedProperties(target);
        }
        finally{EditorGUIUtility.labelWidth=oldLabel;EditorGUIUtility.wideMode=oldWide;EditorGUI.indentLevel=oldIndent;}
        GUILayout.EndVertical();EditorGUILayout.EndScrollView();
    }
    Vector2 Pair(string title,Vector2 v)
    {
        EditorGUILayout.LabelField(title,EditorStyles.boldLabel);
        v.x=EditorGUILayout.FloatField("X",v.x);v.y=EditorGUILayout.FloatField("Y",v.y);return v;
    }
    Vector3 Triple(string title,Vector3 v)
    {
        EditorGUILayout.LabelField(title,EditorStyles.boldLabel);
        v.x=EditorGUILayout.FloatField("X",v.x);v.y=EditorGUILayout.FloatField("Y",v.y);v.z=EditorGUILayout.FloatField("Z",v.z);return v;
    }
    void RectProperties(RectTransform rect)
    {
        EditorGUI.BeginChangeCheck();
        var position=Triple("位置 · Anchored Position",rect.anchoredPosition3D);
        var size=Pair("尺寸 · Size Delta",rect.sizeDelta);
        var min=Pair("锚点 Min",rect.anchorMin);var max=Pair("锚点 Max",rect.anchorMax);
        var pivot=Pair("轴心 · Pivot",rect.pivot);
        var rotation=Triple("旋转 · Rotation",rect.localEulerAngles);
        var scale=Triple("缩放 · Scale",rect.localScale);
        int sibling=rect.parent?EditorGUILayout.IntSlider(new GUIContent("同级顺序","数值越大，在同一画布中绘制得越靠前。"),rect.GetSiblingIndex(),0,rect.parent.childCount-1):0;
        if(EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(rect,"调整 UI 布局");
            rect.anchorMin=min;rect.anchorMax=max;rect.pivot=pivot;rect.sizeDelta=size;rect.anchoredPosition3D=position;
            rect.localEulerAngles=rotation;rect.localScale=scale;
            if(rect.parent)rect.SetSiblingIndex(sibling);
            EditorUtility.SetDirty(rect);if(PrefabUtility.IsPartOfPrefabInstance(rect))PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
            SceneView.RepaintAll();
        }
    }
    static void DrawField(Type owner,SerializedProperty property)
    {
        var label=CasinoUiWorkbenchLabels.Field(owner,property);
        bool disabled=property.propertyPath=="m_Script"||CasinoUiWorkbenchLabels.Legacy(owner,property.name);
        using(new EditorGUI.DisabledScope(disabled))
        {
            if(property.propertyType!=SerializedPropertyType.Generic||!property.hasVisibleChildren)
            {EditorGUILayout.PropertyField(property,label,false);return;}
            property.isExpanded=EditorGUILayout.Foldout(property.isExpanded,label,true);
            if(!property.isExpanded)return;
            EditorGUI.indentLevel++;
            try
            {
                if(property.isArray)
                {
                    property.arraySize=Mathf.Max(0,EditorGUILayout.IntField("数量",property.arraySize));
                    for(int i=0;i<property.arraySize;i++)DrawField(owner,property.GetArrayElementAtIndex(i));
                }
                else
                {
                    var child=property.Copy();var end=property.GetEndProperty();bool enter=true;
                    while(child.NextVisible(enter)&&!SerializedProperty.EqualContents(child,end))
                    {enter=false;DrawField(owner,child);}
                }
            }
            finally{EditorGUI.indentLevel--;}
        }
    }

    void SerializedProperties(Object target)
    {
        if(!target)return;
        var so=new SerializedObject(target);so.Update();var property=so.GetIterator();
        EditorGUI.BeginChangeCheck();
        bool enter=true;
        while(property.NextVisible(enter))
        {
            enter=false;
            DrawField(target.GetType(),property);
        }
        if(EditorGUI.EndChangeCheck())
        {so.ApplyModifiedProperties();EditorUtility.SetDirty(target);SceneView.RepaintAll();}
    }
    void Basic(CasinoUiWorkshop w)
    {
        EditorGUILayout.LabelField("正式游戏画布",EditorStyles.boldLabel);
        var so=new SerializedObject(w);so.Update();
        var order=so.FindProperty("gameCanvasSortingOrder");
        EditorGUILayout.PropertyField(order,new GUIContent("图层顺序 · Sorting Order","保存全部改造后写入正式界面预制体；工作台预览始终置顶。"));
        if(so.ApplyModifiedProperties())EditorUtility.SetDirty(w);
        Link("画布 · 渲染模式与排序层",w.interfaceView.GetComponent<Canvas>());
        Link("画布缩放 / 参考分辨率",w.interfaceView.GetComponent<CanvasScaler>());
        Link("UI 射线检测",w.interfaceView.GetComponent<GraphicRaycaster>());
        Link("当前页面 · 同级顺序与布局",CasinoUiWorkbench.Root(w));
    }
    void Art(CasinoUiWorkshop w)
    {
        if(w.view==CasinoUiWorkshop.View.GachaWeapon&&w.gachaWeaponPopup){Link("武器名称文字",w.gachaWeaponPopup.WeaponName);Link("提示背景与位置",w.gachaWeaponPopup.transform.Find("Weapon Name Panel"));Link("提示画布层级",w.gachaWeaponPopup.GetComponent<Canvas>());}
        if(w.view==CasinoUiWorkshop.View.RelicChest){Link("遗物宝箱 / 图标 / 交互",w.relicChest);if(w.relicChest){Link("遗物图标",w.relicChest.iconImage);Link("悬浮说明",w.relicChest.tooltipRoot);}}
        if(w.view==CasinoUiWorkshop.View.ReelResult&&w.ReelResult){Link("老虎机结算提示 · 文字与位置",w.ReelResult.Message);Link("提示整体布局",w.ReelResult.GetComponent<RectTransform>());}
        Link("页面 / 背景与按钮",CasinoUiWorkbench.Root(w));
        if(w.view==CasinoUiWorkshop.View.Route)Link("地图图标 / 间距 / 尺寸 / 颜色",w.interfaceView.GetComponentInChildren<CasinoRouteMap>(true));
        Link("战斗 HUD · 图标库与颜色",w.Hud);Link("金币 · 字体 / 图片 / 颜色",w.gold);
        Link("全局字体与跳字样式",w.settings);Link("画布缩放与参考分辨率",w.interfaceView.GetComponent<CanvasScaler>());
    }
    void Animation(CasinoUiWorkshop w)
    {
        if(w.view==CasinoUiWorkshop.View.ReelResult)Link("老虎机结算 · 呼吸 / 摇曳 / 缩小",w.ReelResult);
        if(w.view==CasinoUiWorkshop.View.RelicChest)Link("宝箱开合 / 卡片弹出",w.relicChest);
        Link("页面入场 · 位移 / 缩放 / 时长",CasinoUiWorkbench.Root(w)?CasinoUiWorkbench.Root(w).GetComponent<CasinoUiPanelMotion>():null);
        Link("金币 Q 弹",w.gold);Link("通关横幅",w.Banner);Link("低能量闪烁",w.Warning);Link("老虎机时长 / 跳字轨迹",w.settings);
    }
    void State(CasinoUiWorkshop w)
    {
        var so=new SerializedObject(w);so.Update();EditorGUI.BeginChangeCheck();
        float label=EditorGUIUtility.labelWidth;bool wide=EditorGUIUtility.wideMode;
        EditorGUIUtility.labelWidth=110;EditorGUIUtility.wideMode=false;
        foreach(string name in new[]{"showHudBehindPanels","healthFraction","maximumHealth","previewGold","previewStatusCount","weaponEnergy","selectedWeapon","mapSeed","previewRouteTier","previewRelic","previewRelicTooltip"})DrawField(typeof(CasinoUiWorkshop),so.FindProperty(name));
        EditorGUIUtility.labelWidth=label;EditorGUIUtility.wideMode=wide;
        if(EditorGUI.EndChangeCheck()){so.ApplyModifiedProperties();w.Refresh();}
        if(ActionButton("满血 HUD")){w.healthFraction=1;w.previewStatusCount=0;w.Refresh();}
        if(ActionButton("低血量 / 满状态栏")){w.healthFraction=.15f;w.previewStatusCount=16;w.Refresh();}
        if(ActionButton("换地图示例")){w.mapSeed++;w.Refresh();}
    }
}

using UnityEditor;
using UnityEngine;
using NinelifeCat.EditorTools;

internal static class NineStudio
{
    const string Key="NinelifeCat.Studio.";
    public static bool Styled=EditorPrefs.GetBool(Key+"Styled",true);
    public static bool Tips=EditorPrefs.GetBool(Key+"Tips",false);
    public static bool Shortcut=EditorPrefs.GetBool(Key+"Shortcut",true);
    public static void Save(){
        EditorPrefs.SetBool(Key+"Styled",Styled);
        EditorPrefs.SetBool(Key+"Tips",Tips);
        EditorPrefs.SetBool(Key+"Shortcut",Shortcut);
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }
    static readonly string[] Names={"房间制作","走廊制作","破碎物件","UI 调试","页面改造","场景改造","美术资源","角色工作台","武器工作台","墙体工作台","动画工作台","门工作台"};
    static readonly System.Action[] Panels={
        ()=>CasinoRoomWorkshopWindow.ShowPanel(),
        ()=>CasinoCorridorWorkshopWindow.ShowPanel(),
        ()=>NineBreakPanel.ShowPanel(),
        ()=>NineUiPanel.ShowPanel(),
        ()=>CasinoUiWorkbenchWindow.OpenWindow(),
        ()=>CasinoSceneWorkbench.OpenWindow(),
        ()=>CasinoArtWindow.Open(),
        ()=>CasinoCharacterWorkbench.OpenWindow(),
        ()=>CasinoWeaponStudio.Open(),
        ()=>CasinoWallWorkshopWindow.Panel(),
        ()=>CasinoAnimationWorkbench.OpenWindow(),
        ()=>CasinoDoorWorkshopWindow.Open()
    };
    static readonly System.Action[] Stages={
        ()=>CasinoRoomWorkshopWindow.Open(),
        ()=>CasinoCorridorWorkshopWindow.Open(),
        ()=>CasinoWallWorkshopWindow.Open(),
        ()=>CasinoBreakableWorkshopBuilder.Open(),
        ()=>CasinoUiWorkshopEditor.Open(),
        ()=>CasinoCharacterWorkbench.OpenStage(),
        ()=>CasinoWeaponStudio.OpenStage(),
        ()=>CasinoAnimationWorkbench.OpenStage(),
        ()=>CasinoDoorWorkshopWindow.OpenStage()
    };
    static readonly string[] StageNames={@"房间",@"走廊",@"墙体",@"破碎物件",@"UI 与金币",@"角色",@"武器",@"动画",@"门"};
    static readonly string[] ToolNames={@"美术配置",@"扭蛋机运行调参",@"适配当前走廊地板",@"补全扭蛋资源与武器图标",@"补全破碎工作台资源",@"导出缺失的共享 UI 预制体",@"房间工作流自检",@"验证小酒吧与魔法师",@"构建宣传录制程序"};
    static readonly System.Action[] Tools={
        ()=>CasinoArtMenu.Open(),
        ()=>CasinoGachaTuningWindow.Open(),
        ()=>CasinoFloorTileTools.Adapt(),
        ()=>CasinoGachaAssetBuilder.BuildMissing(),
        ()=>CasinoBreakableWorkshopBuilder.BuildMissing(),
        ()=>CasinoArtMenu.ExportSharedUi(),
        ()=>CasinoRoomWorkshopChecks.RequestChecks(),
        ()=>CasinoBarChecks.Run(),
        ()=>CasinoPromoBuild.Build()
    };
    public static void ToolMenu(Rect anchor){
        var menu=new GenericMenu();
        for(int i=0;i<Tools.Length;i++){
            if(i==3||i==6||i==8)menu.AddSeparator("");
            var action=Tools[i];
            var label=new GUIContent(ToolNames[i]);
            if(i>=2 && EditorApplication.isPlayingOrWillChangePlaymode)menu.AddDisabledItem(label);
            else menu.AddItem(label,false,()=>EditorApplication.delayCall+=()=>action());
        }
        menu.DropDown(anchor);
    }
    internal static void OpenStage(int index){
        EditorApplication.delayCall+=()=>{
            if(!EditorApplication.isPlayingOrWillChangePlaymode &&
                UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())Stages[index]();
        };
    }
    public static void AddStages(GenericMenu menu){
        for(int i=0;i<Stages.Length;i++){
            int index=i;
            var label=new GUIContent(StageNames[i]+"工作台");
            if(EditorApplication.isPlayingOrWillChangePlaymode)menu.AddDisabledItem(label);
            else menu.AddItem(label,false,()=>OpenStage(index));
        }
    }
    static readonly System.Type[] Icons={typeof(GameObject),typeof(Grid),typeof(MeshRenderer),typeof(Canvas),typeof(RectTransform),typeof(SceneAsset),typeof(Material),typeof(Animator),typeof(AnimationClip),typeof(BoxCollider),typeof(AnimationClip),typeof(GameObject)};
    static readonly string[] Colors={"69D9B9","80BEFF","FFAA64","F598BF","BEA0FF","F6CF75","6CD5E3","9AD1FF","FFBA79","74D5DF","BDA4FF"};
    static Color Accent(int i){
        ColorUtility.TryParseHtmlString("#"+Colors[i],out var c);
        if(!EditorGUIUtility.isProSkin)c=Color.Lerp(c,Color.black,.49f);
        return NineLifeSettings.Tint(c);
    }
    public static void Open(int i){
        EditorApplication.delayCall+=()=>Panels[i]();
    }
    public static void Menu(Rect r){
        var menu=new GenericMenu();
        int[] order={0,1,9,11,2,5,7,8,3,4,6};
        for(int j=0;j<order.Length;j++){
            int k=order[j];
            int i=k;
            if(j==6||j==8||j==10)menu.AddSeparator("");
            menu.AddItem(new GUIContent(Names[i]),false,()=>Open(k));
        }
        menu.DropDown(r);
    }
    public static void Head(int i,bool inspector=false){
        if(!Styled){GUILayout.Label(Names[i],EditorStyles.boldLabel);return;}
        var r=GUILayoutUtility.GetRect(1,34,GUILayout.ExpandWidth(true));
        var c=Accent(i);
        EditorGUI.DrawRect(r,new Color(c.r,c.g,c.b,.09f));
        EditorGUI.DrawRect(new Rect(r.x,r.y,3,34),c);
        GUI.Label(new Rect(r.x+9,r.y+6,22,22),new GUIContent(EditorGUIUtility.ObjectContent(null,Icons[i]).image));
        var style=new GUIStyle(EditorStyles.boldLabel){fontSize=13};
        style.normal.textColor=c;
        GUI.Label(new Rect(r.x+35,r.y+6,r.width-120,22),Names[i],style);
        var b=new Rect(r.xMax-82,r.y+6,76,22);
        if(GUI.Button(b,inspector?"打开面板":"工作台  ▾",EditorStyles.miniButton)){
            // GenericMenu.DropDown converts the local GUI rect to screen space.
            if(inspector)Open(i);else Menu(b);
        }
    }
    public static bool Fold(string title,bool initial=false){
        var key=Key+title;
        bool old=SessionState.GetBool(key,initial);
        bool next=EditorGUILayout.BeginFoldoutHeaderGroup(old,title);
        EditorGUILayout.EndFoldoutHeaderGroup();
        if(next!=old)SessionState.SetBool(key,next);
        return next;
    }
    // Only actions that write game assets use this style. Drafts keep the regular button.
    public static bool PublishButton(string label, params GUILayoutOption[] options)
        => DrawPublish(label, false, options);

    public static bool PublishToolbar(string label)
        => DrawPublish(label, true);

    static bool DrawPublish(string label, bool toolbar, params GUILayoutOption[] options)
    {
        var style = new GUIStyle(toolbar ? EditorStyles.toolbarButton : GUI.skin.button)
        {
            fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
            border = new RectOffset(), wordWrap = !toolbar
        };
        if (!toolbar)
        {
            style.fixedHeight = 0;
            style.padding = new RectOffset(7,7,7,7);
        }
        foreach (var state in new[]{style.normal,style.hover,style.active,style.focused})
        {
            state.scaledBackgrounds = System.Array.Empty<Texture2D>();
            state.background = Texture2D.whiteTexture;
            state.textColor = new Color(.12f,.08f,.02f);
        }
        var content = new GUIContent(label, "发布到正式游戏 · " + label);
        var rect = GUILayoutUtility.GetRect(content,style,options);
        var color = GUI.color;
        var bg = GUI.backgroundColor;
        var fg = GUI.contentColor;
        try
        {
            GUI.color = GUI.contentColor = Color.white;
            GUI.backgroundColor = !GUI.enabled ? new Color(.65f,.62f,.55f) :
                rect.Contains(Event.current.mousePosition) ? new Color(1f,.87f,.45f) : new Color(1f,.72f,.18f);
            return GUI.Button(rect,content,style);
        }
        finally { GUI.backgroundColor = bg; GUI.contentColor = fg; GUI.color = color; }
    }

    public static bool Action(string label,params GUILayoutOption[] options){
        if(!Styled)return GUILayout.Button(label,options);
        bool save=label.Contains("保存")||label.Contains("发布 /")||label.Contains("应用到");
        bool play=!save&&(label.Contains("测试")||label.Contains("预览")||label.Contains("试走")||label.Contains("播放"));
        bool reset=label.Contains("删除")||label.Contains("清空")||label.Contains("重置")||label.Contains("重新载入");
        string icon=reset?"Refresh":save?"SaveAs":play?"PlayButton":label.Contains("添加")||label.Contains("新建")?"Toolbar Plus":"Search Icon";
        var content=new GUIContent("  "+label,EditorGUIUtility.FindTexture(icon),label);
        var style=new GUIStyle(GUI.skin.button){alignment=TextAnchor.MiddleLeft,fixedHeight=27,wordWrap=true,padding=new RectOffset(9,5,5,5)};
        var old=GUI.backgroundColor;
        var size=EditorGUIUtility.GetIconSize();
        EditorGUIUtility.SetIconSize(new Vector2(16,16));
        GUI.backgroundColor=Color.Lerp(old,Accent(reset?2:save?0:play?4:1),(save||reset) ? .64f : .27f);
        try{return GUILayout.Button(content,style,options);}
        finally{GUI.backgroundColor=old;EditorGUIUtility.SetIconSize(size);}
    }
}

internal abstract class NineStudioPanel : EditorWindow
{
    protected abstract int Index {get;}
    Editor cached;
    Vector2 scroll;
    protected void OnDisable(){if(cached)DestroyImmediate(cached);}
    protected void OnHierarchyChange()=>Repaint();
    protected void OnGUI(){
        NineStudio.Head(Index);
        Component targetObject=Index==2?(Component)Object.FindFirstObjectByType<CasinoBreakableWorkshop>():Object.FindFirstObjectByType<CasinoUiWorkshop>();
        if(!targetObject){
            EditorGUILayout.HelpBox("请先打开对应的工作台场景。",MessageType.Info);
            if(NineStudio.Action(Index==2?"打开破碎物件场景":"打开 UI 调试场景"))
                NineStudio.OpenStage(Index==2?3:4);
            return;
        }
        Editor.CreateCachedEditor(targetObject,null,ref cached);
        using(var view=new EditorGUILayout.ScrollViewScope(scroll)){
            scroll=view.scrollPosition;
            if(cached is CasinoBreakableWorkshopInspector b)b.DrawStudio(true);
            if(cached is CasinoUiWorkshopInspector u)u.DrawStudio(true);
        }
    }
}
sealed class NineBreakPanel:NineStudioPanel{
    protected override int Index=>2;
    [MenuItem("Tools/NinelifeCat/工作台/破碎物件")]
    internal static void ShowPanel()=>GetWindow<NineBreakPanel>("破碎物件").Show();
}
sealed class NineUiPanel:NineStudioPanel{
    protected override int Index=>3;
    [MenuItem("Tools/NinelifeCat/工作台/UI 调试")]
    internal static void ShowPanel()=>GetWindow<NineUiPanel>("UI 调试").Show();
}
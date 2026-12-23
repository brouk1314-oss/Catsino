using System;
using System.IO;
using IOPath = global::System.IO.Path;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor-only facade over the existing authoring and publishing workflow.
public sealed class CasinoSceneWorkbench : EditorWindow
{
    static string RoomScene=>CasinoWorkshopScenePaths.Room;
    static string CorridorScene=>CasinoWorkshopScenePaths.Corridor;
    const string VisualName="工作台替换模型";
    static readonly string[] Categories={"全部","结构","战斗布局","陈设","局部光影"};
    string librarySearch="",objectSearch="",assetSearch="",message="选择房间或走廊开始编辑。保存草稿不会发布。";
    int page,category,fitMode; bool keepMaterials,allMatching; float grid=1,angle=90;
    Vector2 libraryScroll,treeScroll,propertyScroll,artScroll;
    GameObject model; Object editing; [NonSerialized] Editor cachedEditor;
    List<string> issues=new List<string>(); string[] roomPaths=Array.Empty<string>(),assetPaths=Array.Empty<string>();
    int doorMask=6;
    CasinoRoomWorkshop Room=>Object.FindFirstObjectByType<CasinoRoomWorkshop>();
    CasinoCorridorWorkshop Corridor=>Object.FindFirstObjectByType<CasinoCorridorWorkshop>();
    Transform Root=>page==0?(Room&&Room.room?Room.room.transform:null):page==1?(Corridor&&Corridor.module?Corridor.module.transform:null):null;
    [MenuItem("Tools/NinelifeCat/工作台/场景改造")]
    public static void OpenWindow(){var w=GetWindow<CasinoSceneWorkbench>("场景改造");w.minSize=new Vector2(760,620);w.Show();}
    void OnEnable(){minSize=new Vector2(760,620);AssemblyReloadEvents.beforeAssemblyReload+=ReleaseEditor;Selection.selectionChanged+=Selected;ReloadLibrary();}
    void OnDisable()
    {
        Selection.selectionChanged-=Selected;
        AssemblyReloadEvents.beforeAssemblyReload-=ReleaseEditor;
        ReleaseEditor();
    }
    void ReleaseEditor()
    {
        var previous=cachedEditor;
        cachedEditor=null;
        if(previous)DestroyImmediate(previous);
    }
    void Selected(){editing=Selection.activeObject;Repaint();}
    void ReloadLibrary(){roomPaths=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/CasinoRooms"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();}
    void Run(Action action){try{action();Repaint();}catch(Exception e){message=e.Message;ShowNotification(new GUIContent(e.Message));}}
    bool Button(string label)=>NineStudio.Action(label,GUILayout.MinHeight(26));
    public static void LayoutPanes(float width,float height,out Rect library,out Rect tree,out Rect properties)
    {
        float left=190,top=99,bottom=height-115;
        library=new Rect(4,top,left-8,bottom-top);
        float x=left+4,w=width-x-4,h=bottom-top;
        if(width>=1100){float middle=Mathf.Clamp(w*.38f,280,380);tree=new Rect(x,top,middle,h);properties=new Rect(x+middle+6,top,w-middle-6,h);}
        else{float th=Mathf.Clamp(h*.36f,150,230);tree=new Rect(x,top,w,th);properties=new Rect(x,top+th+6,w,h-th-6);}
    }
    void OnGUI()
    {
        NineStudio.Head(5);
        EditorGUIUtility.labelWidth=130;
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            
            page=GUILayout.Toolbar(page,new[]{"房间","走廊","共享环境","地毯工作台"});
            EditorGUILayout.LabelField(page==0?"房间尺寸在「房型与连接」中选择 · 地面 Y=0 · 门口 4.5 米":page==1?"编辑原稿，预览自动拼接；正式资源在发布时更新":"共享配置影响正式地图中的走廊、默认结构和全局光影",EditorStyles.miniLabel);
            LayoutPanes(position.width,position.height,out var library,out var tree,out var props);
            GUILayout.BeginArea(library,EditorStyles.helpBox);Library();GUILayout.EndArea();
            GUILayout.BeginArea(tree,EditorStyles.helpBox);Tree();GUILayout.EndArea();
            GUILayout.BeginArea(props,EditorStyles.helpBox);Properties();GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(4,position.height-111,position.width-8,107),EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            if(Button("检查当前草稿"))Run(Check);
            if(Button("试走草稿 · 不发布"))Run(Trial);
            if(Button("保存草稿"))Run(SaveDraft);
            if(NineStudio.PublishButton(page==2?"保存共享配置":page==3?"发布地毯设置与房型":"发布 / 更新正式资源"))Run(Publish);
            if(Button("破碎物件测试工作台"))Run(CasinoBreakableWorkshopBuilder.Open);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox(message,MessageType.Info);
            GUILayout.EndArea();
        }
    }
    void Library()
    {
        libraryScroll=EditorGUILayout.BeginScrollView(libraryScroll);
        GUILayout.Label("场景与房型",EditorStyles.boldLabel);
        if(page<2&&Button("打开编辑场景"))Run(()=>OpenScene(page==0?RoomScene:CorridorScene));
        if(page==0)
        {
            if(Button("从零新建房间"))Run(()=>NewRoom(false));
            if(Button("复制当前为新房型"))Run(()=>NewRoom(true));
            librarySearch=EditorGUILayout.TextField(librarySearch);
            if(Button("刷新房间库"))ReloadLibrary();
            var art=CasinoArtMenu.GetArt();
            foreach(var path in roomPaths)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<CasinoRoomLayout>(path);if(!prefab)continue;
                if(!(prefab.DisplayName+" "+path).ToLowerInvariant().Contains(librarySearch.ToLowerInvariant()))continue;
                bool enabled=art.roomLayouts!=null&&art.roomLayouts.Contains(prefab);
                if(Button(prefab.DisplayName+"\n"+(enabled?"已加入随机库":"未加入随机库")))Run(()=>LoadRoom(path));
            }
            if(Room){EditorGUILayout.Space();GUILayout.Label("草稿："+Room.roomId,EditorStyles.wordWrappedLabel);}
        }
        if(page==1)
        {
            EditorGUILayout.HelpBox("原稿是编辑对象；拼接预览自动生成。",MessageType.None);
            if(Corridor&&Button("刷新整段拼接预览"))Run(()=>CasinoCorridorWorkshopWindow.Refresh(Corridor));
            if(Corridor&&Button("定位原稿"))Focus(Corridor.module);
        }
        if(page==3)
        {
            if(Button("打开房间编辑场景"))Run(()=>OpenScene(RoomScene));
            if(Room)Link("当前房间地毯配置",Room.room.GetComponent<CasinoCarpetRoute>());
            EditorGUILayout.HelpBox("地毯设置随当前房型发布。预览用下方门口选择，正式游戏读取地图实际连接。",MessageType.Info);
        }
        if(page==2)
        {
            var style=CasinoEnvironmentWorkshop.Style;
            if(!style){EditorGUILayout.HelpBox("尚无共享配置。",MessageType.Info);}
            else
            {
                if(Button("环境配置"))Edit(style);
                Link("全局灯光与后处理",style.lightingPrefab);
                Link("完整走廊模块",style.corridorTile);
                Link("默认墙面",style.fallbackWall);
                Link("默认地板",style.fallbackRoomFloor);
                Link("战斗门",style.combatDoor);
            }
        }
        EditorGUILayout.EndScrollView();
    }
    void Link(string label,Object value){using(new EditorGUI.DisabledScope(!value))if(Button(label))Edit(value);}
    void Edit(Object value){editing=value;Selection.activeObject=value;EditorGUIUtility.PingObject(value);}
    static void Focus(GameObject go){if(!go)return;Selection.activeGameObject=go;EditorGUIUtility.PingObject(go);if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();}
    void Tree()
    {
        GUILayout.Label("布局与物件",EditorStyles.boldLabel);
        treeScroll=EditorGUILayout.BeginScrollView(treeScroll);
        var root=Root;
        if(!root){EditorGUILayout.HelpBox(page==2?"选择左侧共享配置，或打开共享 Prefab 编辑。":"先打开对应编辑场景。",MessageType.Info);}
        else
        {
            if(Button("在 Scene 中定位整个原稿"))Focus(root.gameObject);
            category=EditorGUILayout.Popup("显示分类",category,Categories);
            objectSearch=EditorGUILayout.TextField("搜索对象",objectSearch);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
            {
                if(t==root||!MatchCategory(t)||!Path(t,root).ToLowerInvariant().Contains(objectSearch.ToLowerInvariant()))continue;
                EditorGUILayout.BeginHorizontal();
                bool active=EditorGUILayout.Toggle(t.gameObject.activeSelf,GUILayout.Width(18));
                if(active!=t.gameObject.activeSelf){Undo.RecordObject(t.gameObject,"切换物件显示");t.gameObject.SetActive(active);Dirty(root);}
                if(GUILayout.Button(Path(t,root),EditorStyles.miniButton))Edit(t.gameObject);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.Space();GUILayout.Label("摆放工具",EditorStyles.boldLabel);
            grid=EditorGUILayout.FloatField("网格间距（米）",grid);
            angle=EditorGUILayout.FloatField("旋转步长（度）",angle);
            if(Button("选中物件吸附网格"))Run(()=>ForSelected(t=>{t.localPosition=Snap(t.localPosition,Mathf.Max(.01f,grid));}));
            if(Button("绕 Y 旋转一步"))Run(()=>ForSelected(t=>t.Rotate(0,angle,0,Space.Self)));
            if(Button("复制选中物件"))Run(Duplicate);
            if(Button("贴到地面 Y=0"))Run(()=>ForSelected(t=>{var b=WorldBounds(t.gameObject);t.position-=Vector3.up*b.min.y;}));
            if(Button("添加局部点光源"))Run(AddLight);
            GUILayout.Label("检查结果",EditorStyles.boldLabel);
            foreach(var issue in issues)EditorGUILayout.HelpBox(issue,MessageType.Warning);
            if(issues.Count>0&&Button("打开原有详细校验面板")){if(page==0)CasinoRoomWorkshopWindow.ShowPanel();else CasinoCorridorWorkshopWindow.ShowPanel();}
        }
        EditorGUILayout.EndScrollView();
    }
    static string Path(Transform t,Transform root){var parts=new List<string>();while(t&&t!=root){parts.Add(t.name);t=t.parent;}parts.Reverse();return string.Join("/",parts);}
    bool MatchCategory(Transform t)
    {
        if(category==0)return true;var room=Room;var shell=room&&room.room?room.room.GetComponent<CasinoRoomShell>():null;
        bool structure=shell&&((shell.floor&&(t==shell.floor||t.IsChildOf(shell.floor)))||shell.sides.Any(s=>s!=null&&s.wall&&(t==s.wall||t.IsChildOf(s.wall))));
        bool light=t.GetComponent<Light>();bool battle=t.GetComponent<Collider>()||t.name.Contains("出生");
        return category==1?structure:category==2?battle:category==4?light:!structure&&!light&&!battle;
    }
    void Properties()
    {
        propertyScroll=EditorGUILayout.BeginScrollView(propertyScroll);
        GUILayout.Label("对象与美术",EditorStyles.boldLabel);
        var go=editing as GameObject;
        if(go&&Root&&(go.transform==Root||go.transform.IsChildOf(Root)))
        {
            EditorGUILayout.LabelField("当前对象",go.name,EditorStyles.wordWrappedLabel);
            var t=go.transform;EditorGUI.BeginChangeCheck();
            var pos=EditorGUILayout.Vector3Field("局部位置（米）",t.localPosition);
            var rot=EditorGUILayout.Vector3Field("局部旋转（度）",t.localEulerAngles);
            var scale=EditorGUILayout.Vector3Field("局部缩放",t.localScale);
            if(EditorGUI.EndChangeCheck())Run(()=>{if(t==Root)throw new Exception("房间或模块根节点保持原点和单位缩放，请编辑内部物件。");Undo.RecordObject(t,"修改场景布局");t.localPosition=pos;t.localEulerAngles=rot;t.localScale=scale;Dirty(t);});
            var lamp=go.GetComponent<Light>();
            if(lamp)
            {
                EditorGUI.BeginChangeCheck();var color=EditorGUILayout.ColorField("灯光颜色",lamp.color);float intensity=EditorGUILayout.FloatField("灯光强度",lamp.intensity),range=EditorGUILayout.FloatField("照明范围（米）",lamp.range);
                if(EditorGUI.EndChangeCheck()){Undo.RecordObject(lamp,"调整局部灯光");lamp.color=color;lamp.intensity=Mathf.Max(0,intensity);lamp.range=Mathf.Max(.01f,range);Dirty(t);}
            }
            foreach(var collider in go.GetComponents<Collider>())
            {
                EditorGUI.BeginChangeCheck();bool enabled=EditorGUILayout.Toggle("启用碰撞 · "+collider.GetType().Name,collider.enabled),trigger=EditorGUILayout.Toggle("仅触发区域",collider.isTrigger);
                if(EditorGUI.EndChangeCheck()){Undo.RecordObject(collider,"调整碰撞");collider.enabled=enabled;collider.isTrigger=trigger;Dirty(t);}
            }
            if(!go.GetComponent<Collider>()&&t!=Root&&Button("添加 Box 碰撞体")){Undo.AddComponent<BoxCollider>(go);Dirty(t);}
            var size=WorldBounds(go).size;EditorGUILayout.LabelField("世界尺寸（米）",size.ToString("F2"));
            if(Button("Scene 定位选中物件"))Focus(go);
            if(Button("打开 Unity Inspector")){Selection.activeGameObject=go;EditorApplication.ExecuteMenuItem("Window/General/Inspector");}
            foreach(var renderer in go.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).Take(8))
            {
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    EditorGUI.BeginChangeCheck();var mat=(Material)EditorGUILayout.ObjectField("材质槽 "+(i+1),mats[i],typeof(Material),false);
                    if(EditorGUI.EndChangeCheck()){Undo.RecordObject(renderer,"替换物件材质引用");mats[i]=mat;renderer.sharedMaterials=mats;Dirty(t);}
                }
            }
        }
        else if((page==2||page==3)&&editing)
        {
            EditorGUILayout.HelpBox("这里编辑共享资源。保存后影响使用该资源的所有场景。",MessageType.Info);
            if(go)
            {
                ReleaseEditor();
                EditorGUILayout.ObjectField("当前对象",go,typeof(GameObject),true);
                if(EditorUtility.IsPersistent(go)&&Button("打开共享 Prefab"))AssetDatabase.OpenAsset(go);
            }
            else
            {
                Editor.CreateCachedEditor(editing,null,ref cachedEditor);
                if(cachedEditor)cachedEditor.OnInspectorGUI();
            }
        }
        else EditorGUILayout.HelpBox("从物件列表或 Scene 选择对象。",MessageType.Info);
        if(page==3)CarpetOptions();
        if(page<2)
        {
            EditorGUILayout.Space();GUILayout.Label("添加 / 替换模型",EditorStyles.boldLabel);
            model=(GameObject)EditorGUILayout.ObjectField("模型或 Prefab",model,typeof(GameObject),false);
            assetSearch=EditorGUILayout.TextField("资源名称",assetSearch);
            if(Button("搜索模型 / Prefab"))assetPaths=AssetDatabase.FindAssets(assetSearch+" t:GameObject").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase)||p.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)||p.EndsWith(".obj",StringComparison.OrdinalIgnoreCase)).Take(40).ToArray();
            artScroll=EditorGUILayout.BeginScrollView(artScroll,GUILayout.Height(105));
            foreach(var path in assetPaths)if(GUILayout.Button(IOPath.GetFileNameWithoutExtension(path),EditorStyles.miniButton)){model=AssetDatabase.LoadAssetAtPath<GameObject>(path);EditorGUIUtility.PingObject(model);}
            EditorGUILayout.EndScrollView();
            fitMode=EditorGUILayout.Popup("尺寸方式",fitMode,new[]{"模型原尺寸","等比适配原物件包围盒"});
            keepMaterials=EditorGUILayout.Toggle("保留被替换物件材质",keepMaterials);
            allMatching=EditorGUILayout.Toggle("当前原稿内同源物件",allMatching);
            var targets=Targets();
            EditorGUILayout.HelpBox("替换范围："+targets.Length+" 个对象，仅当前原稿。保留原对象和碰撞、出生点引用；材质文件不改写。",MessageType.None);
            using(new EditorGUI.DisabledScope(!model||!Root))
            {
                if(Button("作为新物件添加"))Run(AddModel);
                if(Button("替换上述对象的外观"))Run(()=>{if(targets.Length==0)throw new Exception("请先选择原稿内的物件。");int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("替换场景外观");foreach(var target in targets)ReplaceVisual(target,model,keepMaterials,fitMode==1);Undo.CollapseUndoOperations(group);message="已替换 "+targets.Length+" 个物件外观，可撤销；尚未发布。";});
            }
            RoomOptions();
        }
        EditorGUILayout.EndScrollView();
    }
    void CarpetOptions()
    {
        var w=Room;if(!w||!w.room){EditorGUILayout.HelpBox("请先打开房间编辑场景。",MessageType.Info);return;}
        var carpet=w.room.GetComponent<CasinoCarpetRoute>();
        if(!carpet){if(Button("生成默认红地毯"))Run(()=>{CasinoCarpetWorkshop.Preview(w,new[]{Vector2Int.down,Vector2Int.left});});return;}
        if(!carpet.fallbackMaterial&&Button("使用默认红地毯"))Run(()=>{CasinoCarpetWorkshop.Ensure(w);CasinoCarpetWorkshop.Preview(w,new[]{Vector2Int.down,Vector2Int.left});});
        EditorGUI.BeginChangeCheck();
        Undo.RecordObject(carpet,"修改地毯");
        carpet.pattern=(CasinoCarpetRoute.Pattern)EditorGUILayout.EnumPopup("地毯样品",carpet.pattern);
        EditorGUILayout.HelpBox("自定义模型、材质优先。清空对应槽位即可使用样品。",MessageType.None);
        carpet.straightMaterial=(Material)EditorGUILayout.ObjectField("直线材质",carpet.straightMaterial,typeof(Material),false);
        carpet.straightYaw=EditorGUILayout.FloatField("直线模型旋转 °",carpet.straightYaw);
        carpet.cornerMaterial=(Material)EditorGUILayout.ObjectField("转角材质",carpet.cornerMaterial,typeof(Material),false);
        carpet.cornerSize=Mathf.Max(0,EditorGUILayout.FloatField("转角边长（0 跟随宽度）",carpet.cornerSize));
        carpet.cornerYaw=EditorGUILayout.FloatField("转角模型旋转 °",carpet.cornerYaw);
        carpet.seamGap=Mathf.Max(0,EditorGUILayout.FloatField("接缝间距（米）",carpet.seamGap));
        carpet.straightModel=(GameObject)EditorGUILayout.ObjectField("直线地毯模型",carpet.straightModel,typeof(GameObject),false);
        carpet.cornerModel=(GameObject)EditorGUILayout.ObjectField("90° 转角模型",carpet.cornerModel,typeof(GameObject),false);
        carpet.fallbackMaterial=(Material)EditorGUILayout.ObjectField("默认地毯材质",carpet.fallbackMaterial,typeof(Material),false);
        carpet.width=EditorGUILayout.FloatField("地毯宽度（米）",carpet.width);
        carpet.floorOffset=EditorGUILayout.FloatField("地板上方（米）",carpet.floorOffset);
        carpet.enabledInGame=EditorGUILayout.Toggle("正式游戏启用",carpet.enabledInGame);
        doorMask=EditorGUILayout.MaskField("预览出入口",doorMask,new[]{"北 +Z","南 -Z","西 -X","东 +X"});
        bool changed=EditorGUI.EndChangeCheck();
        if(changed)Dirty(carpet.transform);
        if(Button("按所选出入口生成预览")||changed)Run(()=>{var dirs=new List<Vector2Int>();for(int i=0;i<4;i++)if((doorMask&(1<<i))!=0)dirs.Add(CasinoCarpetRoute.Directions[i]);CasinoCarpetWorkshop.Preview(w,dirs.ToArray());});
                EditorGUILayout.HelpBox("预览节点不进入正式房型；地毯无碰撞，覆盖在 Y=0 地板上方。",MessageType.None);
    }
    void RoomOptions()
    {
        if(page==0&&Room)
        {
            GUILayout.Label("房型与连接",EditorStyles.boldLabel);
            var preset=(CasinoRoomLayout.SizePreset)EditorGUILayout.Popup("房间尺寸",(int)Room.room.sizePreset,new[]{"中 · 34×24 米","小 · 25.5×18 米","大 · 51×36 米"});
            if(preset!=Room.room.sizePreset)Run(()=>CasinoRoomSizeTools.Adapt(Room,preset));
            EditorGUILayout.LabelField("房间尺寸（米）",Room.room.Dimensions.ToString());
            EditorGUI.BeginChangeCheck();
            string id=EditorGUILayout.TextField("房型文件名",Room.roomId),name=EditorGUILayout.TextField("显示名称",Room.room.roomName);
            if(EditorGUI.EndChangeCheck()){Undo.RecordObjects(new Object[]{Room,Room.room},"修改房型名称");Room.roomId=id;Room.room.roomName=name;Dirty(Room.transform);}
            doorMask=EditorGUILayout.MaskField("预览连接方向",doorMask,new[]{"北 +Z","南 -Z","西 -X","东 +X"});
            if(Button("预览开门 / 封口（可撤销）"))Run(()=>{var shell=Room.room.GetComponent<CasinoRoomShell>();if(!shell)throw new Exception("当前房型没有完整外壳。");var dirs=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};for(int i=0;i<4;i++){var side=shell.FindSide(dirs[i]);if(side!=null){Undo.RecordObject(side.closedCap,"预览门口");shell.SetConnected(dirs[i],(doorMask&(1<<i))!=0);}}Dirty(shell.transform);});
            if(Button("测试已发布房间库 · 不发布草稿"))Run(()=>{SaveDraft();SessionState.SetString("CasinoRoomWorkshop.PlayMode","pool");EditorApplication.isPlaying=true;});
        }
        if(page==1&&Corridor)
        {
            GUILayout.Label("拼接尺寸",EditorStyles.boldLabel);
            var w=Corridor;EditorGUI.BeginChangeCheck();
            float width=EditorGUILayout.FloatField("模块宽度（米）",w.moduleWidth),length=EditorGUILayout.FloatField("模块长度（米）",w.moduleLength),test=EditorGUILayout.FloatField("预览总长（米）",w.testLength);
            bool preserve=EditorGUILayout.Toggle("保持模块比例",w.preserveModuleProportions);
            if(EditorGUI.EndChangeCheck()){Undo.RecordObject(w,"修改走廊尺寸");w.moduleWidth=Mathf.Max(1,width);w.moduleLength=Mathf.Max(1,length);w.testLength=Mathf.Max(2,test);w.preserveModuleProportions=preserve;Dirty(w.transform);}
        }
    }
    GameObject[] Targets()
    {
        var root=Root;var selected=Selection.activeGameObject;
        if(!root||!selected||selected.transform==root||!selected.transform.IsChildOf(root))return Array.Empty<GameObject>();
        if(!allMatching)return Selection.gameObjects.Where(g=>g.transform!=root&&g.transform.IsChildOf(root)&&!Selection.gameObjects.Any(p=>p!=g&&g.transform.IsChildOf(p.transform))).ToArray();
        string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(selected);
        if(string.IsNullOrEmpty(path))return new[]{selected};
        return root.GetComponentsInChildren<Transform>(true).Where(t=>t!=root&&PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)==path).Select(t=>t.gameObject).ToArray();
    }
    public static Bounds WorldBounds(GameObject go)
    {
        var renderers=go.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
        if(renderers.Length==0)return new Bounds(go.transform.position,Vector3.one);
        var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);return b;
    }
    static Bounds LocalBounds(GameObject go,Transform space)
    {
        var b=WorldBounds(go);var result=new Bounds(space.InverseTransformPoint(b.min),Vector3.zero);
        for(int i=0;i<8;i++)result.Encapsulate(space.InverseTransformPoint(new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z)));
        return result;
    }
    public static GameObject ReplaceVisual(GameObject target,GameObject source,bool keep,bool fit)
    {
        if(!target||!source||EditorUtility.IsPersistent(target)||!EditorUtility.IsPersistent(source))throw new Exception("请选择场景物件和项目内模型。");
        var old=LocalBounds(target,target.transform);
        var renderers=target.GetComponentsInChildren<Renderer>(true);
        var materials=renderers.Where(r=>r.enabled).Select(r=>r.sharedMaterials).FirstOrDefault();
        var previous=target.transform.Find(VisualName);if(previous)Undo.DestroyObjectImmediate(previous.gameObject);
        foreach(var renderer in renderers)if(renderer){Undo.RecordObject(renderer,"保留原物件并隐藏旧外观");renderer.enabled=false;}
        var wrapper=new GameObject(VisualName);Undo.RegisterCreatedObjectUndo(wrapper,"创建替换模型");wrapper.transform.SetParent(target.transform,false);
        var clone=(GameObject)PrefabUtility.InstantiatePrefab(source,wrapper.transform);Undo.RegisterCreatedObjectUndo(clone,"添加模型");
        clone.transform.localPosition=Vector3.zero;clone.transform.localRotation=Quaternion.identity;
        // Keep gameplay collision on the original target, independent of visual replacement.
        foreach(var collider in clone.GetComponentsInChildren<Collider>(true))Undo.DestroyObjectImmediate(collider);
        var b=LocalBounds(clone,wrapper.transform);
        if(fit)
        {
            float s=float.PositiveInfinity;for(int i=0;i<3;i++)if(b.size[i]>.0001f&&old.size[i]>.0001f)s=Mathf.Min(s,old.size[i]/b.size[i]);
            if(!float.IsInfinity(s))wrapper.transform.localScale=Vector3.one*s;
        }
        float factor=wrapper.transform.localScale.x;
        wrapper.transform.localPosition=new Vector3(old.center.x-b.center.x*factor,old.min.y-b.min.y*factor,old.center.z-b.center.z*factor);
        if(keep&&materials!=null&&materials.Length>0)foreach(var renderer in clone.GetComponentsInChildren<Renderer>(true)){var mats=renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=materials[Mathf.Min(i,materials.Length-1)];renderer.sharedMaterials=mats;}
        Dirty(target.transform);return wrapper;
    }
    static Vector3 Snap(Vector3 value,float step)=>new Vector3(Mathf.Round(value.x/step)*step,Mathf.Round(value.y/step)*step,Mathf.Round(value.z/step)*step);
    static void Dirty(Transform t){EditorSceneManager.MarkSceneDirty(t.gameObject.scene);}
    void ForSelected(Action<Transform> action){var targets=Targets();if(targets.Length==0)throw new Exception("请选择原稿内物件，不能修改根节点。");foreach(var go in targets){Undo.RecordObject(go.transform,"编辑场景布局");action(go.transform);Dirty(go.transform);}}
    void Duplicate(){var root=Root;ForSelected(t=>{var go=Object.Instantiate(t.gameObject,t.parent);Undo.RegisterCreatedObjectUndo(go,"复制物件");go.name=t.name+" 副本";go.transform.localPosition+=Vector3.right*Mathf.Max(.01f,grid);});Dirty(root);}
    void AddModel()
    {
        if(!Root||!model)throw new Exception("先打开原稿并选择模型。");
        var parent=page==0&&Room.content?Room.content:Root;
        var go=(GameObject)PrefabUtility.InstantiatePrefab(model,parent);Undo.RegisterCreatedObjectUndo(go,"添加场景模型");
        go.transform.localPosition=Vector3.zero;var b=WorldBounds(go);go.transform.position-=Vector3.up*b.min.y;Dirty(parent);Edit(go);
    }
    void AddLight()
    {
        if(!Root)throw new Exception("先打开原稿。");var go=new GameObject("局部点光源");Undo.RegisterCreatedObjectUndo(go,"添加局部灯光");go.transform.SetParent(Root,false);go.transform.localPosition=Vector3.up*3;
        var light=Undo.AddComponent<Light>(go);light.type=LightType.Point;light.range=8;light.intensity=2;Dirty(Root);Edit(go);
    }
    public static void OpenScene(string path)
    {
        if(!EditorSceneManager.SaveOpenScenes())throw new Exception("场景保存失败，未切换。");
        if(!File.Exists(path)){if(path==RoomScene)CasinoRoomWorkshopWindow.CreateScene();else CasinoCorridorWorkshopWindow.Create();}
        else EditorSceneManager.OpenScene(path);
    }
    void BackupDraft(){if(!Root)return;EditorSceneManager.SaveScene(Root.gameObject.scene);string folder="output/scene-workbench/backups";Directory.CreateDirectory(folder);File.Copy(Root.gameObject.scene.path,folder+"/"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+IOPath.GetFileName(Root.gameObject.scene.path));}
    public void LoadRoom(string path)
    {
        if(!Room)OpenScene(RoomScene);BackupDraft();var w=Room;
        var source=AssetDatabase.LoadAssetAtPath<CasinoRoomLayout>(path);if(!source)throw new Exception("不是已发布的房型。");
        var copy=Object.Instantiate(source,w.transform);Undo.RegisterCreatedObjectUndo(copy.gameObject,"载入房型");Undo.DestroyObjectImmediate(w.room.gameObject);Undo.RecordObject(w,"切换房型");
        w.room=copy;copy.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);copy.transform.localScale=Vector3.one;
        w.content=copy.transform.Find("房间内容（把物件放这里）");if(!w.content){var go=new GameObject("房间内容（把物件放这里）");go.transform.SetParent(copy.transform,false);w.content=go.transform;}
        w.roomId=IOPath.GetFileNameWithoutExtension(path);w.publishedRoom=source;CasinoEnvironmentWorkshop.SyncPreview(w);Dirty(w.transform);Edit(copy.gameObject);message="已载入房型草稿；原稿已备份。";
    }
    void NewRoom(bool copy)
    {
        if(!Room)OpenScene(RoomScene);BackupDraft();var w=Room;
        if(!copy)
        {
            var go=new GameObject("新房间");Undo.RegisterCreatedObjectUndo(go,"新建房间");go.transform.SetParent(w.transform,false);var layout=go.AddComponent<CasinoRoomLayout>();
            var content=new GameObject("房间内容（把物件放这里）");content.transform.SetParent(go.transform,false);
            var spawn=new GameObject("玩家出生点");spawn.transform.SetParent(go.transform,false);spawn.transform.localPosition=new Vector3(0,0,-8);layout.playerSpawn=spawn.transform;
            layout.enemySpawns=new Transform[7];for(int i=0;i<7;i++){var enemy=new GameObject("敌人出生点 "+(i+1));enemy.transform.SetParent(go.transform,false);enemy.transform.localPosition=new Vector3(-12+i*4,0,6);layout.enemySpawns[i]=enemy.transform;}
            Undo.DestroyObjectImmediate(w.room.gameObject);Undo.RecordObject(w,"新房型引用");w.room=layout;w.content=content.transform;CasinoEnvironmentWorkshop.Upgrade(w);
        }
        Undo.RecordObjects(new Object[]{w,w.room},"新建房型");
        w.roomId=IOPath.GetFileNameWithoutExtension(AssetDatabase.GenerateUniqueAssetPath("Assets/Resources/CasinoRooms/Room_New.prefab")).Replace(" ","_");
        w.room.roomName="我的新房间";w.room.roomNameKey="";w.publishedRoom=null;Dirty(w.transform);Edit(w.room.gameObject);message="新草稿已准备，发布前不会加入随机库。";
    }
    void Check(){issues=page==0&&Room?CasinoRoomWorkshopWindow.Validate(Room):page==1&&Corridor?CasinoCorridorWorkshopWindow.Validate(Corridor):new List<string>{"请先打开对应的编辑场景。"};message=issues.Count==0?"检查通过。":string.Join("\n",issues.Take(2));}
    void SaveDraft(){if(!Root)throw new Exception("请先打开房间或走廊原稿。");if(!EditorSceneManager.SaveScene(Root.gameObject.scene))throw new Exception("草稿保存失败。");message="草稿已保存，正式资源和随机库未改变。";}
    void Trial(){Check();if(issues.Count>0)throw new Exception("请先修复检查结果。");if(page==0)SessionState.SetString("CasinoRoomWorkshop.PlayMode","");else CasinoCorridorWorkshopWindow.Refresh(Corridor);SaveDraft();EditorApplication.isPlaying=true;}
    void Publish()
    {
        if((page==0||page==3)&&Room){CasinoRoomWorkshopWindow.Publish(Room);ReloadLibrary();message="房型已发布并加入随机库。";}
        else if(page==1&&Corridor){CasinoCorridorWorkshopWindow.Publish(Corridor);message="正式走廊已更新。";}
        else if(page==2){AssetDatabase.SaveAssets();if(Room)CasinoEnvironmentWorkshop.SyncPreview(Room);if(Corridor)CasinoCorridorWorkshopWindow.Refresh(Corridor);message="共享环境已保存，下一次运行正式游戏生效。";}
        else throw new Exception("先打开对应原稿。");
    }
}

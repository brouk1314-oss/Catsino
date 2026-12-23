using UnityEngine;
using UnityEditor;

public sealed class CasinoDoorWorkshopWindow : EditorWindow
{
    const string Path="Assets/Resources/CasinoDoorWorkshop.asset";
    CasinoDoorWorkshop draft;
    PreviewRenderUtility preview;
    CasinoDoorView gate;
    Vector2 scroll;
    int tab;
    float yaw=16;
    double last;
    bool locked;
    string[] keys={"combat","boss","shop","other"};
    [MenuItem("Tools/NinelifeCat/工作台/门工作台")]
    [MenuItem("Tools/NinelifeCat/场景/门工作台")]
    public static void Open(){
        var window=GetWindow<CasinoDoorWorkshopWindow>("门工作台");
        window.minSize=new Vector2(370,540);
        window.Show();
    }
    public static void OpenStage(){
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(CasinoWorkshopScenePaths.Door);
        Open();
    }
    void OnEnable(){Load();}
    void Load(){
        if(draft)DestroyImmediate(draft);
        var saved=AssetDatabase.LoadAssetAtPath<CasinoDoorWorkshop>(Path);
        draft=saved?Instantiate(saved):CreateInstance<CasinoDoorWorkshop>();
        draft.hideFlags=HideFlags.HideAndDontSave;
        locked=tab<2;
        ResetPreview();
    }
    void ResetPreview(){
        preview?.Cleanup();preview=null;gate=null;
    }
    void OnDisable(){ResetPreview();if(draft)DestroyImmediate(draft);}
    void OnInspectorUpdate(){Repaint();}
    void Update(){
        double now=EditorApplication.timeSinceStartup;
        if(gate && !EditorApplication.isPlaying){
            gate.Step((float)(now-last));
            Repaint();
        }
        last=now;
    }
    void Save(){
        var saved=AssetDatabase.LoadAssetAtPath<CasinoDoorWorkshop>(Path);
        if(!saved){
            saved=CreateInstance<CasinoDoorWorkshop>();
            AssetDatabase.CreateAsset(saved,Path);
        }
        Undo.RecordObject(saved,"保存门配置");
        EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(draft),saved);
        EditorUtility.SetDirty(saved);
        AssetDatabase.SaveAssetIfDirty(saved);
        ShowNotification(new GUIContent("已保存 · 下次生成地图时应用"));
    }
    void OnGUI(){
        if(EditorApplication.isPlayingOrWillChangePlaymode){GUILayout.Label("退出运行模式后可编辑门");return;}
        if(!draft)Load();
        EditorGUILayout.Space();
        GUILayout.Label("门工作台   /   房间出入口",EditorStyles.boldLabel);
        if(GUILayout.Button("打开门工作台场景  ·  运行后按空格开关门"))NineStudio.OpenStage(8);
        int next=GUILayout.Toolbar(tab,new[]{"普通 / 精英","Boss","商店","其他"});
        if(next!=tab){tab=next;locked=tab<2;ResetPreview();}
        var settings=Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");
        float width=settings?settings.corridorWidth:4.5f;
        var profile=new[]{draft.combat,draft.boss,draft.shop,draft.other}[tab];
        Rect rect=GUILayoutUtility.GetRect(10,Mathf.Clamp(position.height*.34f,150,340),GUILayout.ExpandWidth(true));
        if(Event.current.type==EventType.Repaint)DrawPreview(rect,profile,width);
        yaw=EditorGUILayout.Slider("观察角度",yaw,-180,180);
        if(tab<2){
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("模拟进房 · 锁门"))locked=true;
            if(GUILayout.Button("模拟结算 · 开门"))locked=false;
            GUILayout.EndHorizontal();
            if(gate)gate.SetLocked(locked);
        }else EditorGUILayout.HelpBox("非战斗房始终通行，仅显示门框与装饰。",MessageType.Info);
        scroll=EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("门洞宽度（跟随走廊）",width.ToString("0.##")+" 米");
        var so=new SerializedObject(draft);
        var p=so.FindProperty(keys[tab]);
        void Field(string key,string label){
            EditorGUILayout.PropertyField(p.FindPropertyRelative(key),new GUIContent(label));
        }
        Field("frame","门框 Prefab");
        Field("ornament","装饰 Prefab");
        Field("height","高度（米）");
        Field("depth","厚度（米）");
        if(tab<2){
            Field("leaf","门扇（空则沿用环境）");
            Field("motion","开关方式");
            Field("closeTime","关门时间（秒）");
            Field("openTime","开门时间（秒）");
            if(tab==0)Field("inset","进房深度（米）");
            else Field("radius","距房间中心触发（米）");
        }
        if(so.ApplyModifiedProperties())ResetPreview();
        EditorGUILayout.HelpBox("使用中心对齐的单位尺寸模型，X 宽、Y 高、Z 厚。双侧滑动会复制门扇并将宽度减半。进房深度 0 表示越过边界即触发。",MessageType.None);
        EditorGUILayout.EndScrollView();
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("重新载入",GUILayout.Height(30)))Load();
        if(GUILayout.Button("保存并应用到新地图",GUILayout.Height(30)))Save();
        GUILayout.EndHorizontal();
    }
    void DrawPreview(Rect r,CasinoDoorWorkshop.Profile profile,float width){
        if(preview==null){
            preview=new PreviewRenderUtility();
            var obj=new GameObject("Door Preview");
            preview.AddSingleGO(obj);
            foreach(int side in new[]{-1,0,1}){
                var guide=GameObject.CreatePrimitive(PrimitiveType.Cube);
                preview.AddSingleGO(guide);
                guide.transform.position=new Vector3(side*(width*.5f+.16f),side==0?-profile.height*.5f-.05f:0,0);
                guide.transform.localScale=side==0?new Vector3(width+1,.1f,1.6f):new Vector3(.32f,profile.height,.32f);
            }
            gate=obj.AddComponent<CasinoDoorView>();
            var style=Resources.Load<CasinoEnvironmentStyle>("CasinoEnvironmentStyle");
            gate.Build(profile,width,style?style.Module("Combat Door - Locked"):null);
            gate.Pose(locked?1:0);
            gate.SetLocked(locked);
            preview.lights[0].intensity=1.5f;
            preview.lights[0].transform.rotation=Quaternion.Euler(35,-35,0);
            preview.lights[1].intensity=.65f;
        }
        var cam=preview.camera;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.09f,.11f,.15f);
        cam.fieldOfView=32;
        cam.transform.rotation=Quaternion.Euler(12,yaw,0);
        cam.transform.position=-cam.transform.forward*2.4f*Mathf.Max(profile.height,width*r.height/r.width,profile.depth);
        preview.BeginPreview(r,GUIStyle.none);
        preview.Render(true);
        GUI.DrawTexture(r,preview.EndPreview());
        GUI.Label(new Rect(r.x+10,r.y+6,160,24),locked?"锁定":"通行");
    }
}
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CasinoCharacterWorkbench : EditorWindow
{
    internal static readonly string[] Slots = { "主角猫", "扑克牌堆", "六面骰子", "筹码", "天平", "羸弱赌场看守", "良子赌场看守", "轮盘魔", "召唤帮手" };
    internal static readonly string[] Models = { "cat","cards","dice","chip","scale","guard","bruiser","rouletteDemon","familiar" };
    static readonly string[][] Groups = {
        new[]{"startingHealth","defense","dodgeChance","luck","moveSpeed","dashSpeed","dashDuration","dashCooldown","dashCapacity"},
        new[]{"meleeDamage","gunDamage","elementalDamage","criticalChance","criticalDamage","attackRange","attackSpeed"},
        new[]{"summonDamagePoints","extraSummons"},
        new[]{"playerHitColor","playerHitFlashDuration","playerHitShakeDuration","playerHitShakeDistance","playerHitInvulnerability"},
        new[]{"normalHealth","bruiserHealth","healthPerRoom","globalEnemyHealthBonus"},
        new[]{"bossHealth","bossSpinInterval"},
        new[]{"enemyHitColor","enemyHitFlashDuration","enemyHitPushDistance","enemyHitPushDuration"}
    };
    static readonly string[][] Labels = {
        new[]{"初始生命","防御","闪避率 (0–1)","幸运","移动速度","冲刺速度","冲刺时长 (秒)","冲刺冷却 (秒)","冲刺次数"},
        new[]{"近战伤害","远程伤害","元素伤害","暴击率 (0–1)","暴击倍率","攻击范围","攻击速度"},
        new[]{"召唤伤害点数","额外召唤数量"},
        new[]{"闪烁颜色","闪烁时长 (秒)","震动时长 (秒)","震动距离","无敌时长 (秒)"},
        new[]{"普通敌人生命","重型看守生命","每房间生命成长","非首领额外生命"},
        new[]{"首领生命","轮盘间隔 (秒)"},
        new[]{"闪烁颜色","闪烁时长 (秒)","击退距离","击退时长 (秒)"}
    };
    static readonly string[] Titles = {"生存与移动","攻击","召唤 · 主角属性","主角受击","非首领共用数值","轮盘魔","敌人共用受击"};
    static readonly string[] Stats = Groups.SelectMany(g=>g).ToArray();
    [SerializeField] CasinoArt art, originalArt, draftArt;
    [SerializeField] CasinoBalance balance, originalBalance, draftBalance;
    [SerializeField] int index;
    [SerializeField] CasinoGachaMachine machine;
    [SerializeField] CasinoGachaTuningWindow.Record gachaDraft;
    [SerializeField] string gachaBaseline;
    readonly CasinoGachaTuningWindow tuning=new CasinoGachaTuningWindow();
    bool Gacha => index==Models.Length;

    public static void OpenGacha(CasinoGachaMachine target)
    {
        OpenWindow();
        var window=GetWindow<CasinoCharacterWorkbench>();
        window.index=Models.Length;
        window.scroll=Vector2.zero;
        window.tuning.Select(target);
        window.Repaint();
    }

    static string Snapshot(CasinoGachaTuningWindow.Record data)
    {
        string stamp=data.time;
        data.time="";
        string result=JsonUtility.ToJson(data);
        data.time=stamp;
        return result;
    }
    void LoadMachine()
    {
        var settings=Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");
        machine=settings && settings.exitRoomPrefab ? settings.exitRoomPrefab : Resources.Load<CasinoGachaMachine>("CasinoGachaMachine");
        if (!machine) return;
        gachaDraft=new CasinoGachaTuningWindow.Record(machine);
        gachaBaseline=Snapshot(gachaDraft);
    }
    void MachinePanel()
    {
        if (!machine) { EditorGUILayout.HelpBox("缺少扭蛋机预制体",MessageType.Warning); return; }
        if (Application.isPlaying) { tuning.DrawLive(); return; }
        if (CasinoGachaTuningWindow.HasRecord)
        {
            var saved=CasinoGachaTuningWindow.Recorded;
            GUILayout.Label("运行记录  "+saved.time,EditorStyles.boldLabel);
            if (NineStudio.Action("载入运行记录到草稿"))
            {
                Undo.RecordObject(this,"载入扭蛋机记录");
                gachaDraft=saved;
            }
            if (NineStudio.PublishButton("应用运行记录到正式场景与 Gym") &&
                EditorUtility.DisplayDialog("应用扭蛋机记录","使用运行记录替换扭蛋机草稿并保存共享预制体？","应用","取消"))
            {
                CasinoGachaTuningWindow.Save(saved);
                CasinoGachaTuningWindow.Forget();
                LoadMachine();
                GUIUtility.ExitGUI();
            }
        }
        using var data=new SerializedObject(this);
        var draft=data.FindProperty("gachaDraft");
        var values=draft.FindPropertyRelative("values");
        void Field(string key,string title)
        {
            var p=values.FindPropertyRelative(key);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(p,new GUIContent(title));
            if (EditorGUI.EndChangeCheck() && p.propertyType==SerializedPropertyType.Float)
            {
                var f=typeof(CasinoGachaMachine).GetField(key);
                if (System.Attribute.GetCustomAttribute(f,typeof(MinAttribute)) is MinAttribute min)
                    p.floatValue=Mathf.Max(min.min,p.floatValue);
                if (System.Attribute.GetCustomAttribute(f,typeof(RangeAttribute)) is RangeAttribute range)
                    p.floatValue=Mathf.Clamp(p.floatValue,range.min,range.max);
            }
        }
        void PoseFields(string label,string key,bool move=true,bool rotate=true)
        {
            var pose=draft.FindPropertyRelative(key);
            GUILayout.Label(label,EditorStyles.boldLabel);
            using var box=new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
            if(move) EditorGUILayout.PropertyField(pose.FindPropertyRelative("position"),new GUIContent("局部位置"));
            if(rotate)
            {
                var q=pose.FindPropertyRelative("rotation");
                EditorGUI.BeginChangeCheck();
                var angles=EditorGUILayout.Vector3Field("局部旋转",q.quaternionValue.eulerAngles);
                if(EditorGUI.EndChangeCheck()) q.quaternionValue=Quaternion.Euler(angles);
            }
            EditorGUILayout.PropertyField(pose.FindPropertyRelative("scale"),new GUIContent("局部缩放"));
        }
        PoseFields("模型 · Gacha","model");
        PoseFields("扭蛋发射点","launch");
        GUILayout.Label("交互与出口",EditorStyles.boldLabel);
        Field("interactionDistance","交互距离"); Field("wallInset","出口离墙距离"); Field("exitOffset","出口局部偏移");
        PoseFields("出口标记","exit",false);
        Field("promptHeight","提示高度"); Field("promptOffset","提示局部偏移");
        PoseFields("提示 · 自动朝向相机","prompt",false,false);
        GUILayout.Label("摇晃与抛射",EditorStyles.boldLabel);
        Field("shakeDuration","摇晃时长"); Field("shakeDistance","摇晃幅度"); Field("shakeFrequency","摇晃频率");
        Field("flightDuration","飞行时长"); Field("launchStagger","发射间隔"); Field("arcHeight","抛射高度");
        Field("orbSpacing","奖励间距"); Field("orbForward","前方距离"); Field("orbHeight","悬浮高度");
        GUILayout.Label("玻璃罩呼吸光",EditorStyles.boldLabel);
        Field("glowColor","颜色"); Field("readyGlow","基础亮度"); Field("breathAmount","幅度");
        Field("breathPeriod","周期（秒）"); Field("consumedGlow","领取后亮度");

        data.ApplyModifiedProperties();
        var ink=Resources.Load<Material>("GymHandDrawnOutline");
        if (ink && NineStudio.Action("定位玩家与扭蛋机共用的描边材质")) { Selection.activeObject=ink; EditorGUIUtility.PingObject(ink); }
    }
    void PreviewMachine(GameObject root)
    {
        if (!root || gachaDraft==null) return;
        var sample=root.GetComponentInChildren<CasinoGachaMachine>();
        if (sample) gachaDraft.Apply(sample);
    }
    Vector2 scroll;
    PreviewRenderUtility preview;
    GameObject previewSource, previewModel;
    Bounds previewBounds;
    float yaw;

    void ClearPreview()
    {
        preview?.Cleanup();
        preview=null;
        previewSource=previewModel=null;
    }

    void DrawPreview(Rect rect, GameObject source)
    {
        var e=Event.current;
        if (e.type==EventType.MouseDrag && rect.Contains(e.mousePosition) && e.button==0)
        {
            yaw-=e.delta.x;
            e.Use();
            Repaint();
        }
        if (e.type!=EventType.Repaint) return;
        if (previewSource!=source || !previewModel)
        {
            ClearPreview();
            preview=new PreviewRenderUtility();
            previewSource=source;
            previewModel=preview.InstantiatePrefabInScene(source);
            if (previewModel.TryGetComponent<CasinoGachaMachine>(out var sample))
            {
                if (sample.exitMarker) sample.exitMarker.gameObject.SetActive(false);
                if (sample.promptRoot) sample.promptRoot.gameObject.SetActive(false);
            }
            var parts=previewModel.GetComponentsInChildren<Renderer>();
            previewBounds=parts.Length>0 ? parts[0].bounds : new Bounds(Vector3.zero,Vector3.one);
            foreach (var part in parts) previewBounds.Encapsulate(part.bounds);
            preview.lights[0].intensity=1.3f;
            preview.lights[0].transform.rotation=Quaternion.Euler(35,145,0);
            preview.lights[1].intensity=.8f;
            preview.lights[1].transform.rotation=Quaternion.Euler(30,-40,0);
            yaw=0;
        }
        var camera=preview.camera;
        float radius=Mathf.Max(.01f,previewBounds.extents.magnitude);
        camera.orthographic=true;
        camera.orthographicSize=radius*Mathf.Max(1,rect.height/rect.width);
        camera.transform.rotation=Quaternion.Euler(10,180+yaw,0);
        camera.transform.position=previewBounds.center-camera.transform.forward*radius*3;
        camera.nearClipPlane=radius*.01f;
        camera.farClipPlane=radius*6;
        if (Gacha) PreviewMachine(previewModel);
        preview.BeginPreview(rect,GUIStyle.none);
        try { preview.Render(true); }
        finally { preview.EndAndDrawPreview(rect); }
    }

    [MenuItem("Tools/NinelifeCat/工作台/角色工作台")]
    public static void OpenWindow()
    {
        var w = GetWindow<CasinoCharacterWorkbench>("角色工作台");
        w.minSize = new Vector2(720,500);
        w.Show();
    }

    const string StagePath = "Assets/Scenes/CharacterWorkshop.unity";
    CasinoCharacterStage stage;
    double previous;
    [MenuItem("Tools/NinelifeCat/场景/角色工作台")]
    public static void OpenStage()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != StagePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(StagePath);
        }
        OpenWindow();
        FrameStage();
    }

    static void FrameStage()
    {
        var view=SceneView.lastActiveSceneView;
        if (view) view.LookAt(new Vector3(0,1,0),Quaternion.Euler(12,180,0),2.35f,true,true);
    }

    void Update()
    {
        if (Gacha && !EditorApplication.isPlayingOrWillChangePlaymode) Repaint();
        double now=EditorApplication.timeSinceStartup;
        float dt=Mathf.Min(.1f,(float)(now-previous));
        previous=now;
        if (EditorApplication.isPlayingOrWillChangePlaymode || !draftArt || SceneManager.GetActiveScene().path!=StagePath) return;
        if (!stage) stage=FindFirstObjectByType<CasinoCharacterStage>();
        if (!stage) return;
        using var draft=new SerializedObject(draftArt);
        if (Gacha && !machine) return;
        var model=Gacha ? machine.gameObject : draft.FindProperty(Models[index]).objectReferenceValue as GameObject;
        if (!stage.ready || stage.slot!=index || stage.source!=model || !stage.display)
        {
            stage.Show(index,model);
            Repaint();
            SceneView.RepaintAll();
        }
        if (Gacha && stage.display)
        {
            PreviewMachine(stage.display.gameObject);
            SceneView.RepaintAll();
        }
        if (stage.spin)
        {
            stage.Rotate(Mathf.Repeat(stage.angle+dt*35,360));
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
            Repaint();
        }
    }

    [InitializeOnLoadMethod]
    static void ConnectScene()
    {
        EditorSceneManager.sceneOpened += (scene,mode) =>
        {
            if (scene.path!=StagePath || mode!=OpenSceneMode.Single) return;
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().path==StagePath)
                {
                    OpenWindow();
                    FrameStage();
                }
            };
        };
    }

    void OnInspectorUpdate() { if (Application.isPlaying) Repaint(); }
    void OnEnable()
    {
        if (!machine || string.IsNullOrEmpty(gachaBaseline)) LoadMachine();
        Undo.undoRedoPerformed += Repaint;
        if (!draftArt || !draftBalance) Reload();
    }

    void OnDisable()
    {
        tuning.RemoveTrial();
        Undo.undoRedoPerformed -= Repaint;
        ClearPreview();
    }

    void OnDestroy()
    {
        if (stage && !EditorApplication.isPlayingOrWillChangePlaymode && art)
        {
            stage.spin=false;
            stage.Show(0,art.cat);
            stage.Rotate(0);
        }
        Release();
    }

    void Release()
    {
        foreach (var obj in new ScriptableObject[]{originalArt,draftArt,originalBalance,draftBalance})
            if (obj && !EditorUtility.IsPersistent(obj)) DestroyImmediate(obj);
    }

    static T Copy<T>(T source) where T : ScriptableObject
    {
        var copy = Instantiate(source);
        copy.hideFlags = HideFlags.HideAndDontSave;
        return copy;
    }

    void Reload()
    {
        Release();
        LoadMachine();
        art = Resources.Load<CasinoArt>(CasinoArt.ResourceName);
        balance = Resources.Load<CasinoBalance>(CasinoBalance.ResourceName);
        if (!art || !balance) return;
        originalArt = Copy(art);
        draftArt = Copy(art);
        originalBalance = Copy(balance);
        draftBalance = Copy(balance);
    }

    static string[] Changes(SerializedObject original, SerializedObject draft, string[] keys) =>
        keys.Where(k=>!SerializedProperty.DataEquals(original.FindProperty(k),draft.FindProperty(k))).ToArray();

    static void Write(SerializedObject target, SerializedObject draft, string[] keys)
    {
        if (keys.Length == 0) return;
        foreach (var key in keys) target.CopyFromSerializedProperty(draft.FindProperty(key));
        target.ApplyModifiedProperties();
        AssetDatabase.SaveAssetIfDirty(target.targetObject);
    }

    void OnGUI()
    {
        NineStudio.Head(7);
        if (!art || !balance || !draftArt || !draftBalance)
        {
            EditorGUILayout.HelpBox("缺少 CasinoArt 或 CasinoBalance 配置。",MessageType.Error);
            if (NineStudio.Action("重新载入")) Reload();
            return;
        }
        if (Application.isPlaying)
        {
            GUILayout.Label("扭蛋机 · 实时调参（退出运行前请记录）",EditorStyles.boldLabel);
            using var liveView=new EditorGUILayout.ScrollViewScope(scroll);
            scroll=liveView.scrollPosition;
            tuning.DrawLive();
            return;
        }
        if (SceneManager.GetActiveScene().path!=StagePath)
        {
            if (NineStudio.Action("打开角色工作台场景")) { OpenStage(); GUIUtility.ExitGUI(); }
        }
        else if (stage)
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("聚焦展台",EditorStyles.toolbarButton)) FrameStage();
                if (GUILayout.Button("正面",EditorStyles.toolbarButton)) { stage.spin=false; stage.Rotate(0); }
                stage.spin=GUILayout.Toggle(stage.spin,"自动旋转",EditorStyles.toolbarButton);
                float yaw=GUILayout.HorizontalSlider(stage.angle,0,360,GUILayout.Width(120));
                if (!Mathf.Approximately(yaw,stage.angle)) { stage.spin=false; stage.Rotate(yaw); SceneView.RepaintAll(); }
                GUILayout.Label((stage.source?"模型":"示意灰模")+" · 原高 "+stage.height.ToString("0.00")+" m · 等比展示",EditorStyles.miniLabel);
            }
        }
        using var a = new SerializedObject(draftArt);
        using var b = new SerializedObject(draftBalance);
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox,GUILayout.Width(140)))
            {
                GUILayout.Label("角色库",EditorStyles.boldLabel);
                for (int i=0;i<=Slots.Length;i++)
                {
                    if (i==1 || i==7) GUILayout.Space(10);
                    if (GUILayout.Toggle(index==i,i==Slots.Length?"扭蛋机":Slots[i],EditorStyles.miniButton,GUILayout.Height(27)) && index!=i)
                    {
                        index=i;
                        scroll=Vector2.zero;
                        GUIUtility.ExitGUI();
                    }
                }
            }
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(position.width*.36f)))
            {
                if (!Gacha) DrawModel(a.FindProperty(Models[index]));
                else if (machine)
                {
                    GUILayout.Label("扭蛋机 · Gym 与正式局共用",EditorStyles.boldLabel);
                    DrawPreview(GUILayoutUtility.GetRect(100,Mathf.Clamp(position.height-350,145,440),GUILayout.ExpandWidth(true)),machine.gameObject);
                    if (NineStudio.Action("定位扭蛋机预制体")) Selection.activeObject=machine;
                }
            }
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll=view.scrollPosition;
                if (Gacha) MachinePanel();
                else foreach (int g in index==0 ? new[]{0,1,2,3} : index==8 ? new[]{2} : new[]{index==7?5:4,6})
                {
                    if (!NineStudio.Fold(Titles[g],true)) continue;
                    using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                    for (int j=0;j<Groups[g].Length;j++)
                    {
                        var p=b.FindProperty(Groups[g][j]);
                        EditorGUILayout.PropertyField(p,new GUIContent(Labels[g][j],p.tooltip));
                    }
                }
            }
        }
        a.ApplyModifiedProperties();
        b.ApplyModifiedProperties();
        using var oa = new SerializedObject(originalArt);
        using var ob = new SerializedObject(originalBalance);
        using var liveA = new SerializedObject(art);
        using var liveB = new SerializedObject(balance);
        var models = Changes(oa,a,Models);
        var stats = Changes(ob,b,Stats);
        bool changed=machine && Snapshot(gachaDraft)!=gachaBaseline;
        int count = models.Length+stats.Length+(changed?1:0);
        bool conflict = (changed && gachaBaseline!=Snapshot(new CasinoGachaTuningWindow.Record(machine))) || Changes(oa,liveA,models).Any() || Changes(ob,liveB,stats).Any();
        if (conflict) EditorGUILayout.HelpBox("同一字段已在外部修改，请重新载入后再编辑。",MessageType.Warning);
        GUILayout.FlexibleSpace();
        GUILayout.Label($"待应用  {count} 项    ·    关闭窗口会丢弃草稿，应用后下次开局生效。",EditorStyles.miniLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (NineStudio.Action("重新载入") && (count==0 || EditorUtility.DisplayDialog("重新载入","丢弃所有角色的未应用修改？","丢弃","取消")))
            {
                Reload();
                GUIUtility.ExitGUI();
            }
            using (new EditorGUI.DisabledScope(count==0 || conflict))
                if (NineStudio.PublishButton("应用到共享配置并保存") &&
                    EditorUtility.DisplayDialog("保存角色配置","模型："+string.Join("、",models.Select(k=>Slots[System.Array.IndexOf(Models,k)]))+"\n数值："+stats.Length+" 项。"+(changed?"包含扭蛋机 Transform、交互、抛射与呼吸光。":"")+"将保存所有角色的待应用修改。","应用并保存","取消"))
                {
                    Undo.SetCurrentGroupName("应用角色配置");
                    if (changed) CasinoGachaTuningWindow.Save(gachaDraft);
                    Write(liveA,a,models);
                    Write(liveB,b,stats);
                    CasinoSharedCharacterPreview.Refresh();
                    Reload();
                    GUIUtility.ExitGUI();
                }
            if (NineStudio.Action("打开 Gym 测试") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene("Assets/Scenes/Gym.unity");
                GUIUtility.ExitGUI();
            }
        }
    }

    void DrawModel(SerializedProperty field)
    {
        GUILayout.Label("共享模型 · "+Slots[index],EditorStyles.boldLabel);
        var model = field.objectReferenceValue as GameObject;
        var next = (GameObject)EditorGUILayout.ObjectField(model,typeof(GameObject),false);
        if (next!=model) field.objectReferenceValue=model=next;
        var source=model;
        EditorGUILayout.HelpBox("共享配置用于正式局、Gym 和武器工作台。",MessageType.Info);
        if (source)
        {
            var rect=GUILayoutUtility.GetRect(100,Mathf.Clamp(position.height-350,145,440),GUILayout.ExpandWidth(true));
            DrawPreview(rect,source);
            if (NineStudio.Action("定位预览对象")) { Selection.activeObject=source; EditorGUIUtility.PingObject(source); }
        }
        else EditorGUILayout.HelpBox("共享模型为空。游戏优先查找场景槽位，缺失时使用程序生成的造型。",MessageType.Info);
        if (NineStudio.Tips) EditorGUILayout.HelpBox("拖入模型或 Prefab，脚底为原点，朝向本地 +Z。拖动预览旋转。场景槽位保持原样。",MessageType.None);
    }
}

[CustomEditor(typeof(CasinoCharacterStage))]
sealed class CasinoCharacterStageInspector : Editor
{
    public override void OnInspectorGUI()
    {
        NineStudio.Head(7,true);
        EditorGUILayout.HelpBox("在角色工作台切换角色、调整视角或替换共享模型。展台仅作预览。",MessageType.Info);
        if (NineStudio.Action("打开角色工作台")) CasinoCharacterWorkbench.OpenWindow();
    }
}

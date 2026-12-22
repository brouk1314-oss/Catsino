using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CasinoGachaTuningWindow
{
    const string Key="NineLife.Gacha.Live.v1";
    public static bool HasRecord => SessionState.GetString(Key,"").Length>0;
    CasinoGachaMachine live, trial;

    static CasinoGachaMachine Source
    {
        get
        {
            var settings=Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");
            return settings && settings.exitRoomPrefab ? settings.exitRoomPrefab : Resources.Load<CasinoGachaMachine>("CasinoGachaMachine");
        }
    }
    [MenuItem("Tools/NinelifeCat/工具/扭蛋机运行调参")]
    public static void Open() => Open(null);
    public static void Open(CasinoGachaMachine target)
    {
        CasinoCharacterWorkbench.OpenGacha(target);
    }

    [Serializable]
    public class Pose
    {
        public Vector3 position, scale;
        public Quaternion rotation;
        public Pose(Transform t) { position=t.localPosition; rotation=t.localRotation; scale=t.localScale; }
        public void Apply(Transform t,bool move=true,bool rotate=true)
        {
            if(move) t.localPosition=position;
            if(rotate) t.localRotation=rotation;
            t.localScale=scale;
            if(PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
    }
    // Whitelist scalar settings only. References and transient gameplay state stay on the prefab.
    [Serializable]
    public class Values
    {
        public float wallInset,interactionDistance,shakeDuration,shakeDistance,shakeFrequency,
            flightDuration,launchStagger,arcHeight,orbSpacing,orbForward,orbHeight,
            readyGlow,consumedGlow,breathAmount,breathPeriod,promptHeight;
        public Color glowColor;
        public Vector3 exitOffset,promptOffset;
    }
    [Serializable]
    public class Record
    {
        public Pose model,launch,exit,prompt;
        public Values values;
        public string time,asset;
        public Record(CasinoGachaMachine m)
        {
            model=new Pose(Model(m)); launch=new Pose(m.launchPoint);
            exit=new Pose(m.exitMarker); prompt=new Pose(m.promptRoot);
            values=JsonUtility.FromJson<Values>(JsonUtility.ToJson(m));
            time=DateTime.Now.ToString("HH:mm:ss");
            asset=AssetDatabase.GetAssetPath(Source);
        }
        public void Apply(CasinoGachaMachine m)
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(values),m);
            model.Apply(Model(m)); launch.Apply(m.launchPoint);
            exit.Apply(m.exitMarker,false); prompt.Apply(m.promptRoot,false,false);
            m.RefreshExit(); m.ApplyGlow();
        }
    }
    static Transform Model(CasinoGachaMachine m) => m.machineVisual.Find("Gacha");
    static bool Valid(CasinoGachaMachine m) => m && m.machineVisual && Model(m) && m.launchPoint && m.exitMarker && m.promptRoot;
    public static void Save(Record record)
    {
        string path=AssetDatabase.GetAssetPath(Source);
        if(path!=record.asset || string.IsNullOrEmpty(path)) throw new InvalidOperationException("共享预制体已经变更，请重新记录。");
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var m=root.GetComponent<CasinoGachaMachine>();
            if(!Valid(m)) throw new InvalidOperationException("缺少扭蛋机模型或交互点。");
            record.Apply(m);
            PrefabUtility.SaveAsPrefabAsset(root,path,out bool ok);
            if(!ok) throw new InvalidOperationException("预制体保存失败，记录已保留。");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        SceneView.RepaintAll();
    }

    public void Select(CasinoGachaMachine m) { if (Valid(m) && Application.IsPlaying(m.gameObject)) live=m; }
    public void RemoveTrial()
    {
        if(trial && Application.IsPlaying(trial.gameObject)) UnityEngine.Object.Destroy(trial.gameObject);
        trial=null;
    }
    void Spawn()
    {
        var player=GameObject.Find("只剩一命的猫");
        var cam=Camera.main;
        var anchor=player ? player.transform.position : Vector3.zero;
        Vector3 facing=cam ? Vector3.ProjectOnPlane(-cam.transform.forward,Vector3.up).normalized : Vector3.forward;
        if(facing.sqrMagnitude<.1f) facing=Vector3.forward;
        trial=UnityEngine.Object.Instantiate(Source);
        trial.name="扭蛋机 · 临时调参";
        trial.Place(anchor-facing*3,facing,new Vector2(14,14),cam);
        trial.SetAvailable(true);
        trial.ShowPrompt("E",trial.transform.position);
        live=trial;
    }
    static void TransformFields(string label,Transform t,bool move=true,bool rotate=true)
    {
        GUILayout.Label(label,EditorStyles.boldLabel);
        using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUI.BeginChangeCheck();
            var p=move?EditorGUILayout.Vector3Field("局部位置",t.localPosition):t.localPosition;
            var r=rotate?EditorGUILayout.Vector3Field("局部旋转",t.localEulerAngles):t.localEulerAngles;
            var s=EditorGUILayout.Vector3Field("局部缩放",t.localScale);
            if(EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(t,label);
                if(move)t.localPosition=p;
                if(rotate)t.localEulerAngles=r;
                t.localScale=s;
            }
            if(GUILayout.Button("在场景中选中")) Selection.activeTransform=t;
        }
    }

    public static Record Recorded => JsonUtility.FromJson<Record>(SessionState.GetString(Key,""));
    public static void Forget() => SessionState.EraseString(Key);

    public void DrawLive()
    {
        bool play=Application.isPlaying;
        if(!Source) {EditorGUILayout.HelpBox("找不到扭蛋机预制体。",MessageType.Error);return;}
        if(play)
        {
            if(!live || !live.isActiveAndEnabled || !Application.IsPlaying(live.gameObject))
                live=UnityEngine.Object.FindObjectsByType<CasinoGachaMachine>(FindObjectsSortMode.None)
                    .FirstOrDefault(m=>Application.IsPlaying(m.gameObject) && m.gameObject.scene==SceneManager.GetActiveScene() && Valid(m));
            if(!trial && GUILayout.Button("在主角附近创建临时测试机")) Spawn();
            if(trial && GUILayout.Button("移除临时测试机")) {RemoveTrial();live=null;return;}
            if(Valid(live) && NineStudio.Action("记录当前参数（含 Transform）"))
                SessionState.SetString(Key,JsonUtility.ToJson(new Record(live)));
        }
        if(HasRecord)
        {
            var saved=JsonUtility.FromJson<Record>(SessionState.GetString(Key,""));
            GUILayout.Label("已记录 "+saved.time+" · 本次 Unity 会话有效",EditorStyles.boldLabel);
            GUILayout.Label("模型位置 "+saved.model.position+"   缩放 "+saved.model.scale,EditorStyles.wordWrappedMiniLabel);
            if(play && Valid(live) && GUILayout.Button("将记录恢复到当前实例")) saved.Apply(live);
        }
        var m=live;
        if(!Valid(m)) {EditorGUILayout.HelpBox("等待出口房生成，或创建临时测试机。",MessageType.Info);return;}
        GUILayout.Label(m.name,EditorStyles.boldLabel);
        TransformFields("模型 · Gacha",Model(m));
        TransformFields("扭蛋发射点",m.launchPoint);
        using var data=new SerializedObject(m);
        void Field(string name,string label) => EditorGUILayout.PropertyField(data.FindProperty(name),new GUIContent(label));
        GUILayout.Label("交互与出口",EditorStyles.boldLabel);
        Field("interactionDistance","交互距离"); Field("wallInset","出口离墙距离"); Field("exitOffset","出口局部偏移");
        TransformFields("出口标记",m.exitMarker,false);
        Field("promptHeight","提示高度"); Field("promptOffset","提示局部偏移");
        TransformFields("提示 · 自动朝向相机",m.promptRoot,false,false);
        GUILayout.Label("摇晃与抛射",EditorStyles.boldLabel);
        Field("shakeDuration","摇晃时长"); Field("shakeDistance","摇晃幅度"); Field("shakeFrequency","摇晃频率");
        Field("flightDuration","飞行时长"); Field("launchStagger","发射间隔"); Field("arcHeight","抛射高度");
        Field("orbSpacing","奖励间距"); Field("orbForward","前方距离"); Field("orbHeight","悬浮高度");
        GUILayout.Label("玻璃罩呼吸光",EditorStyles.boldLabel);
        Field("glowColor","颜色"); Field("readyGlow","基础亮度"); Field("breathAmount","幅度");
        Field("breathPeriod","周期（秒）"); Field("consumedGlow","领取后亮度");
        if(data.ApplyModifiedProperties())
        {
            m.RefreshExit();m.ApplyGlow();
            if(trial && trial==m) m.ShowPrompt("E",m.transform.position);
        }
    }
}

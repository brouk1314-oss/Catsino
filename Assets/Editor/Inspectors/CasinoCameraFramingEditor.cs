using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CasinoCameraFraming))]
sealed class CasinoCameraFramingEditor : Editor
{
    bool combatPreview;
    void Field(string key, string label)
    {
        EditorGUILayout.PropertyField(serializedObject.FindProperty(key), new GUIContent(label));
    }

    public override void OnInspectorGUI()
    {
        var f = (CasinoCameraFraming)target;
        var cam = f.GetComponent<Camera>();
        string key = "NineCamera." + f.gameObject.scene.path + "/" + f.name;
        serializedObject.Update();
        EditorGUILayout.LabelField("跟随与构图", EditorStyles.boldLabel);
        Field("focusOffset","跟随点偏移 XYZ");
        Field("followTargetHeight","跟随高度");
        Field("orbitAngles","绕跟随点旋转 XYZ");
        Field("cameraDistance","镜头距离");
        Field("zoomScale","整体放大倍率");
        EditorGUILayout.LabelField("探索与战斗", EditorStyles.boldLabel);
        Field("explorationSize","非战斗视野半高");
        Field("combatSize","战斗视野半高");
        Field("zoomDuration","切换时间（秒）");
        EditorGUILayout.HelpBox("偏移沿世界坐标。倍率越大画面越近，半高越大视野越广。增大镜头距离可减弱近大远小。",MessageType.Info);
        bool preview = serializedObject.ApplyModifiedProperties();
        if (!Application.isPlaying)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("预览非战斗")) { combatPreview = false; preview = true; }
                if (GUILayout.Button("预览战斗")) { combatPreview = true; preview = true; }
            }
        }
        EditorGUILayout.LabelField(cam.orthographic ? "当前正交大小" : "当前透视视角", cam.orthographic ? cam.orthographicSize.ToString("F2") : cam.fieldOfView.ToString("F2") + "°");
        if (GUILayout.Button("记录当前参数"))
            SessionState.SetString(key,JsonUtility.ToJson(f));
        var saved = SessionState.GetString(key,"");
        if (saved.Length > 0)
        {
            EditorGUILayout.HelpBox("已记录。退出运行后可应用，关闭编辑器前有效。",MessageType.Info);
            if (!Application.isPlaying && GUILayout.Button("应用记录到场景组件"))
            {
                Undo.RecordObject(f,"应用相机记录");
                JsonUtility.FromJsonOverwrite(saved,f);
                EditorUtility.SetDirty(f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(f);
                combatPreview = false;
                preview = true;
            }
        }
        if (preview && !Application.isPlaying)
        {
            Undo.RecordObjects(new Object[]{cam,f.transform},"预览镜头");
            f.Preview(combatPreview);
            SceneView.RepaintAll();
        }
    }
}
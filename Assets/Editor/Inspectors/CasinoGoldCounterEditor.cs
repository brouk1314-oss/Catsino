using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(CasinoGoldCounter))]
public sealed class CasinoGoldCounterEditor : Editor
{
    double lastTime;
    void OnEnable(){lastTime=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
    void OnDisable(){EditorApplication.update-=Tick;if(target is CasinoGoldCounter c&&!Application.IsPlaying(c.gameObject))c.ResetPulse();}
    void Tick()
    {
        double now=EditorApplication.timeSinceStartup;float dt=(float)(now-lastTime);lastTime=now;
        if(target is CasinoGoldCounter c&&!Application.IsPlaying(c.gameObject)&&c.PreviewAnimating)
        {c.StepEditorPreview(dt);SceneView.RepaintAll();EditorApplication.QueuePlayerLoopUpdate();Repaint();}
    }
    public override void OnInspectorGUI()
    {
        var counter=(CasinoGoldCounter)target;
        EditorGUILayout.HelpBox("用 Rect Transform 调整位置、锚点和尺寸；下方调整外观与 Q 弹。预览不会修改游戏金币。",MessageType.Info);
        EditorGUI.BeginChangeCheck();DrawDefaultInspector();
        if(EditorGUI.EndChangeCheck())
        {
            Undo.RegisterFullObjectHierarchyUndo(counter.gameObject,"调整金币 UI");
            counter.ApplyAppearance();
            foreach(var component in counter.GetComponentsInChildren<Component>(true))
            {
                EditorUtility.SetDirty(component);
                if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
            SceneView.RepaintAll();EditorApplication.QueuePlayerLoopUpdate();
        }
        if(!counter.HasVisuals&&GUILayout.Button("创建金币 UI 子对象"))
        {Undo.RegisterFullObjectHierarchyUndo(counter.gameObject,"创建金币 UI");counter.BuildVisuals();}
        using(new EditorGUI.DisabledScope(!counter.HasVisuals))
        {
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("预览拾取 Q 弹")){counter.PreviewPickup();lastTime=EditorApplication.timeSinceStartup;}
            if(GUILayout.Button("重置预览")){counter.ResetPulse();SceneView.RepaintAll();}
            EditorGUILayout.EndHorizontal();
        }
        bool sharedInstance=PrefabUtility.IsPartOfPrefabInstance(counter.gameObject)&&
            PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(counter.gameObject)==CasinoGoldUiWorkshop.PrefabPath;
        using(new EditorGUI.DisabledScope(!sharedInstance||Application.IsPlaying(counter.gameObject)))
        {
            if(NineStudio.PublishButton("应用到共用 Prefab（正式游戏同步）"))
            {
                CasinoUiWorkshopEditor.SaveGold(counter);
            }
        }
    }
}

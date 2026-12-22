using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(CasinoUiWorkshop))]
public sealed class CasinoUiWorkshopInspector : Editor
{
    public override void OnInspectorGUI()=>DrawStudio(false);
    internal void DrawStudio(bool panel)
    {
        if(!panel)NineStudio.Head(3,true);
        var workshop=(CasinoUiWorkshop)target;
        if(NineStudio.Tips)EditorGUILayout.HelpBox("在 Scene / Hierarchy 选择任意 UI，用 Rect Transform 改布局，用 Image / Text / 对应脚本改美术和动画。保存按钮会同步到正式游戏。窗口在选择子对象后仍可使用。",MessageType.Info);
        if(NineStudio.Fold("预览参数与引用",!panel)){
        EditorGUI.BeginChangeCheck();serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("view"),new GUIContent("当前页面"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("showHudBehindPanels"),new GUIContent("保留底层 HUD"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("healthFraction"),new GUIContent("生命比例"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maximumHealth"),new GUIContent("生命上限"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewGold"),new GUIContent("预览金币"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("mapSeed"),new GUIContent("地图种子"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewRouteTier"),new GUIContent("路线层级"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("weaponEnergy"),new GUIContent("能量"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("selectedWeapon"),new GUIContent("当前选择"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewStatusCount"),new GUIContent("状态数量"),true);
        if(NineStudio.Fold("界面预览与高级引用")){
        EditorGUILayout.PropertyField(serializedObject.FindProperty("interfaceView"),new GUIContent("界面根节点"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("settings"),new GUIContent("全局设置"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("gold"),new GUIContent("金币组件"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("damageRoot"),new GUIContent("伤害根节点"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("normalDamage"),new GUIContent("普通伤害"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("criticalDamage"),new GUIContent("暴击伤害"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("lowPowerDamage"),new GUIContent("低能量伤害"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("relicChest"),new GUIContent("遗物宝箱"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewRelic"),new GUIContent("预览遗物"),true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("previewRelicTooltip"),new GUIContent("显示遗物提示"),true);
        }
        serializedObject.ApplyModifiedProperties();
        if(EditorGUI.EndChangeCheck())workshop.Refresh();
        }
        if(!panel)return;
        EditorGUILayout.BeginHorizontal();
        if(NineStudio.Action("刷新界面"))workshop.Refresh();
        if(NineStudio.Action("选中当前面板"))Selection.activeGameObject=workshop.CurrentPanel;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        if(NineStudio.Action("战斗 HUD")&&workshop.Hud)Selection.activeGameObject=workshop.Hud.gameObject;
        if(NineStudio.Action("金币")&&workshop.gold)Selection.activeGameObject=workshop.gold.gameObject;
        if(NineStudio.Action("全局 UI 设置")&&workshop.settings)Selection.activeGameObject=workshop.settings.gameObject;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        if(NineStudio.Action("播放当前动画"))workshop.PlayAnimation();
        if(NineStudio.Action("停止并还原")){workshop.StopAnimation();workshop.Refresh();}
        EditorGUILayout.EndHorizontal();
        if(NineStudio.Action("选择当前动画参数"))
        {
            Object component=workshop.view==CasinoUiWorkshop.View.RoomClear?(Object)workshop.Banner:
                workshop.view==CasinoUiWorkshop.View.LowPower?workshop.Warning:
                workshop.view==CasinoUiWorkshop.View.HUD?workshop.gold:
                workshop.view==CasinoUiWorkshop.View.DamageNumbers?workshop.settings:
                workshop.CurrentPanel?workshop.CurrentPanel.GetComponent<CasinoUiPanelMotion>():null;
            if(component){Selection.activeObject=component;EditorGUIUtility.PingObject(component);}
        }
        if(workshop.view==CasinoUiWorkshop.View.RelicChest)
            using(new EditorGUI.DisabledScope(Application.isPlaying))
                if(NineStudio.PublishButton("保存遗物宝箱到游戏")){CasinoUiWorkshopEditor.SaveRelicChest(workshop);workshop.Refresh();UnityEditor.SceneManagement.EditorSceneManager.SaveScene(workshop.gameObject.scene);}
        using(new EditorGUI.DisabledScope(Application.isPlaying))
            if(NineStudio.PublishButton("保存全部 UI 到正式游戏"))CasinoUiWorkshopEditor.SaveAll(workshop);
    }
}

public static class CasinoUiWorkshopWindow
{
    
    public static void ShowWindow()=>CasinoUiWorkbenchWindow.OpenWindow();
}

[InitializeOnLoad]
public static class CasinoUiWorkshopPreviewDriver
{
    static double last;
    static CasinoUiWorkshopPreviewDriver(){last=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}
    static void Tick()
    {
        double now=EditorApplication.timeSinceStartup;float dt=(float)(now-last);last=now;
        if(Application.isPlaying)return;
        bool changed=false;
        foreach(var workshop in Object.FindObjectsByType<CasinoUiWorkshop>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
            if(workshop.Animating){workshop.Advance(dt);changed=true;}
        if(changed){SceneView.RepaintAll();EditorApplication.QueuePlayerLoopUpdate();}
    }
}

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CasinoGymTuning))]
sealed class CasinoGymTuningEditor : Editor
{
    Editor balanceEditor;
    Editor runEditor;

    public override void OnInspectorGUI()
    {
        var dungeon=Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");
        if(dungeon)
        {
            EditorGUILayout.LabelField("关卡地牢 · 正式局共享",EditorStyles.boldLabel);
            var dungeonData=new SerializedObject(dungeon);
            var property=dungeonData.GetIterator();bool children=true;
            while(property.NextVisible(children)){children=false;if(property.name!="m_Script")EditorGUILayout.PropertyField(property,true);}
            dungeonData.ApplyModifiedProperties();
            if(NineStudio.PublishButton("保存地牢拼接配置"))AssetDatabase.SaveAssetIfDirty(dungeon);
        }
        DrawDefaultInspector();
        var balance = Resources.Load<CasinoBalance>(CasinoBalance.ResourceName);
        if (!balance)
        {
            EditorGUILayout.HelpBox("找不到共用数值配置 CasinoBalance。", MessageType.Error);
            return;
        }
        EditorGUILayout.HelpBox("展开「正式局逐层刷怪」可按楼层编辑敌人。修改在下一次进房生成时生效。Gym 测试台仍可独立指定对手。", MessageType.Info);
        CreateCachedEditor(balance, null, ref balanceEditor);
        balanceEditor.OnInspectorGUI();
        if (NineStudio.PublishButton("保存共用数值")) AssetDatabase.SaveAssetIfDirty(balance);
        var runSettings = Resources.Load<CasinoRunSettings>("CasinoRunSettings");
        if (runSettings)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("V0.3 地图、经济、老虎机与局外成长", EditorStyles.boldLabel);
            CreateCachedEditor(runSettings, null, ref runEditor);
            runEditor.OnInspectorGUI();
            if (NineStudio.PublishButton("保存 V0.3 配置")) AssetDatabase.SaveAssetIfDirty(runSettings);
        }
    }

    void OnDisable()
    {
        if (balanceEditor) DestroyImmediate(balanceEditor);
        if (runEditor) DestroyImmediate(runEditor);
    }
}

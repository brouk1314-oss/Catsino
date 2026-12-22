using UnityEditor;
using UnityEngine;

abstract class CasinoSharedGachaEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var component=(Component)target;
        if(component is CasinoGachaMachine machine && GUILayout.Button("扭蛋机 · Transform 与运行调参 / 应用记录"))
            CasinoGachaTuningWindow.Open(machine);
        var source=!Application.isPlaying?PrefabUtility.GetCorrespondingObjectFromSource(component):null;
        if(!source){DrawDefaultInspector();return;}
        EditorGUILayout.HelpBox("这里直接编辑共享预制体参数，正式游戏下一次生成时也会使用这些数值。模型、文字排版与材质可通过下方按钮打开预制体编辑。",MessageType.Info);
        var data=new SerializedObject(source);data.Update();
        var property=data.GetIterator();bool children=true;
        while(property.NextVisible(children))
        {children=false;if(property.name!="m_Script")EditorGUILayout.PropertyField(property,true);}
        if(data.ApplyModifiedProperties())PrefabUtility.SavePrefabAsset(source.gameObject.transform.root.gameObject);
        if(GUILayout.Button("打开共享预制体 · 模型、字体与材质"))AssetDatabase.OpenAsset(source.gameObject.transform.root.gameObject);
    }
}

[CustomEditor(typeof(CasinoGachaMachine))]
sealed class CasinoGachaMachineEditor : CasinoSharedGachaEditor {}

[CustomEditor(typeof(CasinoGachaOrb))]
sealed class CasinoGachaOrbEditor : CasinoSharedGachaEditor {}

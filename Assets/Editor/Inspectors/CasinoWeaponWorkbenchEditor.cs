using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CasinoWeaponWorkbench))]
sealed class CasinoWeaponWorkbenchEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var workbench = (CasinoWeaponWorkbench)target;
        EditorGUILayout.LabelField(workbench.WeaponName, EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("此处编辑正式局与 Gym 共用的武器。Tags 可多选，Mechanics 可调整该武器使用的行为参数。手持模型使用 Prefab，动画控制器通过普攻和特殊攻击 Trigger 播放。", MessageType.Info);
        var balance = Resources.Load<CasinoBalance>(CasinoBalance.ResourceName);
        if (!balance) return;
        var data = new SerializedObject(balance);
        SerializedProperty list = data.FindProperty("weapons");
        SerializedProperty weapon = null;
        for (int i = 0; i < list.arraySize; i++)
        {
            var entry = list.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("weapon").stringValue != workbench.WeaponName) continue;
            weapon = entry;
            break;
        }
        if (weapon == null)
        {
            EditorGUILayout.HelpBox("共享数值中找不到这把武器。", MessageType.Warning);
            return;
        }

        var iterator = weapon.Copy();
        var end = weapon.GetEndProperty();
        bool enterChildren = true;
        while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
        {
            enterChildren = false;
            if (iterator.name != "weapon") EditorGUILayout.PropertyField(iterator, true);
        }
        data.ApplyModifiedProperties();
        if (NineStudio.PublishButton("保存共享武器设置")) AssetDatabase.SaveAssetIfDirty(balance);

        var model = weapon.FindPropertyRelative("heldModel").objectReferenceValue as GameObject;
        if (model && GUILayout.Button("打开手持模型资源")) AssetDatabase.OpenAsset(model);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("同步 Gym 模型陈列")) SyncPreview(workbench, model);
    }

    static void SyncPreview(CasinoWeaponWorkbench workbench, GameObject model)
    {
        Transform station = workbench.transform;
        GameObject previous = station.childCount == 1 ? station.GetChild(0).gameObject : null;
        if (station.childCount > 1 || (previous && !PrefabUtility.IsAnyPrefabInstanceRoot(previous)))
        {
            EditorUtility.DisplayDialog("无法同步陈列", "这个节点含有额外场景对象。请先整理预览节点，再同步模型。", "好的");
            return;
        }
        if (previous && PrefabUtility.GetCorrespondingObjectFromSource(previous) == model) return;
        GameObject instance = model ? PrefabUtility.InstantiatePrefab(model, station) as GameObject : null;
        if (model && !instance) return;
        if (instance)
        {
            Undo.RegisterCreatedObjectUndo(instance, "同步武器陈列");
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
        }
        if (previous) Undo.DestroyObjectImmediate(previous);
    }
}

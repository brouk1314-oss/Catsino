using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CasinoChoiceCanvas))]
sealed class CasinoChoiceCanvasEditor : Editor
{
    int previewIndex;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty panels = serializedObject.FindProperty("panels");
        if (panels.arraySize > 0)
        {
            var roots = new GameObject[panels.arraySize];
            var names = new string[roots.Length];
            for (int i = 0; i < roots.Length; i++)
            {
                SerializedProperty panel = panels.GetArrayElementAtIndex(i);
                roots[i] = panel.FindPropertyRelative("root").objectReferenceValue as GameObject;
                names[i] = roots[i] ? roots[i].name : panel.FindPropertyRelative("key").stringValue;
            }
            previewIndex = EditorGUILayout.Popup("预览面板", Mathf.Clamp(previewIndex, 0, roots.Length - 1), names);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("在编辑模式显示此面板"))
                {
                    foreach (GameObject root in roots)
                    {
                        if (!root) continue;
                        bool visible = root == roots[previewIndex];
                        if (root.activeSelf == visible) continue;
                        Undo.RecordObject(root, "切换赌场选择界面预览");
                        root.SetActive(visible);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(root);
                    }
                    UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                }
            }
        }
        DrawDefaultInspector();
    }
}

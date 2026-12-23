using UnityEditor;
using System.Linq;
using UnityEngine;

[CustomEditor(typeof(CasinoBreakable))]
public sealed class CasinoBreakableInspector : Editor
{
    readonly System.Collections.Generic.HashSet<string> editedFields = new System.Collections.Generic.HashSet<string>();
    SerializedProperty Field(string name) { return serializedObject.FindProperty(name); }
    void Draw(string name, string label, string hint = null)
    {
        var field=Field(name);
        if(field==null)return;
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.PropertyField(field,new GUIContent(label,hint));
        if(EditorGUI.EndChangeCheck())editedFields.Add(name);
    }
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.LabelField("破碎效果",EditorStyles.boldLabel);
        Draw("severity","破碎强度","控制碎块受力与飞散程度");
        Draw("fragmentsPerSquareUnit","每单位面积碎片倍率","按根物件碰撞箱表面积 × 此数值计算；默认 0.8");
        Draw("minimumFragments","最少碎片数");
        Draw("maximumFragments","最多碎片数");
        Draw("fragmentSizeVariation","碎块大小随机度","按碰撞箱尺寸计算基准大小，再随机分配各碎块尺寸");
        Draw("fragmentSpawnGap","碎块生成间隔","碎块刚生成时表面之间的最小间距，单位为世界坐标；0 表示沿用原来的随机摆放");
        Draw("directionalSpeed","受击方向速度");
        Draw("scatterSpeed","随机散射速度");
        Draw("upwardSpeed","上抛速度");
        Draw("fragmentMotionSpeedMultiplier","碎块运动速度倍率","控制每个立方体飞出时的初速度；1 为原速度");
        Draw("spinDegreesPerSecond","碎块旋转速度","每秒旋转的角度，单位为度");
        EditorGUILayout.PropertyField(Field("fragmentMaterials"),
            new GUIContent("碎块材质列表","可添加多个材质；碎块随机展示列表中的材质。留空时使用物件默认材质。"), true);
        Draw("fragmentTextureZoom","UV 放大倍数","越大，碎块每个面显示的贴图区域越小");
        Draw("fragmentTextureCenter","UV 取样中心","0 到 1 的贴图坐标；随机偏移从这里出发");
        Draw("fragmentTextureDirectionMin","随机方向起始角度");
        Draw("fragmentTextureDirectionMax","随机方向结束角度");
        Draw("fragmentTextureRandomOffsetMin","最小偏移比例");
        Draw("fragmentTextureRandomOffset","最大偏移比例","以当前方向到贴图边界的距离为 1");
        Draw("fragmentLifetime","碎块存留时间");
        Draw("fadeTime","渐隐时间","碎块在存留时间的最后这段时间逐渐变透明");
        Draw("bounce","弹跳系数");
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("交互与资源",EditorStyles.boldLabel);
        Draw("blockMovement","阻挡移动");
        Draw("hitsToBreak","击打次数","玩家命中达到此次数才会破碎，默认一次。");
        EditorGUI.BeginDisabledGroup(true);
        Draw("fragmentPrefab","自定义碎块预制体（已停用）","碎片现在统一生成为立方体，保留旧引用供以后使用");
        EditorGUI.EndDisabledGroup();
        Draw("visualRoot","外观根节点","留空时读取整个物件");
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.Space();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("批量同步当前数值", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("只同步本次在此面板修改过的数值和开关；未修改的字段保留各预制体与场景物件原值。", MessageType.Info);
        EditorGUILayout.LabelField("待应用字段："+editedFields.Count);
        if (NineStudio.PublishButton("数值应用到所有预制体"))
        {
            var source = target as CasinoBreakable;
            string result = CasinoBreakableDefaultsBatch.ApplyCurrentValuesToAll(source, editedFields);
            if(editedFields.Count>0)editedFields.Clear();
            Debug.Log(result);
            EditorUtility.DisplayDialog("批量同步完成", result, "确定");
            serializedObject.Update();
        }
        EditorGUILayout.Space();
        if(GUILayout.Button("根据模型调整受击碰撞箱"))
        {
            foreach(var targetObject in targets)
            {
                var item=(CasinoBreakable)targetObject;
                Undo.RecordObject(item.GetComponent<BoxCollider>(),"调整破碎物件碰撞箱");
                item.FitColliderToVisuals();
                EditorUtility.SetDirty(item.GetComponent<BoxCollider>());
            }
        }
    }
}


public static class CasinoBreakableDefaultsBatch
{
    static readonly System.Reflection.FieldInfo[] ValueFields =
        typeof(CasinoBreakable).GetFields(System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Where(field => !field.IsStatic && !field.IsInitOnly && field.FieldType.IsValueType &&
                (field.IsPublic || System.Attribute.IsDefined(field, typeof(SerializeField))))
            .ToArray();

    public static int CopyValues(CasinoBreakable defaults, CasinoBreakable target, System.Collections.Generic.ISet<string> fields = null)
    {
        int changed = 0;
        foreach (var field in ValueFields)
        {
            if(fields!=null&&!fields.Contains(field.Name))continue;
            var value = field.GetValue(defaults);
            if (object.Equals(value, field.GetValue(target))) continue;
            field.SetValue(target, value);
            changed++;
        }
        if (changed > 0) EditorUtility.SetDirty(target);
        return changed;
    }

public static string ApplyToPrefabs(CasinoBreakable source, System.Collections.Generic.ISet<string> fields)
    {
        if (!source) return "没有可同步的数值。";
        int inspected = 0, changedPrefabs = 0, changedComponents = 0, failed = 0;
        try
        {
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            for (int index = 0; index < guids.Length; index++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[index]);
                if (!path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase) ||
                    path == "Assets/Resources/CasinoBreakableDefaults.prefab") continue;
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset || asset.GetComponentsInChildren<CasinoBreakable>(true).Length == 0) continue;
                inspected++;
                EditorUtility.DisplayProgressBar("同步破碎组件当前数值", path, (index + 1f) / guids.Length);
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    int changed = 0;
                    foreach (var component in root.GetComponentsInChildren<CasinoBreakable>(true))
                        if (CopyValues(source, component, fields) > 0) { changed++; changedComponents++; }
                    if (changed > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        changedPrefabs++;
                    }
                }
                catch (System.Exception error)
                {
                    failed++;
                    Debug.LogError("破碎组件批量更新失败: " + path + "\n" + error);
                }
                finally
                {
                    if (root) PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
        return "预制体：检查 " + inspected + " 个，更新 " + changedPrefabs +
            " 个中的 " + changedComponents + " 个组件，失败 " + failed + " 个。";
    }

public static string ApplyToScenes(CasinoBreakable source, System.Collections.Generic.ISet<string> fields)
    {
        int inspected = 0, changedScenes = 0, changedComponents = 0, failed = 0, unsaved = 0;
        var guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
        for (int index = 0; index < guids.Length; index++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[index]);
            if (!path.StartsWith("Assets/", System.StringComparison.Ordinal) ||
                !path.EndsWith(".unity", System.StringComparison.OrdinalIgnoreCase)) continue;
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            bool wasDirty = wasLoaded && scene.isDirty;
            try
            {
                if (!wasLoaded)
                    scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path,
                        UnityEditor.SceneManagement.OpenSceneMode.Additive);
                inspected++;
                int changed = 0;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var component in root.GetComponentsInChildren<CasinoBreakable>(true))
                    {
                        Undo.RecordObject(component, "同步破碎组件当前数值");
                        if (CopyValues(source, component, fields) == 0) continue;
                        if (PrefabUtility.IsPartOfPrefabInstance(component))
                            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                        changed++;
                    }
                if (changed > 0)
                {
                    changedScenes++;
                    changedComponents += changed;
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                    if (wasDirty) unsaved++;
                    else UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                }
            }
            catch (System.Exception error)
            {
                failed++;
                Debug.LogError("破碎场景数值同步失败: " + path + "\n" + error);
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }
        return "场景：检查 " + inspected + " 个，更新 " + changedScenes +
            " 个中的 " + changedComponents + " 个组件，失败 " + failed +
            " 个" + (unsaved > 0 ? "；" + unsaved + " 个场景原有未保存修改，请在编辑器中保存" : "") + "。";
    }



public static string ApplyCurrentValuesToAll(CasinoBreakable source, System.Collections.Generic.ISet<string> fields)
    {
        if (!source) return "未选中可破碎物件组件。";
        if(fields==null||fields.Count==0)return "没有在此面板修改的数值，未应用任何更改。";
        var templateObject = new GameObject("CasinoBreakable Defaults");
        try
        {
            var snapshot = templateObject.AddComponent<CasinoBreakable>();
            CopyValues(source, snapshot, fields);
            const string folder = "Assets/Resources";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "Resources");
            const string presetPath = "Assets/Resources/CasinoBreakableDefaults.prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(presetPath);
            if(existing){
                var existingBreakable=existing.GetComponent<CasinoBreakable>();
                if(existingBreakable)CopyValues(existingBreakable,snapshot);
                CopyValues(source,snapshot,fields);
            }
            PrefabUtility.SaveAsPrefabAsset(templateObject, presetPath);
            string prefabs = ApplyToPrefabs(snapshot,fields);
            string scenes = ApplyToScenes(snapshot,fields);
            AssetDatabase.SaveAssets();
            return "已将当前数值保存为新组件默认值。" + prefabs + scenes;
        }
        finally
        {
            Object.DestroyImmediate(templateObject);
        }
    }
}

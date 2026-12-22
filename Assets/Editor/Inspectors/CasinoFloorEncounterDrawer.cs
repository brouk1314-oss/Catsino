using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(CasinoBalance.FloorEncounter))]
sealed class CasinoFloorEncounterDrawer : PropertyDrawer
{
    static readonly (string field, GUIContent label)[] Fields =
    {
        ("enemyCount", new GUIContent("敌人数量", "普通战斗房生成的总数。")),
        ("extraEnemies", new GUIContent("强敌／加注额外数量", "进入强敌房或在事件中加注时，额外生成的敌人数。")),
        ("spawnMode", new GUIContent("生成方式", "按名单顺序时，名单用完会从头循环。")),
        ("enemies", new GUIContent("敌人名单", "随机抽取时，重复加入同一类型可以提高其权重。留空使用原有怪物池。"))
    };

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = EditorGUIUtility.singleLineHeight;
        if (property.isExpanded)
            foreach (var entry in Fields)
                height += EditorGUIUtility.standardVerticalSpacing +
                    EditorGUI.GetPropertyHeight(property.FindPropertyRelative(entry.field), entry.label, true);
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        string path = property.propertyPath;
        int bracket = path.LastIndexOf('[');
        if (bracket >= 0 && path.EndsWith("]") && int.TryParse(path.Substring(bracket + 1, path.Length - bracket - 2), out int index))
            label = new GUIContent("第 " + (index + 1) + " 层");
        EditorGUI.BeginProperty(position, label, property);
        property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, label, true);
        if (property.isExpanded)
        {
            using (new EditorGUI.IndentLevelScope())
                foreach (var entry in Fields)
                {
                    var field = property.FindPropertyRelative(entry.field);
                    row.y += row.height + EditorGUIUtility.standardVerticalSpacing;
                    row.height = EditorGUI.GetPropertyHeight(field, entry.label, true);
                    EditorGUI.PropertyField(row, field, entry.label, true);
                }
        }
        EditorGUI.EndProperty();
    }
}

[CustomPropertyDrawer(typeof(CasinoBalance.EnemyEntry))]
sealed class CasinoEnemyEntryDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.PropertyField(position, property.FindPropertyRelative("type"), label);
    }
}

using UnityEditor;
using UnityEngine;

namespace NinelifeCat.EditorTools
{
    [InitializeOnLoad]
    internal static class CatHierarchy
    {
        const string MenuPath = "Tools/NinelifeCat/Hierarchy/启用层级美化";
        const string Key = "NinelifeCat.Hierarchy.Enabled";
        static bool enabled = EditorPrefs.GetBool(Key, true);
        static readonly GUIContent Label = new GUIContent();
        static readonly Color[] Palette = {
            new Color(.59f,.72f,.87f), new Color(.40f,.85f,.73f),
            new Color(.99f,.73f,.44f), new Color(.81f,.64f,.99f),
            new Color(.99f,.54f,.56f), new Color(.99f,.85f,.44f)
        };
        // Seven-pixel glyphs: masonry, folder, pin, camera, character, sun.
        static readonly int[,] Glyphs = {
            {0,119,119,0,93,93,0}, {48,120,127,127,127,127,0},
            {28,62,54,62,28,8,8}, {0,120,123,127,123,120,0},
            {28,28,8,62,8,20,34}, {8,42,28,119,28,42,8}
        };
        static CatHierarchy()
        {
            EditorApplication.hierarchyWindowItemOnGUI += Draw;
            EditorApplication.delayCall += EditorApplication.RepaintHierarchyWindow;
        }

        [MenuItem(MenuPath)]
        static void Toggle()
        {
            SetEnabled(!enabled);
        }

        internal static bool Enabled => enabled;
        internal static void SetEnabled(bool value)
        {
            if (enabled == value) return;
            enabled = value;
            EditorPrefs.SetBool(Key, enabled);
            EditorApplication.RepaintHierarchyWindow();
        }

        [MenuItem(MenuPath, true)]
        static bool Validate()
        {
            Menu.SetChecked(MenuPath, enabled);
            return true;
        }

        static int Category(GameObject obj, string n)
        {
            if (n.Contains("出生点")) return 2;
            if (n.Contains("房间内容") || n.Contains("工作台") || n.Contains("走廊原稿")) return 1;
            if (n.Contains("墙") || n.Contains("地板") || n.Contains("房间结构")) return 0;
            if (obj.TryGetComponent<Light>(out _) || n.Contains("灯光")) return 5;
            if (obj.TryGetComponent<Camera>(out _)) return 3;
            if (n == "玩家" || n == "Player" || obj.TryGetComponent<CharacterController>(out _)) return 4;
            if (n.Contains("地毯预览") || obj.TryGetComponent<Canvas>(out _)) return 3;
            return obj.transform.childCount > 0 ? 1 : -1;
        }

        static void Draw(int id, Rect row)
        {
            if (!enabled || Event.current.type != EventType.Repaint) return;
            var obj = EditorUtility.EntityIdToObject((EntityId)id) as GameObject;
            if (!obj) return;
            var t = obj.transform;
            var n = obj.name;
            int kind = Category(obj, n);
            bool dark = EditorGUIUtility.isProSkin;
            var line = new Color(dark ? 1 : 0, dark ? 1 : 0, dark ? 1 : 0, .14f);
            float x = row.x - 22;
            for (var p = t.parent; NineLifeSettings.Lines && p && x > 30; p = p.parent, x -= 14)
            {
                bool first = p == t.parent;
                bool last = first && t.GetSiblingIndex() == p.childCount - 1;
                EditorGUI.DrawRect(new Rect(x, row.y, 1, last ? row.height / 2 : row.height), line);
                if (first) EditorGUI.DrawRect(new Rect(x, row.center.y, 6, 1), line);
            }
            if (kind < 0) return;
            Color color = NineLifeSettings.Tint(Palette[kind]) * (dark ? 1f : .67f);
            color.a = obj.activeInHierarchy ? 1f : .38f;
            bool header = !t.parent || n.StartsWith("房间") || n.StartsWith("出生点")
                || n.StartsWith("走廊原稿") || n.Contains("地毯预览") || kind == 4 || obj.TryGetComponent<Camera>(out _);
            if (NineLifeSettings.Headers && header && !Selection.Contains(obj))
            {
                var wash = color;
                wash.a *= dark ? .105f : .14f;
                EditorGUI.DrawRect(row, wash);
                EditorGUI.DrawRect(new Rect(row.x, row.y + 2, 2, row.height - 4), color);
            }
            // Leave native icons, labels, prefab arrows and mouse events intact.
            if (!NineLifeSettings.Badges) return;
            Label.text = n;
            if (row.width < 58 + EditorStyles.label.CalcSize(Label).x) return;
            float left = row.xMax - 30;
            float top = row.center.y - 7;
            for (int y = 0; y < 7; y++)
            {
                int bits = Glyphs[kind,y];
                for (int i = 0; i < 7; i++)
                {
                    if ((bits & (64 >> i)) == 0) continue;
                    int start = i;
                    while (i < 6 && (bits & (32 >> i)) != 0) i++;
                    EditorGUI.DrawRect(new Rect(left + start * 2, top + y * 2, (i - start + 1) * 2, 2), color);
                }
            }
        }
    }
}
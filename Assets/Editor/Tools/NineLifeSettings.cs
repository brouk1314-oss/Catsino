using UnityEditor;
using UnityEngine;

namespace NinelifeCat.EditorTools
{
    internal sealed class NineLifeSettings : EditorWindow
    {
        const string Prefix = "NinelifeCat.Style.";
        internal static bool Lines = EditorPrefs.GetBool(Prefix+"Lines",true);
        internal static bool Headers = EditorPrefs.GetBool(Prefix+"Headers",true);
        internal static bool Badges = EditorPrefs.GetBool(Prefix+"Badges",true);
        static int theme = Mathf.Clamp(EditorPrefs.GetInt(Prefix+"Theme",0),0,2);
        static readonly string[] Themes = {"原色","柔和","单色"};
        Vector2 scroll;

        internal static Color Tint(Color c)
        {
            if (theme == 0) return c;
            float g = c.grayscale;
            return Color.Lerp(c,new Color(g,g,g,c.a),theme == 1 ? .48f : 1f);
        }

        [MenuItem("Tools/NinelifeCat/个性化设置",false,1)]
        internal static void Open()
        {
            var w = GetWindow<NineLifeSettings>("NineLife Editor");
            w.minSize = new Vector2(340,500);
            w.Show();
        }

        void OnFocus() => Repaint();
        void OnInspectorUpdate() => Repaint();

        static void Save()
        {
            EditorPrefs.SetInt(Prefix+"Theme",theme);
            EditorPrefs.SetBool(Prefix+"Lines",Lines);
            EditorPrefs.SetBool(Prefix+"Headers",Headers);
            EditorPrefs.SetBool(Prefix+"Badges",Badges);
            EditorApplication.RepaintHierarchyWindow();
            CatProjectFolders.RefreshStyle();
            NineStudio.Save();
            NineLifeToolbar.UpdateStyle();
        }

        static void SwitchAll(bool value)
        {
            CatHierarchy.SetEnabled(value);
            CatProjectFolders.SetEnabled(value);
            NineStudio.Styled=value;
            NineLifeToolbar.Enabled=value;
            NineStudio.Save();
            NineLifeToolbar.UpdateStyle();
        }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            GUILayout.BeginVertical(new GUIStyle {padding = new RectOffset(16,16,14,14)});
            GUILayout.Label("NineLife Editor",new GUIStyle(EditorStyles.boldLabel){fontSize=19},GUILayout.Height(28));
            GUILayout.Label("个性化设置   /   更改即时生效并自动保存",EditorStyles.miniLabel);
            GUILayout.Space(10);
            EditorGUI.BeginChangeCheck();
            theme = GUILayout.Toolbar(theme,Themes,GUILayout.Height(25));
            var strip = GUILayoutUtility.GetRect(0,5,GUILayout.ExpandWidth(true));
            var colors = new[]{new Color(.41f,.82f,.74f),new Color(.51f,.72f,.96f),new Color(.76f,.62f,.94f),new Color(.98f,.65f,.73f),new Color(.97f,.79f,.44f)};
            for(int i=0;i<colors.Length;i++)
                EditorGUI.DrawRect(new Rect(strip.x+i*strip.width/5,strip.y,strip.width/5,5),Tint(colors[i]));
            GUILayout.Space(13);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            CatHierarchy.SetEnabled(EditorGUILayout.ToggleLeft("Hierarchy    层级窗口",CatHierarchy.Enabled,EditorStyles.boldLabel));
            using(new EditorGUI.DisabledScope(!CatHierarchy.Enabled))
            {
                EditorGUI.indentLevel++;
                Lines = EditorGUILayout.ToggleLeft("父子关系辅助线",Lines);
                Headers = EditorGUILayout.ToggleLeft("重要节点背景高亮",Headers);
                Badges = EditorGUILayout.ToggleLeft("右侧分类图标",Badges);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndVertical();
            GUILayout.Space(7);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            CatProjectFolders.SetEnabled(EditorGUILayout.ToggleLeft("Project    文件夹美化",CatProjectFolders.Enabled,EditorStyles.boldLabel));
            GUILayout.Label("按目录分类显示图标，子目录继承父级配色。",EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndVertical();
            GUILayout.Space(7);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            NineLifeToolbar.Enabled=EditorGUILayout.ToggleLeft("Toolbar    顶部快捷工具",NineLifeToolbar.Enabled,EditorStyles.boldLabel);
            using(new EditorGUI.DisabledScope(!NineLifeToolbar.Enabled))
            {
                EditorGUI.indentLevel++;
                NineLifeToolbar.Compact=EditorGUILayout.ToggleLeft("紧凑模式（仅图标）",NineLifeToolbar.Compact);
                NineLifeToolbar.Scenes=EditorGUILayout.ToggleLeft("场景切换菜单",NineLifeToolbar.Scenes);
                NineLifeToolbar.SaveButton=EditorGUILayout.ToggleLeft("保存活动场景",NineLifeToolbar.SaveButton);
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            NineStudio.Styled=EditorGUILayout.ToggleLeft("Studio    工作台配色与图标",NineStudio.Styled,EditorStyles.boldLabel);
            NineStudio.Shortcut=EditorGUILayout.ToggleLeft("顶部工作台菜单",NineStudio.Shortcut);
            NineStudio.Tips=EditorGUILayout.ToggleLeft("展开操作说明",NineStudio.Tips);
            EditorGUILayout.EndVertical();
            if(EditorGUI.EndChangeCheck()) Save();
            GUILayout.Space(15);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("全部启用",GUILayout.Height(26))) SwitchAll(true);
            if(GUILayout.Button("恢复 Unity 原貌",GUILayout.Height(26))) SwitchAll(false);
            GUILayout.EndHorizontal();
            if(GUILayout.Button("重置为 NineLife 默认设置",GUILayout.Height(23)))
            {
                theme=0;
                NineStudio.Shortcut=true;NineStudio.Tips=false;
                NineLifeToolbar.Compact=false;
                NineLifeToolbar.Scenes=NineLifeToolbar.SaveButton=true;
                Lines=Headers=Badges=true;
                SwitchAll(true);
                Save();
            }
            GUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }
    }
}
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace NinelifeCat.EditorTools
{
    [InitializeOnLoad]
    internal static class CatProjectFolders
    {
        const string Path = "Tools/NinelifeCat/Project/启用文件夹美化";
        const string Key = "NinelifeCat.Project.Folders";
        static bool enabled = EditorPrefs.GetBool(Key, true);
        static readonly Dictionary<string,int> Cache = new Dictionary<string,int>();
        static readonly Dictionary<int,Texture2D> Icons = new Dictionary<int,Texture2D>();
        // Each palette entry has a matching seven-column stencil.
        static readonly string[] Colors = {
            "F2C56B","79B9F5","B69AF3","76D6A6","F08785","F4A163","EF9FC6","63D2CB","A0B2C9","9DB5F2"
        };
        static readonly int[,] Marks = {
            {8,28,62,127,62,54,54},
            {0,18,36,65,36,18,0},
            {8,54,65,73,73,54,8},
            {28,62,115,115,127,62,28},
            {64,112,124,127,124,112,64},
            {15,9,9,9,59,123,48},
            {127,65,127,81,81,81,127},
            {127,65,93,85,85,65,127},
            {8,42,62,119,62,42,8},
            {28,54,54,28,62,127,127}
        };

        static CatProjectFolders()
        {
            EditorApplication.projectWindowItemOnGUI += Draw;
            EditorApplication.projectChanged += ResetCache;
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.delayCall += ResetCache;
        }

        static void ResetCache()
        {
            Cache.Clear();
            EditorApplication.RepaintProjectWindow();
        }

        internal static void RefreshStyle()
        {
            Release();
            EditorApplication.RepaintProjectWindow();
        }

        static void Release()
        {
            foreach (var icon in Icons.Values)
                if (icon) Object.DestroyImmediate(icon);
            Icons.Clear();
        }

        [MenuItem(Path)]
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
            if (!enabled) Release();
            ResetCache();
        }

        [MenuItem(Path, true)]
        static bool Validate()
        {
            Menu.SetChecked(Path, enabled);
            return true;
        }

        static int Category(string name)
        {
            if (name == "scenes" || name == "scene" || name == "场景") return 0;
            if (name == "editor" || name == "scripts" || name == "code" || name == "脚本") return 1;
            if (name.Contains("prefab") || name == "预制体") return 2;
            if (name.Contains("material") || name.Contains("shader") || name == "材质") return 3;
            if (name.StartsWith("anim") || name == "动画") return 4;
            if (name == "audio" || name == "sfx" || name == "music" || name == "音频") return 5;
            if ((name == "ui" || name == "casinoui") || name.Contains("icon") || name.Contains("hud")) return 6;
            if (name.Contains("workshop") || name.Contains("rooms") || name.Contains("dungeon") || name.Contains("environment")) return 7;
            if (name == "settings" || name == "tutorialinfo") return 8;
            if (name.Contains("character") || name == "角色") return 9;
            return -1;
        }

        static int Resolve(string path)
        {
            if (!path.StartsWith("Assets/") || !AssetDatabase.IsValidFolder(path)) return -1;
            var parts = path.ToLowerInvariant().Split('/');
            for (int i = parts.Length - 1; i > 0; --i)
            {
                int kind = Category(parts[i]);
                if (kind >= 0) return kind;
            }
            return 2;
        }

        static Texture2D Icon(int kind)
        {
            if (Icons.TryGetValue(kind, out var icon) && icon) return icon;
            ColorUtility.TryParseHtmlString("#" + Colors[kind], out var tint);
            tint = NineLifeSettings.Tint(tint);
            icon = new Texture2D(128,128,TextureFormat.RGBA32,true) {
                hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            var pixels = new Color32[128*128];
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float top = 99 + Mathf.Clamp(60-x,0,14);
                float dx = Mathf.Max(Mathf.Max(10-x,x-117),0);
                float dy = Mathf.Max(Mathf.Max(23-y,y-top+8),0);
                if (dx*dx + dy*dy > 64) continue;
                float shade = y > 89 ? .76f : Mathf.Lerp(.91f,1.08f,(y-15)/74f);
                int col = (x-43)/6, row = (73-y)/6;
                if (x >= 43 && y <= 73 && col < 7 && row < 7 &&
                    (Marks[kind,row] & (64 >> col)) != 0) shade = .34f;
                pixels[y*128+x] = new Color(tint.r*shade,tint.g*shade,tint.b*shade,1);
            }
            icon.SetPixels32(pixels);
            icon.Apply(true,true);
            return Icons[kind] = icon;
        }

        static void Draw(string guid, Rect rect)
        {
            if (!enabled || Event.current.type != EventType.Repaint || string.IsNullOrEmpty(guid)) return;
            if (!Cache.TryGetValue(guid, out var kind))
                Cache[guid] = kind = Resolve(AssetDatabase.GUIDToAssetPath(guid));
            if (kind < 0) return;
            bool grid = rect.height > 22;
            float size = grid ? Mathf.Min(rect.width,rect.height-14) : Mathf.Min(16,rect.height);
            if (size < 8) return;
            float left = grid ? rect.center.x-size/2 : rect.x;
            GUI.DrawTexture(new Rect(left,rect.y,size,size),Icon(kind));
        }
    }
}
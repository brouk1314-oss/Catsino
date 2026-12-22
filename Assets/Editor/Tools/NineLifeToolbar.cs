using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;

namespace NinelifeCat.EditorTools
{
    [InitializeOnLoad]
    internal static class NineLifeToolbar
    {
        const string Path = "NineLife/快捷工具";
        const string Key = "NinelifeCat.Toolbar.";
        internal static bool Enabled = EditorPrefs.GetBool(Key+"Enabled",true);
        internal static bool Compact = EditorPrefs.GetBool(Key+"Compact",false);
        internal static bool Scenes = EditorPrefs.GetBool(Key+"Scenes",true);
        internal static bool SaveButton = EditorPrefs.GetBool(Key+"Save",true);
        static readonly Texture2D[] Icons = new Texture2D[3];
        static readonly string[][] Masks = {
            new[]{"100000001","110000011","111111111","111111111","101111101","101111101","111101111","011111110","001111100"},
            new[]{"000010000","000111000","001111100","011111110","111111111","011111110","011000110","011000110","011000110"},
            new[]{"111111110","110000011","110000011","111111111","111111111","110000011","110111011","110000011","111111111"}
        };
        static NineLifeToolbar()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Release;
            EditorApplication.delayCall += SyncVisibility;
        }
        static void Release()
        {
            foreach(var icon in Icons) if(icon) Object.DestroyImmediate(icon);
        }
        static Texture2D Icon(int index)
        {
            if(!Icons[index])
                Icons[index]=new Texture2D(18,18,TextureFormat.RGBA32,false)
                {hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Point};
            var icon=Icons[index];
            Color color=index==0 ? new Color(.43f,.87f,.76f) : index==1 ? new Color(1,.78f,.42f) : new Color(.55f,.74f,1);
            color=NineLifeSettings.Tint(color);
            if(!EditorGUIUtility.isProSkin) color=Color.Lerp(color,Color.black,.42f);
            for(int y=0;y<18;y++)
                for(int x=0;x<18;x++)
                    icon.SetPixel(x,y,Masks[index][8-y/2][x/2]=='1'?color:Color.clear);
            icon.Apply();
            return icon;
        }

        internal static void UpdateStyle()
        {
            EditorPrefs.SetBool(Key+"Enabled",Enabled);
            EditorPrefs.SetBool(Key+"Compact",Compact);
            EditorPrefs.SetBool(Key+"Scenes",Scenes);
            EditorPrefs.SetBool(Key+"Save",SaveButton);
            MainToolbar.Refresh(Path);
            SyncVisibility();
        }

        // Unity 6.3 stores group visibility separately from each button.
        static void SyncVisibility()
        {
            var lookup = typeof(MainToolbar).GetMethod("TryGetOverlay",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            object[] args = { Path, null };
            if (lookup != null && lookup.Invoke(null,args) is true &&
                args[1] is UnityEditor.Overlays.Overlay group && group.displayed != Enabled)
                group.displayed = Enabled;
        }

        static MainToolbarContent Item(int i,string label,string hint)
            => new MainToolbarContent(Compact ? "" : label,Icon(i),hint);

        [MainToolbarElement(Path,defaultDockPosition=MainToolbarDockPosition.Left,defaultDockIndex=0)]
        static IEnumerable<MainToolbarElement> Create()
        {
            yield return new MainToolbarButton(Item(0,"九命猫","打开 NineLife 个性化设置"),NineLifeSettings.Open){displayed=Enabled};
            yield return new MainToolbarDropdown(new MainToolbarContent(Compact?"":"工作台",EditorGUIUtility.FindTexture("Folder Icon"),"NineLife Studio"),NineStudio.Menu){displayed=Enabled && NineStudio.Shortcut};
            yield return new MainToolbarDropdown(Item(1,"场景","切换 Scenes 目录中的场景"),ShowScenes){displayed=Enabled && Scenes};
            yield return new MainToolbarDropdown(new MainToolbarContent(Compact?"":"工具",EditorGUIUtility.FindTexture("Settings"),"资源、调试与验证"),NineStudio.ToolMenu){displayed=Enabled};
            yield return new MainToolbarButton(Item(2,"保存","保存当前活动场景"),SaveActive){displayed=Enabled && SaveButton};
        }

        static void ShowScenes(Rect anchor)
        {
            var menu=new GenericMenu();
            var paths=new List<string>();
            foreach(var id in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/Scenes"}))
                paths.Add(AssetDatabase.GUIDToAssetPath(id));
            paths.Sort(System.StringComparer.OrdinalIgnoreCase);
            foreach(var path in paths)
            {
                var label=path.Substring("Assets/Scenes/".Length);
                if(new[]{"Room","Corridor","Wall","Breakable","UI","Character","Weapon"}.Any(n=>label==n+"Workshop.unity"))continue;
                var item=new GUIContent(label=="GameScene.unity"?"主游戏":label=="Gym.unity"?"训练场":label.Substring(0,label.Length-6));
                bool current=EditorSceneManager.GetActiveScene().path==path;
                if(current || EditorApplication.isPlayingOrWillChangePlaymode)
                    menu.AddDisabledItem(item,current);
                else menu.AddItem(item,false,()=>{
                    if(!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene(path);
                });
            }
            menu.AddSeparator("");
            NineStudio.AddStages(menu);
            menu.DropDown(anchor);
        }

        static void SaveActive()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage()!=null)
            {
                Debug.Log("请在非运行状态的普通场景中使用快捷保存。");
                return;
            }
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        }
    }
}
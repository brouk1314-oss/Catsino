using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene samples remain intact as fallbacks. Only the editor display follows shared art.
[InitializeOnLoad]
internal static class CasinoSharedCharacterPreview
{
    static readonly List<GameObject> samples = new();
    static readonly List<Renderer> hidden = new();

    static CasinoSharedCharacterPreview()
    {
        AssemblyReloadEvents.beforeAssemblyReload += Clear;
        EditorApplication.quitting += Clear;
        EditorSceneManager.sceneOpened += (scene,_) => { if (!EditorSceneManager.IsPreviewScene(scene)) Refresh(); };
        EditorSceneManager.sceneClosed += _ => Schedule();
        Undo.undoRedoPerformed += Schedule;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state==PlayModeStateChange.ExitingEditMode) Clear();
            if (state==PlayModeStateChange.EnteredEditMode) Schedule();
        };
        Schedule();
    }

    static void Schedule()
    {
        EditorApplication.update -= Once;
        EditorApplication.update += Once;
    }

    static void Once()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= Once;
        Refresh();
    }

    static void Clear()
    {
        foreach (var r in hidden) if (r) r.forceRenderingOff=false;
        hidden.Clear();
        foreach (var go in samples) if (go) Object.DestroyImmediate(go);
        samples.Clear();
    }

    internal static void Refresh()
    {
        Clear();
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var art=Resources.Load<CasinoArt>(CasinoArt.ResourceName);
        if (!art) return;
        using var data=new SerializedObject(art);
        for (int i=0;i<SceneManager.sceneCount;i++)
        {
            var scene=SceneManager.GetSceneAt(i);
            if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) continue;
            var root=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="美术资源（拖入模型或 Prefab）");
            if (!root) continue;
            for (int j=0;j<CasinoCharacterWorkbench.Slots.Length;j++)
            {
                var slot=root.transform.Find(CasinoCharacterWorkbench.Slots[j]);
                var model=data.FindProperty(CasinoCharacterWorkbench.Models[j]).objectReferenceValue as GameObject;
                if (!slot || !model) continue;
                var previous=slot.GetComponentsInChildren<Renderer>(true);
                var clone=Object.Instantiate(model,slot,false);
                samples.Add(clone);
                clone.name="共享预览 · "+model.name;
                foreach (var t in clone.GetComponentsInChildren<Transform>(true))
                    t.gameObject.hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild|HideFlags.HideInHierarchy;
                foreach (var r in previous)
                {
                    if (!r || r.forceRenderingOff) continue;
                    hidden.Add(r);
                    r.forceRenderingOff=true;
                }
            }
        }
        SceneView.RepaintAll();
    }
}

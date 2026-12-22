using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
static class CasinoCorridorWorkshopChecks
{
    const string Folder="output/corridor-workshop";
    static double started=EditorApplication.timeSinceStartup;
    static readonly List<string> errors=new List<string>();
    static CasinoCorridorWorkshopChecks()
    {
        EditorApplication.update+=Poll;
        Application.logMessageReceived+=(message,stack,type)=>
        {if(SessionState.GetBool("CorridorWorkshop.Check",false)&&(type==LogType.Error||type==LogType.Exception||type==LogType.Assert))errors.Add(message);};
    }
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(SessionState.GetBool("CorridorWorkshop.Check",false))
        {
            if(EditorApplication.isPlaying&&EditorApplication.timeSinceStartup-started>4)
            {
                try
                {
                    Require(errors.Count==0,string.Join("\n",errors));
                    var w=CasinoCorridorWorkshopWindow.Workshop;
                    Require(w&&w.Walker,"Runtime walker exists");
                    Require(!w.module.activeSelf&&!w.assemblyPreview.gameObject.activeSelf,"Authoring draft and editor assembly hidden during play");
                    var live=w.transform.Find("当前草稿的正式拼接试走");
                    Require(live,"Production corridor generated from unpublished draft");
                    var group=live.Find("Authored Corridor");
                    float natural=w.moduleLength*w.ActualWidth/w.moduleWidth;
                    int expected=w.preserveModuleProportions?Mathf.CeilToInt(w.testLength/natural-.00001f):Mathf.RoundToInt(w.testLength/w.moduleLength);
                    Require(group&&group.childCount==Mathf.Max(1,expected),"Production repetition count matches module length");
                    Vector3 moved=w.ResolveMove(w.Spawn,new Vector3(0,0,w.testLength*.5f-.8f));
                    Require(moved.z>w.testLength*.5f-1,"Player can traverse the whole repeated corridor");
                    var side=w.ResolveMove(Vector3.zero,Vector3.right*5);
                    Require(side.x>1.3f&&side.x<w.ActualWidth*.5f-.35f,"Authored corridor wall blocks movement");
                    Require(w.GetComponentsInChildren<Light>().Count(l=>l.type==LightType.Directional)==1,"One shared global light during play");
                    Capture(w.previewCamera,"play.png");
                    SessionState.SetBool("CorridorWorkshop.CheckPassed",true);
                }
                catch(Exception error){Fail(error);}
                EditorApplication.isPlaying=false;
            }
            else if(!EditorApplication.isPlayingOrWillChangePlaymode&&SessionState.GetBool("CorridorWorkshop.CheckPassed",false))
            {
                SessionState.EraseBool("CorridorWorkshop.Check");SessionState.EraseBool("CorridorWorkshop.CheckPassed");
                CasinoCorridorWorkshopWindow.ShowPanel();
                File.WriteAllText(Folder+"/smoke.result","PASS: standalone corridor scene, draft validation, blocked-path rejection, publish round trip and unchanged room pool, production tile repetition, full-length movement, wall collision, shared lighting; no runtime errors.");
            }
            return;
        }
        string path=Folder+"/editor.request";
        if(!File.Exists(path)||EditorApplication.isPlayingOrWillChangePlaymode)return;
        string request;
        try{request=File.ReadAllText(path).Trim();File.Delete(path);}catch(IOException){return;}
        try
        {
            Directory.CreateDirectory(Folder);
            if(request=="setup")
            {
                // Save existing authored work before opening the new workbench.
                if(!EditorSceneManager.SaveOpenScenes())throw new Exception("Existing scenes could not be saved; preserved without switching.");
                if(!File.Exists(CasinoCorridorWorkshopWindow.ScenePath))CasinoCorridorWorkshopWindow.Create();
                else EditorSceneManager.OpenScene(CasinoCorridorWorkshopWindow.ScenePath);
                var w=CasinoCorridorWorkshopWindow.Workshop;
                CasinoCorridorWorkshopWindow.ValidateOrThrow(w);
                CasinoCorridorWorkshopWindow.ShowPanel();
                Selection.activeGameObject=w.module;
                var view=SceneView.lastActiveSceneView;
                if(view){view.Frame(new Bounds(new Vector3(6,0,0),new Vector3(20,2,14)),true);view.Focus();}
                Capture(w.previewCamera,"scene.png");
                File.WriteAllText(Folder+"/setup.result","PASS: CorridorWorkshop created and validated, loaded shared corridor resource, preserved room workshop.");
            }
            else if(request=="smoke")
            {
                EditChecks();errors.Clear();SessionState.SetBool("CorridorWorkshop.Check",true);
                SessionState.EraseBool("CorridorWorkshop.CheckPassed");started=EditorApplication.timeSinceStartup;
                EditorApplication.isPlaying=true;
            }
            else throw new Exception("Unknown request: "+request);
        }
        catch(Exception error){Fail(error);}
    }
    static void EditChecks()
    {
        var w=CasinoCorridorWorkshopWindow.Workshop;
        CasinoCorridorWorkshopWindow.ValidateOrThrow(w);
        var pool=CasinoArtMenu.GetArt().roomLayouts.ToArray();
        string guid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(w.sourcePrefab));
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.transform.SetParent(w.module.transform,false);
        block.transform.localPosition=Vector3.up;
        block.transform.localScale=new Vector3(w.moduleWidth,2,.3f);
        try{Require(CasinoCorridorWorkshopWindow.Validate(w).Any(e=>e.Contains("不连通")),"Blocked corridor rejected");}
        finally{UnityEngine.Object.DestroyImmediate(block);Physics.SyncTransforms();}
        var lamp=new GameObject("Temporary corridor light").AddComponent<Light>();
        lamp.transform.SetParent(w.module.transform,false);lamp.type=LightType.Point;lamp.transform.localPosition=new Vector3(0,2,0);
        try{CasinoCorridorWorkshopWindow.ValidateOrThrow(w);}
        finally{UnityEngine.Object.DestroyImmediate(lamp.gameObject);}
        CasinoCorridorWorkshopWindow.Publish(w);
        Require(CasinoArtMenu.GetArt().roomLayouts.SequenceEqual(pool),"Corridor publish preserves combat room pool");
        var style=CasinoEnvironmentWorkshop.Style;
        Require(style.corridorTile==w.sourcePrefab&&style.corridorTileLength==w.moduleLength&&style.corridorTileWidth==w.moduleWidth,"Published module bound to production style");
        Require(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(style.corridorTile))==guid,"Publish preserves existing corridor GUID");
        Require(!style.corridorTile.GetComponentInChildren<Camera>()&&!style.corridorTile.GetComponentInChildren<CasinoCorridorWorkshop>(),"Preview helpers excluded from published module");
        File.WriteAllText(Folder+"/edit-checks.txt","PASS: initial draft, closed-path rejection, local lights, publish and production binding, stable asset GUID, room pool preserved, preview helpers excluded.");
    }
    static void Require(bool condition,string text){if(!condition)throw new Exception(text);}
    static void Fail(Exception error)
    {
        SessionState.EraseBool("CorridorWorkshop.Check");SessionState.EraseBool("CorridorWorkshop.CheckPassed");
        Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/failure.result",error.ToString());Debug.LogException(error);
    }
    static void Capture(Camera camera,string filename)
    {
        Require(camera,"Preview camera exists");
        var target=new RenderTexture(1000,800,24);var texture=new Texture2D(1000,800,TextureFormat.RGB24,false);
        var previous=camera.targetTexture;var active=RenderTexture.active;
        try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1000,800),0,0);texture.Apply();File.WriteAllBytes(Folder+"/"+filename,texture.EncodeToPNG());}
        finally{camera.targetTexture=previous;RenderTexture.active=active;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);}
    }
}

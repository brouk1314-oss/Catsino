using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// File requests allow the same checks to be driven in the already-open Editor,
// without launching a second Unity instance against this project.
[InitializeOnLoad]
public static class CasinoRoomWorkshopChecks
{
    const string Folder = "output/room-workshop";
    static double playStarted = EditorApplication.timeSinceStartup;
    static readonly List<string> PlayErrors = new List<string>();
    [Serializable]
    sealed class ViewState
    {
        public Vector3 pivot;
        public Quaternion rotation;
        public float size;
    }
    static void SaveView()
    {
        var view = SceneView.lastActiveSceneView;
        if (view) SessionState.SetString("RoomWorkshop.SavedView", JsonUtility.ToJson(new ViewState { pivot = view.pivot, rotation = view.rotation, size = view.size }));
    }
    static void RestoreView()
    {
        string json = SessionState.GetString("RoomWorkshop.SavedView", "");
        SessionState.EraseString("RoomWorkshop.SavedView");
        var view = SceneView.lastActiveSceneView;
        if (view && json.Length > 0)
        {
            var saved = JsonUtility.FromJson<ViewState>(json);
            view.LookAt(saved.pivot, saved.rotation, saved.size, false, true);
            view.Focus();
        }
    }
    static CasinoRoomWorkshopChecks()
    {
        EditorApplication.update += Poll;
        Application.logMessageReceived += Log;
    }

    static void Log(string message, string stack, LogType type)
    {
        if (EditorApplication.isPlaying && SessionState.GetString("RoomWorkshop.CheckStage", "").Length > 0 &&
            (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)) PlayErrors.Add(message);
    }

    static void Poll()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string stage = SessionState.GetString("RoomWorkshop.CheckStage", "");
        if (stage.Length > 0)
        {
            if (EditorApplication.isPlaying && EditorApplication.timeSinceStartup - playStarted > 4)
            {
                try
                {
                    if (PlayErrors.Count > 0) throw new Exception(string.Join("\n", PlayErrors));
                    if (stage == "walk")
                    {
                        Require(GameObject.Find("尺寸参考与试走角色（仅运行时）"), "Play preview created a walker");
                        var workshop = CasinoRoomWorkshopWindow.Workshop;
                        if (workshop.room.GetComponent<CasinoRoomShell>())
                        {
                            Require(workshop.room.GetComponent<CasinoRoomShell>().HasFloor, "Authored floor exists during walk preview");
                            Require(!workshop.authoringGuides || !workshop.authoringGuides.activeSelf, "Authoring guides are hidden during play");
                        }
                        Capture(workshop.previewCamera, "walk.png");
                        SessionState.SetString("RoomWorkshop.CheckStage", "next-current");
                    }
                    else
                    {
                        var prototype = UnityEngine.Object.FindFirstObjectByType<CasinoPrototype>();
                        Require(prototype, "Production prototype initialized");
                        var layouts = UnityEngine.Object.FindObjectsByType<CasinoRoomLayout>(FindObjectsSortMode.None);
                        Require(layouts.Length >= 3, "Production graph instantiated at least three combat room prefabs");
                        if (stage == "current")
                        {
                            var authored = UnityEngine.Object.FindFirstObjectByType<CasinoRoomWorkshop>(FindObjectsInactive.Include);
                            Require(authored && authored.publishedRoom && layouts.All(r => r.roomName == authored.publishedRoom.roomName), "Current-room override used the published prefab");
                        }
                        Require(layouts.All(r => r.enemySpawns.Length >= 7), "Spawn references survived prefab instantiation");
                        var dungeonField = typeof(CasinoPrototype).GetField("dungeon", BindingFlags.Instance | BindingFlags.NonPublic);
                        var graph = (CasinoDungeonGraph)dungeonField.GetValue(prototype);
                        Require(graph != null && graph.rooms.Count == layouts.Length + 2 && graph.corridors.Count == graph.rooms.Count - 1, "Production map has connected entrance, combat rooms and exit");
                        var style = Resources.Load<CasinoArt>(CasinoArt.ResourceName).environmentStyle;
                        if (style)
                        {
                            Require(prototype.GetComponentsInChildren<Light>().Count(l => l.type == LightType.Directional) == 1, "Exactly one shared directional light in production");
                            Require(prototype.GetComponentInChildren<UnityEngine.Rendering.Volume>(), "Shared post-processing volume in production");
                            Require(RenderSettings.ambientLight == style.ambientColor, "Shared ambient settings applied");
                            if (style.corridorTile) Require(prototype.GetComponentsInChildren<CasinoCorridorGeometry>().Length == graph.corridors.Count, "Every production corridor uses the shared authored tile");
                        }
                        foreach (var layout in layouts)
                        {
                            var shell = layout.GetComponent<CasinoRoomShell>();
                            if (!shell) continue;
                            Require(shell.HasFloor, "Published authored floor instantiated");
                            Require(!layout.transform.parent.Cast<Transform>().Any(t => t.name == "Room Floor" || t.name == "Wall"), "No generated floor or wall duplicates under authored room");
                            int index = graph.rooms.FindIndex(r => Vector3.Distance(r.Center, layout.transform.position) < .1f);
                            Require(index >= 0, "Authored shell maps to a production graph room");
                            foreach (var side in shell.sides)
                            {
                                bool linked = graph.links.Any(l => l.a == index && graph.rooms[l.b].cell - graph.rooms[index].cell == side.direction || l.b == index && graph.rooms[l.a].cell - graph.rooms[index].cell == side.direction);
                                Require(side.closedCap.activeSelf == !linked, "Authored wall caps follow actual graph connections");
                            }
                        }
                        // Enter combat through the production method, checking live spawn use.
                        typeof(CasinoPrototype).GetMethod("StartDungeonCombat", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(prototype, new object[] { 1 });
                        var spawnField = typeof(CasinoPrototype).GetField("roomSpawnPositions", BindingFlags.Instance | BindingFlags.NonPublic);
                        Require(((List<Vector3>)spawnField.GetValue(prototype)).Count >= 7, "Combat consumed authored enemy spawn positions");
                        if (PlayErrors.Count > 0) throw new Exception(string.Join("\n", PlayErrors));
                        var cameraField = typeof(CasinoPrototype).GetField("view", BindingFlags.Instance | BindingFlags.NonPublic);
                        var camera = (Camera)cameraField.GetValue(prototype);
                        Vector3 cameraPosition = camera.transform.position;
                        Quaternion cameraRotation = camera.transform.rotation;
                        float cameraFov = camera.fieldOfView;
                        try
                        {
                            camera.transform.position = graph.rooms[1].Center + new Vector3(0,28,-22);
                            camera.transform.LookAt(graph.rooms[1].Center);
                            camera.orthographic = false;
                            camera.fieldOfView = 51f;
                            Capture(camera, stage + "-dungeon.png");
                        }
                        finally
                        {
                            camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
                            camera.fieldOfView = cameraFov;
                        }
                        SessionState.SetString("RoomWorkshop.CheckStage", stage == "current" ? "next-pool" : "finish");
                    }
                    EditorApplication.isPlaying = false;
                }
                catch (Exception error) { Fail(error); EditorApplication.isPlaying = false; }
            }
            else if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                if (stage == "next-current" || stage == "next-pool") StartPlay(stage == "next-current" ? "current" : "pool");
                else if (stage == "finish")
                {
                    SessionState.EraseString("RoomWorkshop.CheckStage");
                    foreach (var window in Resources.FindObjectsOfTypeAll<CasinoRoomWorkshopWindow>()) window.Close();
                    CasinoRoomWorkshopWindow.ShowPanel();
                    RestoreView();
                    File.WriteAllText(Folder + "/smoke.result", "PASS: edit checks, walk preview, current and full-pool dungeons, authored floors/walls, graph-driven door caps, shared lighting/post-processing/corridor tiles, combat spawns; no runtime errors.");
                }
            }
            return;
        }
        string request = Folder + "/editor.request";
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string command;
        try { command = File.ReadAllText(request).Trim(); File.Delete(request); }
        catch (IOException) { return; } // A producer may still be writing the request.
        try
        {
            Directory.CreateDirectory(Folder);
            if (command == "setup")
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) throw new Exception("An existing scene has unsaved changes; setup preserved it without switching scenes.");
                if (!File.Exists(CasinoRoomWorkshopWindow.ScenePath)) CasinoRoomWorkshopWindow.CreateScene();
                else EditorSceneManager.OpenScene(CasinoRoomWorkshopWindow.ScenePath);
                var workshop = CasinoRoomWorkshopWindow.Workshop;
                CasinoRoomWorkshopWindow.ValidateOrThrow(workshop);
                Capture(workshop.previewCamera, "workshop.png");
                CasinoRoomWorkshopWindow.FocusRoom();
                CasinoRoomWorkshopWindow.ShowPanel();
                File.WriteAllText(Folder + "/setup.result", "PASS: RoomWorkshop scene created, draft validates, preview rendered.");
            }
            else if (command == "environment-setup")
            {
                var workshop = CasinoRoomWorkshopWindow.Workshop;
                if (!workshop)
                {
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                        if (SceneManager.GetSceneAt(i).isDirty) throw new Exception("Existing unsaved scene preserved; open the room workshop before upgrading.");
                    EditorSceneManager.OpenScene(CasinoRoomWorkshopWindow.ScenePath);
                    workshop = CasinoRoomWorkshopWindow.Workshop;
                }
                CasinoEnvironmentWorkshop.Upgrade(workshop);
                CasinoRoomWorkshopWindow.ValidateOrThrow(workshop);
                Capture(workshop.previewCamera, "environment-workshop.png");
                CasinoRoomWorkshopWindow.ShowPanel();
                File.WriteAllText(Folder + "/environment-setup.result", "PASS: existing draft preserved, editable shell added, shared corridor and global lighting assets created, full room validates.");
            }
            else if (command == "restore-view")
            {
                var view = SceneView.lastActiveSceneView;
                if (!view) throw new Exception("Scene view is not open.");
                view.in2DMode = false;
                view.orthographic = false;
                view.Focus();
                view.Repaint();
                File.WriteAllText(Folder + "/restore-view.result", "PASS: Scene view restored to 3D perspective; workshop framing preserves viewing direction and projection mode.");
            }
            else if (command == "smoke")
            {
                SaveView();
                EditChecks();
                StartPlay("walk");
            }
            else throw new Exception("Unknown request: " + command);
        }
        catch (Exception error) { Fail(error); }
    }

    static void StartPlay(string stage)
    {
        PlayErrors.Clear();
        SessionState.SetString("RoomWorkshop.CheckStage", stage);
        SessionState.SetString("CasinoRoomWorkshop.PlayMode", stage == "walk" ? "" : stage);
        playStarted = EditorApplication.timeSinceStartup;
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/NinelifeCat/工具/房间工作流自检")]
    public static void RequestChecks()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/editor.request", "smoke");
    }

    static void EditChecks()
    {
        var workshop = CasinoRoomWorkshopWindow.Workshop;
        Require(workshop, "Workshop is open");
        CasinoRoomWorkshopWindow.ValidateOrThrow(workshop);
        var report = new List<string> { "PASS: initial draft validates" };
        var shell = workshop.room.GetComponent<CasinoRoomShell>();
        if (shell)
        {
            Require(shell.HasFloor && shell.sides.Length == 4, "Editable room shell has floor and four wall sides");
            var local = new GameObject("Temporary local light validation").AddComponent<Light>();
            local.transform.SetParent(workshop.room.transform, false);
            local.transform.localPosition = new Vector3(0,4,0);
            try
            {
                local.type = LightType.Point;
                Require(CasinoRoomWorkshopWindow.Validate(workshop).Count == 0, "Room-local point light accepted");
                local.type = LightType.Directional;
                Require(CasinoRoomWorkshopWindow.Validate(workshop).Any(e => e.Contains("Point")), "Global directional light rejected in room prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(local.gameObject); }
            var north = shell.FindSide(Vector2Int.up);
            shell.SetConnected(Vector2Int.up, false);
            Require(north.closedCap.activeSelf, "Unlinked door is sealed");
            shell.SetConnected(Vector2Int.up, true);
            Require(!north.closedCap.activeSelf, "Linked door opens");
            report.Add("PASS: authored shell, local lighting, global-light separation, connected and sealed door states");
            Vector3 floorPosition = shell.floor.localPosition;
            try
            {
                shell.floor.localPosition += Vector3.up * .2f;
                Require(CasinoRoomWorkshopWindow.Validate(workshop).Any(e => e.Contains("顶面")), "Raised floor rejected instead of silently changing movement height");
            }
            finally { shell.floor.localPosition = floorPosition; }
            report.Add("PASS: authored floor surface height checked");
        }
        var style = CasinoEnvironmentWorkshop.Style;
        if (style && style.corridorTile)
        {
            var fixture = new GameObject("Temporary corridor collision check");
            try
            {
                style.BuildCorridor(new Rect(10000,10000,4.5f,10), fixture.transform);
                Physics.SyncTransforms();
                Vector3 center = new Vector3(10002.25f,0,10005);
                Vector3 stopped = CasinoRoomCollision.Move(center, center + Vector3.right * 5);
                Require(stopped.x - center.x > 1.5f && stopped.x - center.x < 2.1f, "Authored corridor wall blocks movement");
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); Physics.SyncTransforms(); }
            report.Add("PASS: shared corridor tile repetition and collision");
        }
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.transform.SetParent(workshop.content, false);
        block.transform.localScale = new Vector3(2, 2, 2);
        try
        {
            block.transform.position = new Vector3(10000, 1, 10000);
            Physics.SyncTransforms();
            Vector3 result = CasinoRoomCollision.Move(new Vector3(9996,0,10000), new Vector3(10004,0,10000)) - new Vector3(10000,0,10000);
            Require(result.x < -1.3f && result.x > -1.5f, "Swept movement stops at an authored collider");
            report.Add("PASS: high speed collision blocks movement");
            block.transform.position = workshop.room.playerSpawn.position + Vector3.up;
            Require(CasinoRoomWorkshopWindow.Validate(workshop).Any(e => e.Contains("被碰撞物阻挡")), "Blocked spawn rejected");
            report.Add("PASS: blocked spawn rejected");
            block.transform.position = new Vector3(0,1,11);
            Require(CasinoRoomWorkshopWindow.Validate(workshop).Any(e => e.Contains("门口预留")), "Blocked gate rejected");
            report.Add("PASS: blocked gate rejected");
            block.transform.position = new Vector3(18,1,0);
            Require(CasinoRoomWorkshopWindow.Validate(workshop).Any(e => e.Contains("超出")), "Out of bounds rejected");
            report.Add("PASS: out-of-bounds geometry rejected");
            block.transform.position = new Vector3(0,1,0);
            block.GetComponent<BoxCollider>().enabled = false;
            var mesh = block.AddComponent<MeshCollider>();
            mesh.sharedMesh = block.GetComponent<MeshFilter>().sharedMesh;
            mesh.convex = false;
            Require(CasinoRoomWorkshopWindow.Validate(workshop).Any(e => e.Contains("Convex")), "Unsupported mesh collider rejected with an actionable message");
            UnityEngine.Object.DestroyImmediate(mesh);
            block.GetComponent<BoxCollider>().enabled = true;
            report.Add("PASS: unsupported mesh collider rejected without physics errors");
            block.transform.position = new Vector3(0,1,-4);
            block.transform.localScale = new Vector3(34,2,1);
            Require(CasinoRoomWorkshopWindow.Validate(workshop).Any(e => e.Contains("不连通") || e.Contains("无法")), "Disconnected layout rejected");
            report.Add("PASS: disconnected door / enemy spawns rejected");
        }
        finally { UnityEngine.Object.DestroyImmediate(block); Physics.SyncTransforms(); }
        var spawn = workshop.room.playerSpawn;
        try
        {
            workshop.room.playerSpawn = null;
            Require(CasinoRoomWorkshopWindow.Validate(workshop).Count > 0, "Missing spawn rejected");
            report.Add("PASS: missing spawn rejected");
        }
        finally { workshop.room.playerSpawn = spawn; }
        var art = CasinoArtMenu.GetArt();
        var oldPool = art.roomLayouts.Where(r => r).ToList();
        if (oldPool.Count == 0) oldPool.AddRange(Resources.LoadAll<GameObject>(CasinoRoomLayout.PoolPath).Select(g => g.GetComponent<CasinoRoomLayout>()).Where(r => r));
        var published = CasinoRoomWorkshopWindow.Publish(workshop);
        Require(oldPool.All(r => art.roomLayouts.Contains(r)), "Publishing preserves existing room pool");
        Require(art.roomLayouts.Contains(published), "Published prefab is in effective runtime pool");
        Require(!published.GetComponentInChildren<Camera>() && !published.GetComponentInChildren<CasinoRoomWorkshop>(), "Helpers are excluded from the room prefab");
        if (shell)
        {
            var savedShell = published.GetComponent<CasinoRoomShell>();
            Require(savedShell && savedShell.HasFloor && savedShell.sides.All(s => s.wall && s.closedCap), "Authored geometry references survived publishing");
            Require(savedShell.floor.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).SequenceEqual(shell.floor.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials)), "Authored floor materials survived publishing");
        }
        CasinoRoomWorkshopWindow.Publish(workshop);
        Require(art.roomLayouts.Distinct().Count() == art.roomLayouts.Length, "Repeated publish does not duplicate pool entries");
        report.Add("PASS: publish, update, preserved pool, helper exclusion, no duplicate entries");
        File.WriteAllLines(Folder + "/edit-checks.txt", report);
    }

    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Fail(Exception error)
    {
        SessionState.EraseString("RoomWorkshop.CheckStage");
        RestoreView();
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/failure.result", error.ToString());
        Debug.LogException(error);
    }

    static void Capture(Camera camera, string filename)
    {
        Require(camera, "Preview camera exists");
        var target = new RenderTexture(1280, 800, 24);
        var previous = camera.targetTexture;
        var active = RenderTexture.active;
        var texture = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0,0,1280,800),0,0);
            texture.Apply();
            File.WriteAllBytes(Folder + "/" + filename, texture.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previous;
            RenderTexture.active = active;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}

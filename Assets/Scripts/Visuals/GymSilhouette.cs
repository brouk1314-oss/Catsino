using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

static class GymSilhouette
{
    static readonly List<InkPass> passes = new();
    static readonly List<CasinoGachaMachine> machines = new();
    internal static void Register(CasinoGachaMachine item) { if (!machines.Contains(item)) machines.Add(item); }
    internal static void Unregister(CasinoGachaMachine item) => machines.Remove(item);
    static Transform target;
    static Material sharedInk;
    internal static Material SharedInk => sharedInk ? sharedInk : (sharedInk = Resources.Load<Material>("GymHandDrawnOutline"));

    internal static bool IsPlayer(Transform part)
    {
        for (var node = part; node; node = node.parent)
            if (node.name == "主角猫" || node.name == "只剩一命的猫") return true;
        return false;
    }
    static readonly List<Renderer> parts = new();

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Install()
    {
        RenderPipelineManager.beginCameraRendering -= Prepare;
        RenderPipelineManager.beginCameraRendering += Prepare;
    }

    static void Prepare(ScriptableRenderContext context, Camera camera)
    {
        if (camera.cameraType==CameraType.Preview)
        {
            int previewSlot=0;
            foreach (var item in machines)
                if (item && item.isActiveAndEnabled && item.gameObject.scene==camera.scene && SharedInk)
                    Draw(camera,item.machineVisual,ref previewSlot);
            return;
        }
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() ||
            (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView)) return;
        string name = Application.isPlaying ? "只剩一命的猫" : "主角猫";
        if (!target || target.gameObject.scene != scene || target.name != name || !target.gameObject.activeInHierarchy)
            target = GameObject.Find(name)?.transform;
        
        if (!SharedInk) return;
        int slot = 0;
        if (target && target.gameObject.scene==scene && target.gameObject.activeInHierarchy)
            Draw(camera,Application.isPlaying ? target.Find("主角模型") : target,ref slot);
        foreach (var item in machines)
            if (item && item.isActiveAndEnabled && item.gameObject.scene==scene)
                Draw(camera,item.machineVisual,ref slot);
    }

    static void Draw(Camera camera, Transform model, ref int slot)
    {
        if (!model) return;
        model.GetComponentsInChildren(false, parts);
        if (passes.Count==slot) passes.Add(new InkPass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents });
        var pass=passes[slot++];
        pass.meshes.Clear();
        foreach (var r in parts)
        {
            if (!r || (r is SkinnedMeshRenderer sk && !sk.sharedMesh) || r.name == "生物描边网格" || !r.enabled || r.forceRenderingOff ||
                !(r is MeshRenderer || r is SkinnedMeshRenderer) ||
                (camera.cullingMask & (1 << r.gameObject.layer)) == 0) continue;
            if (pass.meshes.Count == 0) { pass.bounds = r.bounds; pass.ink = SharedInk; }
            else pass.bounds.Encapsulate(r.bounds);
            pass.meshes.Add(r);
        }
        if (pass.meshes.Count == 0) return;
        var renderer = camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)
            ? data.scriptableRenderer : UniversalRenderPipeline.asset.scriptableRenderer;
        renderer.EnqueuePass(pass);
    }

    sealed class InkPass : ScriptableRenderPass
    {
        public readonly List<Renderer> meshes = new();
        public Material ink;
        public Bounds bounds;
        sealed class Data
        {
            public List<Renderer> meshes;
            public Material ink;
            public TextureHandle mask;
            public Vector4 center;
        }
        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var res = frameData.Get<UniversalResourceData>();
            var camera = frameData.Get<UniversalCameraData>().camera;
            var desc = graph.GetTextureDesc(res.activeColorTexture);
            desc.name = "Gym cat mask";
            desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm;
            desc.clearBuffer = true;
            desc.clearColor = Color.clear;
            desc.bindTextureMS = false;
            var mask = graph.CreateTexture(desc);
            using (var b = graph.AddRasterRenderPass<Data>("Gym visible cat", out var d))
            {
                d.meshes = meshes;
                d.ink = ink;
                b.SetRenderAttachment(mask, 0);
                b.SetRenderAttachmentDepth(res.activeDepthTexture, AccessFlags.Read);
                b.SetRenderFunc((Data a, RasterGraphContext c) => {
                    foreach (var r in a.meshes)
                    {
                        int count = r is SkinnedMeshRenderer skin ? skin.sharedMesh.subMeshCount :
                            r.GetComponent<MeshFilter>().sharedMesh.subMeshCount;
                        for (int j=0;j<count;j++) c.cmd.DrawRenderer(r,a.ink,j,0);
                    }
                });
            }
            using (var b = graph.AddRasterRenderPass<Data>("Gym ink", out var d))
            {
                var p = camera.WorldToViewportPoint(bounds.center);
                var q = camera.WorldToViewportPoint(bounds.center + camera.transform.up * bounds.extents.magnitude);
                float radius = Mathf.Abs(q.y-p.y)*desc.height;
                d.center = new Vector4(p.x, SystemInfo.graphicsUVStartsAtTop ? 1-p.y : p.y, radius*1.5f+18, radius);
                d.mask = mask;
                d.ink = ink;
                b.UseTexture(mask);
                b.SetRenderAttachment(res.activeColorTexture,0,AccessFlags.ReadWrite);
                b.AllowGlobalStateModification(true);
                b.SetRenderFunc((Data a, RasterGraphContext c) => {
                    c.cmd.SetGlobalVector(Shader.PropertyToID("_GymInkCenter"),a.center);
                    Blitter.BlitTexture(c.cmd,a.mask,new Vector4(1,1,0,0),a.ink,1);
                });
            }
        }
    }
}
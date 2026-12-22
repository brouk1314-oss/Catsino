using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[AddComponentMenu("Nine Lives/CasinoOcclusionSilhouette")]
public sealed class CasinoOcclusionSilhouette : MonoBehaviour
{
    public enum Role { Enemy, Player, Custom }
    public Role role;
    public Transform modelRoot;
    [Tooltip("Whole actor root, including held equipment. Empty uses this object.")]
    public Transform characterRoot;
    public CasinoOcclusionSettings settings;
    public Color customColor=new Color(1,.08f,.08f,.82f);
    [Range(0,1)] public float alphaCutoff=.1f;
    [Min(.05f)] public float refreshInterval=.25f;
    public Renderer[] excludedRenderers=System.Array.Empty<Renderer>();
    readonly List<Renderer> sources=new List<Renderer>();
    readonly Dictionary<SkinnedMeshRenderer,Mesh> baked=new Dictionary<SkinnedMeshRenderer,Mesh>();
    readonly List<Material> materials=new List<Material>();
    MaterialPropertyBlock properties;
    float nextRefresh;
    public int SourceCount => sources.Count;

    void Reset(){settings=Resources.Load<CasinoOcclusionSettings>("CasinoOcclusionSettings");RefreshRenderers();}
    void OnEnable(){if(!settings)settings=Resources.Load<CasinoOcclusionSettings>("CasinoOcclusionSettings");RefreshRenderers();}
    void OnValidate(){nextRefresh=0;}
    void OnDisable(){Instances.Remove(this);Release();}
    [ContextMenu("Refresh Model Meshes")]
    public void RefreshRenderers()
    {
        Instances.Add(this);
        sources.Clear();var root=modelRoot?modelRoot:transform;
        foreach(var source in root.GetComponentsInChildren<Renderer>(true))
        {
            if(!(source is MeshRenderer)&&!(source is SkinnedMeshRenderer))continue;
            if((source.gameObject.hideFlags&HideFlags.DontSave)!=0)continue;
            if(excludedRenderers!=null&&System.Array.IndexOf(excludedRenderers,source)>=0)continue;
            var owner=source.GetComponentInParent<CasinoOcclusionSilhouette>();
            if(owner&&owner!=this)continue;
            sources.Add(source);
        }
        var removed=new List<SkinnedMeshRenderer>();
        foreach(var entry in baked)if(!entry.Key||!sources.Contains(entry.Key)){Dispose(entry.Value);removed.Add(entry.Key);}
        foreach(var renderer in removed)baked.Remove(renderer);
        nextRefresh=Time.unscaledTime+Mathf.Max(.05f,refreshInterval);
    }
    void LateUpdate()
    {
        if(Time.unscaledTime>=nextRefresh)RefreshRenderers();
        DrawForCamera(null);
    }
    public void DrawForCamera(Camera camera)
    {
        if(!settings)settings=Resources.Load<CasinoOcclusionSettings>("CasinoOcclusionSettings");
        if(!settings||!settings.visibleMaskMaterial||!settings.occludedMaterial)return;
        DrawExternalOccluders(camera);
        if(properties==null)properties=new MaterialPropertyBlock();
        var tint=role==Role.Player?settings.playerColor:role==Role.Enemy?settings.enemyColor:customColor;
        foreach(var renderer in sources)
        {
            if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy||renderer.forceRenderingOff||renderer.shadowCastingMode==ShadowCastingMode.ShadowsOnly)continue;
            Mesh mesh=null;
            if(renderer is SkinnedMeshRenderer skin)
            {
                if(!skin.sharedMesh)continue;
                if(!baked.TryGetValue(skin,out mesh)){mesh=new Mesh{name="Occlusion Skinned Snapshot",hideFlags=HideFlags.HideAndDontSave};baked.Add(skin,mesh);}
                skin.BakeMesh(mesh);
            }
            else if(renderer.TryGetComponent(out MeshFilter filter))mesh=filter.sharedMesh;
            if(!mesh)continue;
            renderer.GetSharedMaterials(materials);
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                properties.Clear();
                if(sub<materials.Count)renderer.GetPropertyBlock(properties,sub);
                Texture texture=properties.GetTexture("_BaseMap");
                var source=sub<materials.Count?materials[sub]:null;
                if(!texture&&source){if(source.HasProperty("_BaseMap"))texture=source.GetTexture("_BaseMap");else if(source.HasProperty("_MainTex"))texture=source.GetTexture("_MainTex");}
                properties.SetTexture("_BaseMap",texture?texture:Texture2D.whiteTexture);
                properties.SetColor("_SilhouetteColor",tint);properties.SetFloat("_Cutoff",alphaCutoff);
                var st=source&&source.HasProperty("_BaseMap_ST")?source.GetVector("_BaseMap_ST"):new Vector4(1,1,0,0);
                properties.SetVector("_BaseMap_ST",st);
                Graphics.DrawMesh(mesh,renderer.localToWorldMatrix,settings.visibleMaskMaterial,renderer.gameObject.layer,camera,sub,properties,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
                Graphics.DrawMesh(mesh,renderer.localToWorldMatrix,settings.occludedMaterial,renderer.gameObject.layer,camera,sub,properties,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
            }
        }
    }
    void Release(){foreach(var mesh in baked.Values)Dispose(mesh);baked.Clear();sources.Clear();}
    static void Dispose(Mesh mesh){if(!mesh)return;if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}

    static readonly HashSet<CasinoOcclusionSilhouette> Instances=new HashSet<CasinoOcclusionSilhouette>();
    static Material externalMask;
    static CasinoOcclusionSettings externalConfig;
    static int maskFrame=-1;
    static MeshRenderer[] externalSources;
    static float nextExternalScan;
    static void DrawExternalOccluders(Camera camera)
    {
        if(camera==null&&maskFrame==Time.frameCount)return;
        if(camera==null)maskFrame=Time.frameCount;
        if(!externalMask)externalMask=Resources.Load<Material>("CasinoExternalOcclusionMask");
        if(!externalMask)return;
        if(externalSources==null||Time.unscaledTime>=nextExternalScan)
        {externalSources=Resources.FindObjectsOfTypeAll<MeshRenderer>();nextExternalScan=Time.unscaledTime+.25f;}
        foreach(var r in externalSources)
        {
            if(!r||!r.gameObject.scene.IsValid()||!r.gameObject.scene.isLoaded||!r.enabled||!r.gameObject.activeInHierarchy||r.forceRenderingOff||(r.gameObject.hideFlags&HideFlags.DontSave)!=0)continue;
            #if UNITY_EDITOR
            if(camera&&UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(camera.scene)&&r.gameObject.scene!=camera.scene)continue;
            #endif
            bool belongsToCharacter=false;
            foreach(var effect in Instances)
            {
                if(!effect||!effect.isActiveAndEnabled)continue;
                var actorRoot=effect.characterRoot?effect.characterRoot:effect.transform;
                if(r.transform.IsChildOf(actorRoot)){belongsToCharacter=true;break;}
            }
            if(belongsToCharacter||!IsEnvironmentOccluder(r))continue;
            if(r.GetComponentInParent<CasinoOcclusionSilhouette>()||r.GetComponentInParent<CasinoCreatureOutline>()||r.GetComponentInParent<CasinoHitFeedback>())continue;
            if(!r.TryGetComponent(out MeshFilter filter)||!filter.sharedMesh)continue;
            var mats=r.sharedMaterials;
            for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)
            {
                var source=sub<mats.Length?mats[sub]:null;
                if(!source||source.renderQueue>=3000)continue;
                Graphics.DrawMesh(filter.sharedMesh,r.localToWorldMatrix,externalMask,r.gameObject.layer,camera,sub,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
            }
        }
    }

    static bool IsEnvironmentOccluder(MeshRenderer renderer)
    {
        if(!externalConfig)externalConfig=Resources.Load<CasinoOcclusionSettings>("CasinoOcclusionSettings");
        var config=externalConfig;
        float minHeight=config?config.minimumOccluderHeight:.6f;
        if(renderer.bounds.size.y<minHeight)return false;
        var shell=renderer.GetComponentInParent<CasinoRoomShell>();
        if(shell&&shell.floor&&renderer.transform.IsChildOf(shell.floor))return false;
        for(var node=renderer.transform;node;node=node.parent)
            if(node.name=="Room Floor"||node.name=="Corridor Floor")return false;
        var explicitCover=renderer.GetComponentInParent<CasinoOccluder>();
        if(explicitCover)return explicitCover.isActiveAndEnabled;
        var obstacle=renderer.GetComponentInParent<CasinoObstacle>();
        if(obstacle)return obstacle.isActiveAndEnabled;
        if(renderer.GetComponentInParent<CasinoRoomLayout>()||renderer.GetComponentInParent<CasinoCorridorGeometry>())return true;
        foreach(var collider in renderer.GetComponentsInParent<Collider>())
            if(collider.enabled&&!collider.isTrigger&&collider.gameObject.activeInHierarchy)return true;
        for(var node=renderer.transform;node;node=node.parent)
            if(node.name=="Wall"||node.name=="Corridor Rail"||node.name=="Combat Door - Locked")return true;
        return false;
    }
}

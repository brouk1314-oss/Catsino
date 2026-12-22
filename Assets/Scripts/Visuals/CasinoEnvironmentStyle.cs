using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[CreateAssetMenu(menuName = "九命猫/共享场景环境")]
public sealed class CasinoEnvironmentStyle : ScriptableObject
{
    [Header("完整走廊短模块 · 本地 +Z 是前进方向，两端畅通")]
    public GameObject corridorTile;
    [Min(.1f)] public float corridorTileLength = 2;
    [Min(.1f)] public float corridorTileWidth = 4.5f;
    [Tooltip("保持模型比例，末端不足一节时裁切网格。需要模型开启 Read/Write。")]
    public bool preserveCorridorTileProportions;
    [Header("备用连接模块 · 完整走廊模块留空时使用；源尺寸为 1×1×1")]
    public GameObject corridorFloor;
    public GameObject corridorRail;
    public GameObject combatDoor;
    [Header("旧房型与特殊房间 · 可选默认结构 Prefab，源尺寸 1×1×1")]
    public GameObject fallbackRoomFloor;
    public GameObject fallbackWall;
    [Header("未制作完整外壳的房间 · 默认材质")]
    public Material defaultFloorMaterial;
    public Material defaultWallMaterial;
    [Header("全局光影 · Prefab 中可编辑主灯和 Global Volume")]
    public GameObject lightingPrefab;
    public Color ambientColor = new Color(.35f, .38f, .46f);
    public Color cameraBackground = new Color(.035f, .045f, .065f);
    public bool fog;
    public Color fogColor = new Color(.12f, .14f, .2f);
    [Min(0)] public float fogDensity = .015f;
    public Material skybox;

    public GameObject Module(string title) => title switch
    {
        "Corridor Floor" => corridorFloor,
        "Corridor Rail" => corridorRail,
        "Combat Door - Locked" => combatDoor,
        "Room Floor" => fallbackRoomFloor,
        "Wall" => fallbackWall,
        _ => null
    };
    public Material Surface(string title) => title == "Room Floor" || title == "Corridor Floor"
        ? defaultFloorMaterial : title == "Wall" || title == "Corridor Rail" ? defaultWallMaterial : null;

    public bool BuildCorridor(Rect bounds, Transform parent, bool? alongZOverride=null)
    {
        if (!corridorTile) return false;
        bool alongZ = alongZOverride ?? (bounds.height >= bounds.width);
        float length = alongZ ? bounds.height : bounds.width;
        float width = alongZ ? bounds.width : bounds.height;
        float widthScale=width/Mathf.Max(.1f,corridorTileWidth);
        float naturalLength=Mathf.Max(.1f,corridorTileLength)*widthScale;
        int count = Mathf.Max(1, preserveCorridorTileProportions ? Mathf.CeilToInt(length/naturalLength-.00001f) : Mathf.RoundToInt(length/Mathf.Max(.1f,corridorTileLength)));
        float step = preserveCorridorTileProportions ? naturalLength : length/count;
        var group = new GameObject("Authored Corridor").transform;
        group.SetParent(parent,false);
        group.gameObject.AddComponent<CasinoCorridorGeometry>();
        for (int i = 0; i < count; i++)
        {
            float offset = -length * .5f + step * (i + .5f);
            var tile = Instantiate(corridorTile, group, false).transform;
            tile.localPosition = new Vector3(bounds.center.x + (alongZ ? 0 : offset), 0, bounds.center.y + (alongZ ? offset : 0));
            tile.localRotation = Quaternion.Euler(0, alongZ ? 0 : 90, 0);
            tile.localScale = Vector3.Scale(tile.localScale, preserveCorridorTileProportions ? Vector3.one*widthScale : new Vector3(widthScale,1,step/Mathf.Max(.1f,corridorTileLength)));
            if(preserveCorridorTileProportions&&(i+1)*step>length+.0001f)
                CasinoCorridorMeshTrim.Apply(tile,-corridorTileLength*.5f,-corridorTileLength*.5f+(length-i*step)/widthScale);
        }
        return true;
    }

    public GameObject CreateLighting(Transform parent, Camera camera)
    {
        GameObject instance = lightingPrefab ? Instantiate(lightingPrefab, parent, false) : null;
        if (instance) instance.name = "共享全局光影";
        ApplySettings(camera);
        return instance;
    }
    public void ApplySettings(Camera camera)
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambientColor;
        RenderSettings.fog = fog;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.skybox = skybox;
        if (camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = cameraBackground;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.GetUniversalAdditionalCameraData().renderShadows = true;
        }
    }
}

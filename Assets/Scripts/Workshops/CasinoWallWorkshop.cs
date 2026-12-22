using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CasinoWallWorkshop : MonoBehaviour
{
    [InspectorName("墙体模型（2.5 米）")] public GameObject wallModel;
    public GameObject pillarPrefab;
    [Min(.1f)] public float pillarWidth = 1f;
    [Min(.1f)] public float pillarDepth = 1f;
    [Min(0f)] public float pillarAboveWall = .2f;
    [Range(0f,.4f)] public float wallOverlap = .1f;
    [Range(.2f, 6f), InspectorName("高度（米）")] public float height = 1;
    [Range(.05f, 1.5f), InspectorName("厚度（米）")] public float thickness = .45f;
    [InspectorName("墙面材质（留空用原材质）")] public Material surface;
    [Serializable]
    public class Ornament
    {
        [InspectorName("装饰预制体")] public GameObject prefab;
        [Range(-1,1), InspectorName("沿墙位置")] public float offset;
        [Range(0,1), InspectorName("相对高度")] public float elevation = .5f;
        [InspectorName("离墙距离（米）")] public float depth;
        [InspectorName("旋转角度")] public Vector3 rotation;
        [Min(.01f), InspectorName("缩放")] public float scale = 1;
    }
    [InspectorName("每段内墙装饰")] public List<Ornament> ornaments = new List<Ornament>();
}

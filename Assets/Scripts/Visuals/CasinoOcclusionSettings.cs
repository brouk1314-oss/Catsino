using UnityEngine;
[CreateAssetMenu(menuName="Nine Lives/Occlusion Silhouette Settings")]
public sealed class CasinoOcclusionSettings : ScriptableObject
{
    public Color enemyColor=new Color(1,.08f,.08f,.82f);
    public Color playerColor=new Color(.4f,.8f,1,.82f);
    [Min(.05f),Tooltip("Ignore floors, flat decals and low ground effects.")] public float minimumOccluderHeight=.6f;
    public Material visibleMaskMaterial;
    public Material occludedMaterial;
}

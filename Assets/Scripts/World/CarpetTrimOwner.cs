using UnityEngine;
public sealed class CarpetTrimOwner : MonoBehaviour
{
    [HideInInspector] public Mesh owned;
    void OnDestroy(){
        if(!owned)return;
        if(Application.isPlaying) Destroy(owned); else DestroyImmediate(owned);
    }
}
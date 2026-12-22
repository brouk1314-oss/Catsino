using UnityEngine;

[DisallowMultipleComponent]
public sealed class CasinoUiPanelMotion : MonoBehaviour
{
    [Header("面板入场 · 可关闭以保留静态界面")]
    [SerializeField] bool animateOnEnable;
    [SerializeField, Min(.01f)] float duration=.25f;
    [SerializeField] Vector2 slideFrom=new Vector2(0,-24);
    [SerializeField, Range(.1f,1.5f)] float startScale=.92f;
    [SerializeField, Range(0,4)] float overshoot=1.3f;
    [SerializeField] bool fade=true;
    [SerializeField] CanvasGroup group;
    RectTransform rect;
    Vector2 position;Vector3 scale;float alpha,elapsed;
    bool playing;
    public bool Playing => playing;
    void OnEnable(){if(Application.IsPlaying(gameObject)&&animateOnEnable)PlayPreview();}
    void OnDisable(){Restore();}
    void Update(){if(Application.IsPlaying(gameObject)&&playing)Advance(Time.unscaledDeltaTime);}
    public void PlayPreview()
    {
        Restore();rect=transform as RectTransform;if(!rect)return;
        if(!group)group=GetComponent<CanvasGroup>();
        position=rect.anchoredPosition;scale=rect.localScale;alpha=group?group.alpha:1;
        elapsed=0;playing=true;Pose(0);
    }
    public void Advance(float delta)
    {
        if(!playing)return;
        elapsed+=Mathf.Max(0,delta);float t=Mathf.Clamp01(elapsed/Mathf.Max(.01f,duration));Pose(t);
        if(t>=1)Restore();
    }
    void Pose(float t)
    {
        float b=t-1;float ease=1+(overshoot+1)*b*b*b+overshoot*b*b;
        rect.anchoredPosition=position+slideFrom*(1-ease);
        rect.localScale=scale*Mathf.LerpUnclamped(startScale,1,ease);
        if(group&&fade)group.alpha=alpha*Mathf.SmoothStep(0,1,t);
    }
    public void Restore()
    {
        if(!playing)return;
        playing=false;
        if(rect){rect.anchoredPosition=position;rect.localScale=scale;}
        if(group)group.alpha=alpha;
    }
}

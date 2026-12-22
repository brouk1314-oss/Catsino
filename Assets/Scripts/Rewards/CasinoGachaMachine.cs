using System;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[AddComponentMenu("九命猫/出口房扭蛋机")]
public sealed class CasinoGachaMachine : MonoBehaviour
{
    public enum State { Locked, Ready, Shaking, Offering, Consumed }
    [Header("可替换的模型与组件")]
    public Transform machineVisual,launchPoint,exitMarker;
    public CasinoGachaOrb orbPrefab;
    public Renderer[] glowingEdges=Array.Empty<Renderer>();
    public CasinoCreatureOutline outline;
    public RectTransform promptRoot;
    public Text prompt;
    [Header("出口 · 与进入走廊相对的墙边")]
    [Min(.5f)] public float wallInset=1.2f;
    [Min(.5f)] public float interactionDistance=2.2f;
    [Header("颤抖与抛射动画")]
    [Min(.1f)] public float shakeDuration=.45f;
    [Min(0)] public float shakeDistance=.07f,shakeFrequency=38;
    [Min(.1f)] public float flightDuration=.85f;
    [Min(0)] public float launchStagger=.14f,arcHeight=2;
    [Min(.8f)] public float orbSpacing=2.5f,orbForward=2.8f,orbHeight=1.05f;
    [Header("发光与提示")]
    public Color glowColor=new Color(.4f,.9f,1);
    [Min(0)] public float readyGlow=.24f,consumedGlow=.025f;
    [Range(0,1)] public float breathAmount=.16f;
    [Min(.2f)] public float breathPeriod=3.5f;
    void OnEnable()
    {
        GymSilhouette.Register(this);
    }
    void OnDisable() => GymSilhouette.Unregister(this);

    [Min(0)] public float promptHeight=1.8f;
    public State CurrentState {get;private set;}
    public CasinoGachaOrb[] Orbs {get;}=new CasinoGachaOrb[3];
    public Vector3 exitOffset, promptOffset;
    float roomHalf;
    public void RefreshExit()
    {
        if(exitMarker && roomHalf>0)
            exitMarker.localPosition=exitOffset+Vector3.back*Mathf.Max(.5f,roomHalf-wallInset);
    }
    Vector3 restPosition;
    float elapsed;
    Sprite[] icons;
    Color[] colors;
    Camera cameraView;
    MaterialPropertyBlock properties;

    public void Place(Vector3 center,Vector3 towardCorridor,Vector2 roomSize,Camera camera)
    {
        transform.position=center;transform.rotation=Quaternion.LookRotation(towardCorridor);
        float half=Mathf.Abs(towardCorridor.z)>.5f?roomSize.y*.5f:roomSize.x*.5f;
        roomHalf=half; RefreshExit();
        restPosition=machineVisual?machineVisual.localPosition:Vector3.zero;cameraView=camera;
        SetAvailable(false);ShowPrompt(null,center);
    }
    public void SetAvailable(bool available)
    {
        if(CurrentState==State.Locked&&available)CurrentState=State.Ready;
        ApplyGlow();
    }
    public bool Activate(Sprite[] weaponIcons,Color[] weaponColors,Camera camera)
    {
        if(CurrentState!=State.Ready||!orbPrefab)return false;
        icons=weaponIcons;colors=weaponColors;cameraView=camera;elapsed=0;CurrentState=State.Shaking;
        if (gameObject.scene.name == "Gym") { var animator=machineVisual?machineVisual.GetComponentInChildren<Animator>():null; if(animator && animator.HasState(0,Animator.StringToHash("Base Layer.Draw"))) animator.Play("Draw",0,0); }
        return true;
    }
    void Update(){if(Application.isPlaying)Advance(Time.deltaTime);else ApplyGlow();}
    public void Advance(float dt)
    {
        elapsed+=dt;
        if(CurrentState==State.Shaking)
        {
            if(machineVisual)machineVisual.localPosition=restPosition+new Vector3(Mathf.Sin(elapsed*shakeFrequency),0,Mathf.Cos(elapsed*shakeFrequency*1.3f))*shakeDistance*(1-elapsed/shakeDuration);
            if(elapsed>=shakeDuration)
            {
                if(machineVisual)machineVisual.localPosition=restPosition;
                for(int i=0;i<3;i++)
                {
                    Orbs[i]=Instantiate(orbPrefab,transform);Orbs[i].name="Weapon Offer "+(i+1);
                    Orbs[i].Launch(i,icons[i],launchPoint?launchPoint.position:transform.position+Vector3.up*2,
                        transform.TransformPoint(new Vector3((i-1)*orbSpacing,orbHeight,orbForward)),flightDuration,i*launchStagger,arcHeight,colors[i],cameraView);
                }
                CurrentState=State.Offering;
            }
        }
        ApplyGlow();
        if(promptRoot&&cameraView)promptRoot.rotation=cameraView.transform.rotation;
    }
    public void ApplyGlow()
    {
        float strength=CurrentState==State.Consumed?consumedGlow:readyGlow;
        if(CurrentState!=State.Consumed)
        {
            double clock=Application.IsPlaying(gameObject)?elapsed:Time.realtimeSinceStartupAsDouble;
            strength*=1+Mathf.Sin((float)(clock%Mathf.Max(.2f,breathPeriod))*2*Mathf.PI/Mathf.Max(.2f,breathPeriod))*breathAmount;
        }
        properties??=new MaterialPropertyBlock();properties.SetColor("_GlowColor",glowColor);properties.SetFloat("_GlowIntensity",strength);
        foreach(var edge in glowingEdges)if(edge)edge.SetPropertyBlock(properties);
    }
    public void Consume()
    {
        CurrentState=State.Consumed;
        foreach(var orb in Orbs)if(orb){orb.gameObject.SetActive(false);Destroy(orb.gameObject);}
        ApplyGlow();ShowPrompt(null,transform.position);
    }
    public void ShowPrompt(string value,Vector3 worldPosition)
    {
        if(!promptRoot)return;
        bool visible=!string.IsNullOrEmpty(value);
        if(promptRoot.gameObject.activeSelf!=visible)promptRoot.gameObject.SetActive(visible);
        if(prompt&&prompt.text!=(value??""))prompt.text=value??"";
        promptRoot.position=worldPosition+Vector3.up*promptHeight+transform.TransformVector(promptOffset);
        if(cameraView)promptRoot.rotation=cameraView.transform.rotation;
    }
}

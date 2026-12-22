using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
[AddComponentMenu("九命猫/金币计数器")]
public sealed class CasinoGoldCounter : MonoBehaviour
{
    public const string ResourceName="CasinoGoldCounter";
    [Header("文字")]
    [SerializeField] Font font;
    [SerializeField, Min(1)] int fontSize=25, minimumFontSize=14, symbolFontSize=20;
    [SerializeField] bool autoFit=true, useThousandsSeparator=true;
    [SerializeField] string currencySymbol="$";
    [SerializeField] Vector2 textOffset=new Vector2(51,0);
    [SerializeField, Min(0)] float rightPadding=10;
    [Header("图标 · 可替换 Sprite")]
    [SerializeField] Sprite coinSprite;
    [SerializeField] Vector2 iconOffset=new Vector2(24,0), iconSize=new Vector2(26,26);
    [Header("颜色")]
    [SerializeField] Color backgroundColor=new Color(.065f,.035f,.09f,.94f);
    [SerializeField] Color numberColor=new Color(1,.84f,.44f), iconColor=new Color(1,.69f,.24f);
    [SerializeField] Color symbolColor=new Color(.28f,.13f,.03f), pickupHighlight=new Color(1,1,.7f);
    [Header("拾取时的 Q 弹")]
    [SerializeField, Range(0,.8f)] float pulseAmplitude=.3f;
    [SerializeField, Min(.05f)] float pulseDuration=.65f;
    [SerializeField, Min(0)] float pulseDamping=8;
    [SerializeField, Min(0)] float pulseFrequency=22;
    [Header("编辑模式预览 · 不影响游戏金币")]
    [SerializeField, Min(0)] int previewAmount=30;
    [Header("子对象引用 · 通常无需修改")]
    [SerializeField] Text amountText, symbolText;
    [SerializeField] RectTransform pulseRoot;
    [SerializeField] Image background, accent;
    Font fallbackFont;
    float pulseAge=10;
    int displayAmount;
    bool appearanceDirty=true;
    Vector2 appliedSize;
    public bool HasVisuals => pulseRoot&&background&&accent&&symbolText&&amountText;
    public float CurrentScale => pulseRoot?pulseRoot.localScale.x:1;
    public bool PreviewAnimating => pulseAge<pulseDuration;

    public static CasinoGoldCounter Create(Transform parent,Font fallback)
    {
        var prefab=Resources.Load<CasinoGoldCounter>(ResourceName);
        CasinoGoldCounter counter;
        if(prefab)counter=Instantiate(prefab,parent,false);
        else
        {
            var root=new GameObject("Gold Counter",typeof(RectTransform),typeof(CasinoGoldCounter));
            root.transform.SetParent(parent,false);
            var rect=root.GetComponent<RectTransform>();
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(24,-74);rect.sizeDelta=new Vector2(210,46);
            counter=root.GetComponent<CasinoGoldCounter>();
        }
        counter.BuildVisuals(fallback);
        return counter;
    }
    static T Ensure<T>(T current,string name,Transform parent) where T:Component
    {
        if(current)return current;
        var child=parent.Find(name);
        if(child&&child.TryGetComponent<T>(out var found))return found;
        var obj=new GameObject(name,typeof(RectTransform),typeof(T));obj.transform.SetParent(parent,false);
        return obj.GetComponent<T>();
    }
    public void BuildVisuals(Font fallback=null)
    {
        if(fallback)fallbackFont=fallback;
        background=Ensure(background,"Gold Counter Pulse",transform);
        pulseRoot=background.rectTransform;
        accent=Ensure(accent,"Coin Badge",pulseRoot);
        symbolText=Ensure(symbolText,"Coin Symbol",pulseRoot);
        amountText=Ensure(amountText,"Gold Amount",pulseRoot);
        ApplyAppearance();
    }
    public void SetFallbackFont(Font fallback)
    {
        if(fallbackFont==fallback)return;
        fallbackFont=fallback;appearanceDirty=true;
    }
    public void ApplyAppearance()
    {
        if(!HasVisuals)return;
        var rect=(RectTransform)transform;
        appliedSize=rect.rect.size;
        pulseRoot.anchorMin=pulseRoot.anchorMax=new Vector2(0,.5f);
        pulseRoot.pivot=new Vector2(0,.5f);pulseRoot.anchoredPosition=Vector2.zero;
        pulseRoot.sizeDelta=appliedSize;
        background.color=backgroundColor;background.raycastTarget=false;
        var badge=accent.rectTransform;badge.anchorMin=badge.anchorMax=new Vector2(0,.5f);
        badge.anchoredPosition=iconOffset;badge.sizeDelta=iconSize;
        badge.localRotation=Quaternion.Euler(0,0,coinSprite?0:45);
        accent.sprite=coinSprite;accent.preserveAspect=true;accent.color=iconColor;accent.raycastTarget=false;
        Font chosen=font?font:fallbackFont?fallbackFont:Resources.Load<Font>(CasinoText.DefaultFont);
        if(!chosen)chosen=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        symbolText.font=amountText.font=chosen;
        symbolText.text=coinSprite?"":currencySymbol;
        symbolText.fontSize=Mathf.Max(1,symbolFontSize);symbolText.color=symbolColor;
        symbolText.alignment=TextAnchor.MiddleCenter;symbolText.raycastTarget=false;
        var symbol=symbolText.rectTransform;symbol.anchorMin=symbol.anchorMax=new Vector2(0,.5f);
        symbol.anchoredPosition=iconOffset;symbol.sizeDelta=iconSize*1.25f;
        var number=amountText.rectTransform;number.anchorMin=number.anchorMax=new Vector2(0,.5f);
        number.pivot=new Vector2(0,.5f);number.anchoredPosition=textOffset;
        number.sizeDelta=new Vector2(Mathf.Max(1,appliedSize.x-textOffset.x-rightPadding),Mathf.Max(1,appliedSize.y-6));
        amountText.fontSize=Mathf.Max(1,fontSize);amountText.color=numberColor;
        amountText.alignment=TextAnchor.MiddleLeft;amountText.raycastTarget=false;
        amountText.resizeTextForBestFit=autoFit;
        amountText.resizeTextMinSize=Mathf.Clamp(minimumFontSize,1,fontSize);
        amountText.resizeTextMaxSize=Mathf.Max(1,fontSize);
        if(!Application.IsPlaying(gameObject))displayAmount=previewAmount;
        WriteAmount();appearanceDirty=false;
    }
    void WriteAmount()
    {
        if(!amountText)return;
        string text=displayAmount.ToString(useThousandsSeparator?"N0":"0",System.Globalization.CultureInfo.InvariantCulture);
        if(amountText.text!=text)amountText.text=text;
    }
    public void Present(int amount,bool pickup)
    {
        displayAmount=amount;
        if(appearanceDirty)ApplyAppearance();
        WriteAmount();
        if(pickup){pulseAge=0;Animate(0);}
    }
    public void PreviewPickup()
    {
        if(!HasVisuals)BuildVisuals();
        displayAmount=previewAmount;WriteAmount();pulseAge=0;Animate(0);
    }
    public void ResetPulse()
    {
        pulseAge=pulseDuration;
        if(pulseRoot)pulseRoot.localScale=Vector3.one;
        if(accent)accent.color=iconColor;
    }
    public void StepEditorPreview(float delta)
    {
        if(Application.IsPlaying(gameObject))return;
        Animate(Mathf.Clamp(delta,0,.1f));
    }
    void Animate(float delta)
    {
        if(!HasVisuals)return;
        pulseAge+=delta;
        float wave=pulseAge<pulseDuration?pulseAmplitude*Mathf.Exp(-pulseDamping*pulseAge)*Mathf.Cos(pulseFrequency*pulseAge):0;
        pulseRoot.localScale=new Vector3(1+wave,1+wave,1);
        accent.color=Color.Lerp(iconColor,pickupHighlight,Mathf.Max(0,wave)*3);
    }
    void OnEnable(){displayAmount=previewAmount;appearanceDirty=true;ResetPulse();}
    void OnValidate(){fontSize=Mathf.Max(1,fontSize);appearanceDirty=true;}
    void OnRectTransformDimensionsChange(){appearanceDirty=true;}
    void OnDisable(){ResetPulse();}
    void Update()
    {
        if(HasVisuals&&(appearanceDirty||appliedSize!=((RectTransform)transform).rect.size))ApplyAppearance();
        if(Application.IsPlaying(gameObject))Animate(Time.unscaledDeltaTime);
    }
}

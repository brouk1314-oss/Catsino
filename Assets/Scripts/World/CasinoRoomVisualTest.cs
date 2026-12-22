using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public sealed class CasinoRoomVisualTest : MonoBehaviour
{
    public Font font;
    public Color background=new Color(.035f,.025f,.055f),panelColor=new Color(.06f,.04f,.09f,.96f);
    public float panSpeed=10,orbitSpeed=.18f,zoomSpeed=.0015f;
    public RectTransform panel;
    public Text roomLabel;
    public Dropdown roomSelector;
    public Button closeButton,frameButton,applyButton;
    public Text applyStatus;
    Func<CasinoRoomLayout,string> applyStyle;
    CasinoRoomLayout[] rooms;
    Transform model,worldRoot;
    Camera previewCamera;
    Vector3 focus;
    float distance=35;
    Action closed;
    Scene previewScene;
    UnityEngine.Random.State randomState;
    bool active;
    public int SelectedRoom {get;private set;}
    public bool IsVisualOnly => true;

    public void BuildInterface(Font chosenFont)
    {
        font=chosenFont;
        var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=500;
        var scale=gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1280,720);
        gameObject.AddComponent<GraphicRaycaster>();
        var p=new GameObject("Room Test Controls",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        p.transform.SetParent(transform,false);panel=p.GetComponent<RectTransform>();panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(0,1);panel.anchoredPosition=new Vector2(16,-16);panel.sizeDelta=new Vector2(310,300);p.GetComponent<Image>().color=panelColor;
        MakeText("Heading","ROOM VISUAL TEST",new Vector2(16,-12),new Vector2(278,32),23);
        roomLabel=MakeText("Room Name","Select a room",new Vector2(16,-46),new Vector2(278,30),19);
        frameButton=MakeButton("Frame Room","Frame Room",new Vector2(16,-126),new Vector2(134,36));
        closeButton=MakeButton("Return","Return / Esc",new Vector2(160,-126),new Vector2(134,36));
        applyButton=MakeButton("Apply Room Style","Apply to Current Room",new Vector2(16,-168),new Vector2(278,36));
        applyStatus=MakeText("Apply Status","Enter a game room to enable Apply.",new Vector2(16,-207),new Vector2(278,30),14);
        MakeText("Controls","VISUAL ONLY - no progress or rewards\nRMB drag: orbit / Wheel: zoom\nWASD: pan",new Vector2(16,-241),new Vector2(278,56),14);
        var dropdownObject=new GameObject("Room Selector",typeof(RectTransform),typeof(Image),typeof(Dropdown));
        dropdownObject.transform.SetParent(panel,false);var dr=dropdownObject.GetComponent<RectTransform>();SetRect(dr,new Vector2(16,-82),new Vector2(278,34));dropdownObject.GetComponent<Image>().color=new Color(.25f,.15f,.32f);
        roomSelector=dropdownObject.GetComponent<Dropdown>();roomSelector.targetGraphic=dropdownObject.GetComponent<Image>();
        var caption=MakeText("Selected Room","Choose room",Vector2.zero,new Vector2(262,34),17,dr);roomSelector.captionText=caption;
        var template=new GameObject("Template",typeof(RectTransform),typeof(Image),typeof(CanvasGroup),typeof(ScrollRect));template.transform.SetParent(dr,false);
        var tr=template.GetComponent<RectTransform>();tr.anchorMin=new Vector2(0,0);tr.anchorMax=new Vector2(1,0);tr.pivot=new Vector2(.5f,1);tr.anchoredPosition=Vector2.zero;tr.sizeDelta=new Vector2(0,240);template.GetComponent<Image>().color=panelColor;
        var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(Mask));viewport.transform.SetParent(tr,false);Stretch(viewport.GetComponent<RectTransform>());viewport.GetComponent<Mask>().showMaskGraphic=false;
        var content=new GameObject("Content",typeof(RectTransform));content.transform.SetParent(viewport.transform,false);var cr=content.GetComponent<RectTransform>();cr.anchorMin=new Vector2(0,1);cr.anchorMax=new Vector2(1,1);cr.pivot=new Vector2(.5f,1);cr.sizeDelta=new Vector2(0,34);
        var item=new GameObject("Item",typeof(RectTransform),typeof(Image),typeof(Toggle));item.transform.SetParent(cr,false);var ir=item.GetComponent<RectTransform>();ir.anchorMin=new Vector2(0,0);ir.anchorMax=new Vector2(1,1);ir.sizeDelta=Vector2.zero;item.GetComponent<Image>().color=new Color(.3f,.2f,.38f);
        var it=MakeText("Item Label","Room",new Vector2(10,0),new Vector2(258,34),17,ir);var toggle=item.GetComponent<Toggle>();toggle.targetGraphic=item.GetComponent<Image>();toggle.graphic=null;
        var scroll=template.GetComponent<ScrollRect>();scroll.content=cr;scroll.viewport=viewport.GetComponent<RectTransform>();scroll.horizontal=false;
        roomSelector.template=tr;roomSelector.itemText=it;template.SetActive(false);
    }
    Text MakeText(string name,string value,Vector2 position,Vector2 size,int fontSize,Transform parent=null)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));go.transform.SetParent(parent?parent:panel,false);
        SetRect(go.GetComponent<RectTransform>(),position,size);var t=go.GetComponent<Text>();t.font=font;t.fontSize=fontSize;t.text=value;t.color=Color.white;t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=11;t.resizeTextMaxSize=fontSize;return t;
    }
    Button MakeButton(string name,string value,Vector2 pos,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(panel,false);SetRect(go.GetComponent<RectTransform>(),pos,size);
        go.GetComponent<Image>().color=new Color(.3f,.19f,.37f);var button=go.GetComponent<Button>();button.targetGraphic=go.GetComponent<Image>();
        var text=MakeText("Label",value,Vector2.zero,size,17,go.transform);text.alignment=TextAnchor.MiddleCenter;return button;
    }
    static void SetRect(RectTransform rect,Vector2 pos,Vector2 size){rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=pos;rect.sizeDelta=size;}
    static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    public void Initialize(CasinoRoomLayout[] sources,Camera sourceCamera,Action onClosed)
    {
        randomState=UnityEngine.Random.state;closed=onClosed;rooms=Array.FindAll(sources,r=>r);
        previewScene=SceneManager.CreateScene("Room Visual Test - Temporary "+GetInstanceID());SceneManager.MoveGameObjectToScene(gameObject,previewScene);
        worldRoot=new GameObject("Room Test World").transform;SceneManager.MoveGameObjectToScene(worldRoot.gameObject,previewScene);
        var c=new GameObject("Visual Test Camera");c.transform.SetParent(worldRoot,false);previewCamera=c.AddComponent<Camera>();previewCamera.CopyFrom(sourceCamera);previewCamera.enabled=true;previewCamera.targetTexture=null;previewCamera.depth=sourceCamera.depth+100;previewCamera.cullingMask=1<<31;previewCamera.clearFlags=CameraClearFlags.SolidColor;previewCamera.backgroundColor=background;previewCamera.transform.rotation=sourceCamera.transform.rotation;previewCamera.orthographic=false;previewCamera.fieldOfView=sourceCamera.fieldOfView;
        var lightObject=new GameObject("Preview Light");lightObject.transform.SetParent(worldRoot,false);var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.cullingMask=1<<31;lightObject.transform.rotation=Quaternion.Euler(50,-30,0);
        if(!FindFirstObjectByType<EventSystem>()){var e=new GameObject("Preview EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));e.transform.SetParent(worldRoot,false);}
        roomSelector.ClearOptions();roomSelector.AddOptions(new System.Collections.Generic.List<string>(Array.ConvertAll(rooms,r=>r.DisplayName)));
        roomSelector.onValueChanged.AddListener(SelectRoom);frameButton.onClick.AddListener(FrameRoom);closeButton.onClick.AddListener(Close);
        active=true;if(rooms.Length>0)SelectRoom(0);else roomLabel.text="No room prefabs configured.";
    }
    public void SelectRoom(int index)
    {
        if(index<0||index>=rooms.Length)return;
        if(model){model.gameObject.SetActive(false);Destroy(model.gameObject);}
        SelectedRoom=index;model=Instantiate(rooms[index],worldRoot).transform;model.position=new Vector3(10000,0,10000);
        foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
        foreach(var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
        roomLabel.text=rooms[index].DisplayName;FrameRoom();
    }
    public void FrameRoom()
    {
        if(!model)return;var renderers=model.GetComponentsInChildren<Renderer>();var bounds=new Bounds(model.position,Vector3.one);
        foreach(var r in renderers)if(r.enabled)bounds.Encapsulate(r.bounds);
        focus=bounds.center;float halfAngle=previewCamera.fieldOfView*Mathf.Deg2Rad*.5f;distance=Mathf.Clamp(Mathf.Max(8f,bounds.extents.magnitude/Mathf.Tan(halfAngle)*1.3f),2f,120f);PositionCamera();
    }
    void PositionCamera(){previewCamera.transform.position=focus-previewCamera.transform.forward*distance;}
    void Update()
    {
        if(!active||!previewCamera)return;
        var keys=Keyboard.current;var mouse=Mouse.current;
        if(keys!=null)
        {
            Vector3 right=previewCamera.transform.right,forward=Vector3.Cross(right,Vector3.up);forward.y=right.y=0;
            focus+=(right.normalized*((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0))+forward.normalized*((keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0)))*panSpeed*Time.unscaledDeltaTime;
        }
        if(mouse!=null&&!RectTransformUtility.RectangleContainsScreenPoint(panel,mouse.position.ReadValue()))
        {
            if(mouse.rightButton.isPressed){Vector2 delta=mouse.delta.ReadValue()*orbitSpeed;var angles=previewCamera.transform.eulerAngles;previewCamera.transform.rotation=Quaternion.Euler(Mathf.Clamp(angles.x-delta.y,10,85),angles.y+delta.x,0);}
            distance=Mathf.Clamp(distance*Mathf.Exp(-mouse.scroll.ReadValue().y*zoomSpeed),2f,120f);
        }
        PositionCamera();
    }
    public void Close()
    {
        if(!active)return;active=false;UnityEngine.Random.state=randomState;var callback=closed;closed=null;callback?.Invoke();if(Application.isPlaying)SceneManager.UnloadSceneAsync(previewScene);
    }

    public void ConfigureApply(Func<CasinoRoomLayout,string> callback,bool available)
    {
        applyStyle=callback;
        if(!applyButton)return;
        applyButton.interactable=available;
        applyStatus.text=available?"Replace active room visuals only.":"Enter a game room to enable Apply.";
        applyButton.onClick.AddListener(()=>
        {
            if(applyStyle!=null&&rooms.Length>0)applyStatus.text=applyStyle(rooms[SelectedRoom]);
        });
    }
}

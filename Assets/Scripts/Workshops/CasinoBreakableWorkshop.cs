using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[AddComponentMenu("九命猫/破碎物件测试工作台")]
public sealed class CasinoBreakableWorkshop : MonoBehaviour
{
    [Header("测试舞台")] public Transform previewRoot;
    public Camera stageCamera;
    [Header("拖入待测试的环境物件预制体")] public GameObject[] testPrefabs = new GameObject[0];
    public string[] displayNames = new string[0];
    [Min(0)] public int selectedIndex;
    [Header("仅用于测试，不修改原预制体")] public bool overrideSeverity;
    [Range(.25f,4f)] public float testSeverity = 1f;
    [Header("相机控制")] [Range(10f,80f)] public float orbitPitch = 42f;
    public float orbitYaw = 42f;
    [Min(2f)] public float cameraDistance = 11f;
    [Range(20f,90f)] public float fieldOfView = 50f;
    [Min(.5f)] public float minimumDistance = 2f;
    [Min(2f)] public float maximumDistance = 35f;
    [Min(.1f)] public float orbitSensitivity = .25f;
    [Min(.1f)] public float zoomSensitivity = .8f;
    [Header("中文界面字体（可选）")] public Font chineseFont;
    Font fallbackFont;
    Vector2 selectionScroll;
    CasinoBreakable current;
    Vector3 cameraFocus = Vector3.up;
    public GameObject SelectedPrefab => testPrefabs != null && selectedIndex >= 0 && selectedIndex < testPrefabs.Length ? testPrefabs[selectedIndex] : null;
    public string SelectedDisplayName => displayNames != null && selectedIndex >= 0 && selectedIndex < displayNames.Length && !string.IsNullOrEmpty(displayNames[selectedIndex]) ? displayNames[selectedIndex] : (SelectedPrefab ? SelectedPrefab.name : "未选择预制体");
    public CasinoBreakable Current => current;
    void Start() { if (Application.isPlaying) SpawnSelected(); }
    void Update()
    {
        if (!Application.isPlaying) return;
        var keys=Keyboard.current; var mouse=Mouse.current;
        if(keys!=null)
        {
            if(keys.tabKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame)Next(1);
            if(keys.leftArrowKey.wasPressedThisFrame)Next(-1);
            if(keys.rKey.wasPressedThisFrame)SpawnSelected();
            if(keys.digit1Key.wasPressedThisFrame)Hit(Vector3.forward);
            if(keys.digit2Key.wasPressedThisFrame)Hit(Vector3.back);
            if(keys.digit3Key.wasPressedThisFrame)Hit(Vector3.left);
            if(keys.digit4Key.wasPressedThisFrame)Hit(Vector3.right);
        }
        if(mouse!=null)
        {
            if(mouse.rightButton.isPressed){Vector2 delta=mouse.delta.ReadValue();orbitYaw+=delta.x*orbitSensitivity;orbitPitch=Mathf.Clamp(orbitPitch-delta.y*orbitSensitivity,10f,80f);}
            float wheel=mouse.scroll.ReadValue().y;
            if(mouse.position.ReadValue().x>330f) ApplyScrollZoom(wheel);
            if(mouse.leftButton.wasPressedThisFrame && mouse.position.ReadValue().x>330f && stageCamera && current && !current.IsBroken)
            {
                Ray ray=stageCamera.ScreenPointToRay(mouse.position.ReadValue());
                if(Physics.Raycast(ray,out RaycastHit hit,100f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<CasinoBreakable>()==current)
                    current.Break(hit.point,ray.direction);
            }
        }
        UpdateCamera();
    }
    public void ApplyScrollZoom(float wheel)
    {
        if(!stageCamera || Mathf.Abs(wheel)<.001f)return;
        float steps=Mathf.Clamp(wheel/120f,-4f,4f);
        float nearest=Mathf.Max(.5f,minimumDistance);
        float farthest=Mathf.Max(nearest,maximumDistance);
        cameraDistance=Mathf.Clamp(cameraDistance*Mathf.Pow(1f+zoomSensitivity*.35f,-steps),nearest,farthest);
        UpdateCamera();
    }
    void UpdateCamera()
    {
        if(!stageCamera)return;
        stageCamera.orthographic=false;
        stageCamera.fieldOfView=Mathf.Clamp(fieldOfView,20f,90f);
        var rotation=Quaternion.Euler(orbitPitch,orbitYaw,0f);
        stageCamera.transform.rotation=rotation;
        cameraDistance=Mathf.Clamp(cameraDistance,Mathf.Max(.5f,minimumDistance),Mathf.Max(minimumDistance,maximumDistance));
        stageCamera.transform.position=cameraFocus-stageCamera.transform.forward*cameraDistance;
    }
    public void FrameCurrent()
    {
        if(!stageCamera||!previewRoot)return;
        Bounds bounds=new Bounds(previewRoot.position+Vector3.up,Vector3.one*2f);bool found=false;
        foreach(var renderer in previewRoot.GetComponentsInChildren<Renderer>(true))
        {
            if(!renderer.enabled||!renderer.gameObject.activeInHierarchy||renderer is ParticleSystemRenderer||renderer is LineRenderer)continue;
            if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);
        }
        cameraFocus=bounds.center;
        float aspect=Mathf.Max(.5f,stageCamera.aspect);
        float verticalHalfAngle=Mathf.Clamp(fieldOfView,20f,90f)*Mathf.Deg2Rad*.5f;
        float horizontalHalfAngle=Mathf.Atan(Mathf.Tan(verticalHalfAngle)*aspect);
        float limitingAngle=Mathf.Min(verticalHalfAngle,horizontalHalfAngle);
        float framingDistance=bounds.extents.magnitude/Mathf.Tan(limitingAngle)*1.25f;
        cameraDistance=Mathf.Clamp(Mathf.Max(4f,framingDistance),Mathf.Max(.5f,minimumDistance),Mathf.Max(minimumDistance,maximumDistance));
        UpdateCamera();
    }
    public void Next(int step){if(testPrefabs==null||testPrefabs.Length==0)return;selectedIndex=(selectedIndex+step%testPrefabs.Length+testPrefabs.Length)%testPrefabs.Length;SpawnSelected();}
    public void SpawnSelected()
    {
        if(!Application.isPlaying||!previewRoot)return;
        for(int i=previewRoot.childCount-1;i>=0;i--){var child=previewRoot.GetChild(i).gameObject;child.SetActive(false);Destroy(child);}
        current=null;var prefab=SelectedPrefab;if(!prefab)return;
        var go=Instantiate(prefab,previewRoot,false);go.name="测试物件 - "+SelectedDisplayName;go.transform.localPosition=Vector3.zero;
        current=go.GetComponent<CasinoBreakable>();if(!current)current=go.GetComponentInChildren<CasinoBreakable>();
        if(current&&overrideSeverity)current.severity=testSeverity;
        FrameCurrent();
    }
    public void Hit(Vector3 incomingDirection)
    {
        if(!Application.isPlaying||!current||current.IsBroken)return;
        var center=current.GetComponent<Collider>();
        Vector3 point=center?center.bounds.center-incomingDirection.normalized*center.bounds.extents.magnitude:current.transform.position;
        current.Break(point,incomingDirection);
    }
    void OnGUI()
    {
        if(!Application.isPlaying)return;
        if(!chineseFont && !fallbackFont) fallbackFont=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",16);
        var oldFont=GUI.skin.font;GUI.skin.font=chineseFont?chineseFont:fallbackFont;
        GUILayout.BeginArea(new Rect(12,12,310,Mathf.Min(Screen.height-24,590)),GUI.skin.box);
        GUILayout.Label("破碎物件测试工作台");
        if(current)GUILayout.Label($"击打次数：{current.HitCount} / {current.hitsToBreak}");
        GUILayout.Label("当前测试："+SelectedDisplayName);
        GUILayout.Label(testPrefabs==null||testPrefabs.Length==0?"0 / 0":(selectedIndex+1)+" / "+testPrefabs.Length);
        GUILayout.Label("单独选择测试物件：");
        selectionScroll=GUILayout.BeginScrollView(selectionScroll,GUILayout.Height(105));
        if(testPrefabs!=null)for(int n=0;n<testPrefabs.Length;n++)
        {
            int option=n;
            if(GUILayout.Button((n==selectedIndex?"● ":"○ ")+(displayNames!=null&&n<displayNames.Length&&!string.IsNullOrEmpty(displayNames[n])?displayNames[n]:(testPrefabs[n]?testPrefabs[n].name:"空槽"))))
            { selectedIndex=option;SpawnSelected(); }
        }
        GUILayout.EndScrollView();
        GUILayout.BeginHorizontal();if(GUILayout.Button("上一个"))Next(-1);if(GUILayout.Button("下一个"))Next(1);GUILayout.EndHorizontal();
        if(GUILayout.Button("重置物件 [R]"))SpawnSelected();
        if(GUILayout.Button("相机聚焦"))FrameCurrent();
        GUILayout.Space(8);GUILayout.Label("选择击碎方向：");
        GUILayout.BeginHorizontal();if(GUILayout.Button("前方 [1]"))Hit(Vector3.forward);if(GUILayout.Button("后方 [2]"))Hit(Vector3.back);GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();if(GUILayout.Button("左侧 [3]"))Hit(Vector3.left);if(GUILayout.Button("右侧 [4]"))Hit(Vector3.right);GUILayout.EndHorizontal();
        GUILayout.Space(8);
        GUILayout.Space(8);overrideSeverity=GUILayout.Toggle(overrideSeverity,"覆盖破碎强度（仅测试）");
        if(overrideSeverity){GUILayout.Label("破碎强度："+testSeverity.ToString("0.00"));testSeverity=GUILayout.HorizontalSlider(testSeverity,.25f,4f);if(current&&!current.IsBroken)current.severity=testSeverity;}
        GUILayout.Label("鼠标左键：击打模型 | 右键：旋转视角");
        GUILayout.Label("滚轮：缩放 | Tab：切换物件");
        GUILayout.EndArea();GUI.skin.font=oldFont;
    }
}

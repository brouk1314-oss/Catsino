using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;

public sealed class CasinoWeaponStudio:EditorWindow
{
    const string Path="Assets/Scenes/WeaponWorkshop.unity";
    [SerializeField] CasinoBalance draft,baseline;
    CasinoBalance live;
    [SerializeField] int index;
    Vector2 scroll;
    GameObject preview,source;
    CasinoCharacterStage stage;
    string[] Names=>draft.weapons.Select(w=>w.weapon).ToArray();
    CasinoBalance.WeaponTuning Item=>draft.weapons[index];
    static string Json(CasinoBalance.WeaponTuning w)=>JsonUtility.ToJson(w);
    int[] Changes()=>Enumerable.Range(0,draft.weapons.Length).Where(i=>Json(draft.weapons[i])!=Json(baseline.weapons[i])).ToArray();

    [MenuItem("Tools/NinelifeCat/工作台/武器工作台")]
    public static void Open(){
        var win=GetWindow<CasinoWeaponStudio>("武器工作台");
        win.minSize=new Vector2(360,420);
    }
    [MenuItem("Tools/NinelifeCat/场景/武器工作台")]
    public static void OpenStage(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(SceneManager.GetActiveScene().path!=Path){
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(Path);
        }
        Open();
        Frame();
    }
    [InitializeOnLoadMethod]
    static void Connect(){
        EditorSceneManager.sceneOpened+=(scene,mode)=>{
            if(scene.path!=Path||mode!=OpenSceneMode.Single)return;
            EditorApplication.delayCall+=()=>{
                if(!EditorApplication.isPlayingOrWillChangePlaymode&&SceneManager.GetActiveScene().path==Path){Open();Frame();}
            };
        };
    }
    static void Frame(){
        var v=SceneView.lastActiveSceneView;
        if(v)v.LookAt(new Vector3(0,.8f,-1.6f),Quaternion.Euler(14,160,0),2.6f);
    }
    void OnEnable(){
        if(draft && !EditorUtility.IsPersistent(draft)) draft.hideFlags &= ~HideFlags.NotEditable;
        live=Resources.Load<CasinoBalance>(CasinoBalance.ResourceName);
        if(live && (!draft||!baseline))Reload();
        EditorApplication.playModeStateChanged+=Play;
    }
    void Play(PlayModeStateChange state){
        if(state==PlayModeStateChange.ExitingEditMode && draft && SceneManager.GetActiveScene().path==Path){
            SessionState.SetString("Nine.Weapon",Item.weapon);
            SessionState.SetString("Nine.WeaponDraft",Json(Item));
            ClearPreview();
        }
        if(state==PlayModeStateChange.EnteredEditMode)SessionState.EraseString("Nine.WeaponDraft");
    }
    void ClearPreview(){if(preview)DestroyImmediate(preview);source=null;}
    void OnDisable(){EditorApplication.playModeStateChanged-=Play;ClearPreview();}
    void OnDestroy(){
        if(draft)DestroyImmediate(draft);
        if(baseline)DestroyImmediate(baseline);
        SessionState.EraseString("Nine.WeaponDraft");
    }
    void Reload(){
        if(draft)DestroyImmediate(draft);
        if(baseline)DestroyImmediate(baseline);
        draft=Instantiate(live);
        baseline=Instantiate(live);
        draft.hideFlags=HideFlags.HideAndDontSave & ~HideFlags.NotEditable;
        baseline.hideFlags=HideFlags.HideAndDontSave;
        index=Mathf.Max(0,System.Array.IndexOf(Names,SessionState.GetString("Nine.Weapon","")));
        hasUnsavedChanges=false;
    }
    void Update(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!draft||SceneManager.GetActiveScene().path!=Path)return;
        if(!stage)stage=FindFirstObjectByType<CasinoCharacterStage>();
        if(!stage||!stage.display)return;
        if(source!=Item.heldModel || !preview){
            ClearPreview();
            source=Item.heldModel;
            if(!source)return;
            preview=Instantiate(source,stage.display,false);
            foreach(var t in preview.GetComponentsInChildren<Transform>(true))t.gameObject.hideFlags=HideFlags.HideAndDontSave;
        }
        preview.transform.SetLocalPositionAndRotation(Item.holdPosition,Quaternion.Euler(Item.holdRotation));
    }
    bool Conflict(int[] ids)=>ids.Any(i=>i>=live.weapons.Length||Json(live.weapons[i])!=Json(baseline.weapons[i]));
    public override void SaveChanges(){
        var ids=Changes();
        if(Conflict(ids)){ShowNotification(new GUIContent("共享配置有冲突，请重新载入"));return;}
        Undo.RecordObject(live,"应用武器配置");
        foreach(int i in ids)JsonUtility.FromJsonOverwrite(Json(draft.weapons[i]),live.weapons[i]);
        EditorUtility.SetDirty(live);
        AssetDatabase.SaveAssetIfDirty(live);
        Reload();
        base.SaveChanges();
    }
    void OnGUI(){
        NineStudio.Head(8);
        if(!draft||!live)return;
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)){
            if(SceneManager.GetActiveScene().path!=Path){
                if(NineStudio.Action("打开武器工作台场景")){OpenStage();GUIUtility.ExitGUI();}
            }else{
                using(new EditorGUILayout.HorizontalScope()){
                    if(NineStudio.Action("聚焦展台"))Frame();
                    if(stage)stage.spin=GUILayout.Toggle(stage.spin,"旋转","Button");
                    if(stage&&GUILayout.Button("正面")){stage.spin=false;stage.Rotate(0);}
                    if(NineStudio.Action("运行草稿测试"))EditorApplication.isPlaying=true;
                }
            }
            index=EditorGUILayout.Popup("测试武器",index,Names);
            SessionState.SetString("Nine.Weapon",Item.weapon);
            EditorGUILayout.HelpBox("运行后使用原角色移动与攻击操作，F1 重置。未绑定音频时使用提示音。音频仅在武器测试场景播放。",MessageType.None);
            scroll=EditorGUILayout.BeginScrollView(scroll);
            using(var data=new SerializedObject(draft)){
                var p=data.FindProperty("weapons").GetArrayElementAtIndex(index);
                var end=p.GetEndProperty();
                bool enter=true;
                while(p.NextVisible(enter)&&!SerializedProperty.EqualContents(p,end)){
                    enter=false;
                    if(p.name!="weapon")EditorGUILayout.PropertyField(p,true);
                }
                data.ApplyModifiedProperties();
            }
            EditorGUILayout.EndScrollView();
            var ids=Changes();
            hasUnsavedChanges=ids.Length>0;
            saveChangesMessage="保存武器草稿至共享配置？";
            GUILayout.Label("待应用 "+ids.Length+"  "+string.Join("、",ids.Select(i=>draft.weapons[i].weapon)),EditorStyles.wordWrappedLabel);
            bool conflict=Conflict(ids);
            if(conflict)EditorGUILayout.HelpBox("共享武器已被修改，请核对后重新载入。",MessageType.Warning);
            using(new EditorGUILayout.HorizontalScope()){
                if(NineStudio.Action("重新载入")&&(!hasUnsavedChanges||EditorUtility.DisplayDialog("重新载入","丢弃全部武器草稿？","丢弃","取消")))Reload();
                using(new EditorGUI.DisabledScope(!hasUnsavedChanges||conflict))
                    if(NineStudio.PublishButton("应用到共享配置并保存")&&EditorUtility.DisplayDialog("武器工作台","更新正式局和 Gym 共用的配置？","保存","取消"))SaveChanges();
            }
        }
    }
}
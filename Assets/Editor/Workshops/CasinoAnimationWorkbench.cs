using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

public sealed class CasinoAnimationWorkbench : EditorWindow
{
    const string ScenePath="Assets/Scenes/AnimationWorkshop.unity";
    GameObject model;
    Animator animator;
    AnimationClip[] clips;
    int selected;
    float time, speed=1;
    bool playing, loop=true;
    double last;
    Vector2 scroll;

    [MenuItem("九命猫/角色/动画工作台")]
    public static void OpenWindow()
    {
        var w=GetWindow<CasinoAnimationWorkbench>("动画工作台");
        w.minSize=new Vector2(660,490);
        w.Show();
    }
    [MenuItem("九命猫/角色/打开动画工作台场景")]
    public static void OpenStage()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(ScenePath);
        OpenWindow();
        SceneView.lastActiveSceneView?.LookAt(new Vector3(0,1,0),Quaternion.Euler(12,180,0),2.6f,true,true);
    }
    void OnEnable()
    {
        EditorApplication.update+=Tick;
        EditorSceneManager.sceneOpened+=SceneOpened;
        last=EditorApplication.timeSinceStartup;
    }
    void OnDisable()
    {
        EditorApplication.update-=Tick;
        EditorSceneManager.sceneOpened-=SceneOpened;
        if(AnimationMode.InAnimationMode()) AnimationMode.StopAnimationMode();
    }
    void SceneOpened(Scene scene,OpenSceneMode mode)
    {
        if(scene.path==ScenePath)Repaint();
    }
    void Ensure()
    {
        if(SceneManager.GetActiveScene().path!=ScenePath)return;
        var stage=GameObject.Find("动画预览模型");
        if(stage && !model)
        {
            model=stage.transform.childCount>0?stage.transform.GetChild(0).gameObject:null;
            animator=model?model.GetComponentInChildren<Animator>(true):null;
        }
        if(model && !animator) animator=model.GetComponentInChildren<Animator>(true);
        if(animator && (clips==null||clips.Length==0))
            clips=animator.runtimeAnimatorController?animator.runtimeAnimatorController.animationClips.Distinct().ToArray():new AnimationClip[0];
    }
    void Tick()
    {
        double now=EditorApplication.timeSinceStartup;
        float dt=(float)(now-last);
        last=now;
        if(!playing||EditorApplication.isPlayingOrWillChangePlaymode)return;
        Ensure();
        if(clips==null||clips.Length==0||!clips[selected])return;
        time+=dt*speed;
        float length=clips[selected].length;
        if(time>length)
        {
            if(loop)time%=length;
            else{time=length;playing=false;}
        }
        Sample();
        Repaint();
        SceneView.RepaintAll();
    }
    void Sample()
    {
        Ensure();
        if(!model||clips==null||clips.Length==0||!clips[selected])return;
        if(!AnimationMode.InAnimationMode())AnimationMode.StartAnimationMode();
        AnimationMode.BeginSampling();
        AnimationMode.SampleAnimationClip(animator.gameObject,clips[selected],time);
        AnimationMode.EndSampling();
    }
    void OnGUI()
    {
        NineStudio.Head(10);
        if(SceneManager.GetActiveScene().path!=ScenePath)
        {
            EditorGUILayout.HelpBox("打开动画工作台场景，查看模型与时间轴。",MessageType.Info);
            if(NineStudio.Action("打开动画工作台场景"))OpenStage();
            return;
        }
        Ensure();
        if(!model){EditorGUILayout.HelpBox("预览模型缺失。",MessageType.Warning);return;}
        using var view=new EditorGUILayout.ScrollViewScope(scroll);
        scroll=view.scrollPosition;
        GUILayout.Label("预览对象",EditorStyles.boldLabel);
        EditorGUILayout.ObjectField(model,typeof(GameObject),true);
        if(NineStudio.Action("聚焦模型"))
        {
            Selection.activeGameObject=model;
            SceneView.lastActiveSceneView?.FrameSelected();
        }
        GUILayout.Space(10);
        GUILayout.Label("动画片段",EditorStyles.boldLabel);
        if(clips==null||clips.Length==0){EditorGUILayout.HelpBox("Controller 中没有动画片段。",MessageType.Warning);return;}
        for(int i=0;i<clips.Length;i++)
            if(GUILayout.Toggle(selected==i,clips[i].name+"   "+clips[i].length.ToString("0.00")+" 秒",EditorStyles.miniButton))
                if(selected!=i){selected=i;time=0;playing=false;Sample();}
        GUILayout.Space(10);
        float length=clips[selected].length;
        EditorGUI.BeginChangeCheck();
        time=EditorGUILayout.Slider("时间轴",time,0,length);
        if(EditorGUI.EndChangeCheck())Sample();
        using(new EditorGUILayout.HorizontalScope())
        {
            if(NineStudio.Action(playing?"暂停":"播放")){playing=!playing;last=EditorApplication.timeSinceStartup;}
            if(NineStudio.Action("回到开头")){playing=false;time=0;Sample();}
        }
        speed=EditorGUILayout.Slider("播放速度",speed,.1f,2f);
        loop=EditorGUILayout.Toggle("循环预览",loop);
        EditorGUILayout.HelpBox("预览只改变编辑器中的临时姿势。抽奖片段在游戏里播放一次后返回 Idle。",MessageType.None);
    }
}

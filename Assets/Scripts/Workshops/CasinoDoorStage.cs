using UnityEngine;

public sealed class CasinoDoorStage : MonoBehaviour
{
    public CasinoDoorWorkshop settings;
    public GameObject fallback, reference;
    public bool boss;
    public bool locked=true;
    CasinoDoorView gate;
    void Start()
    {
        if(reference)reference.SetActive(false);
        var profile=boss?settings.boss:settings.combat;
        var map=Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");
        gate=new GameObject("门预览").AddComponent<CasinoDoorView>();
        gate.transform.SetParent(transform,false);
        gate.transform.localPosition=Vector3.up*profile.height*.5f;
        gate.Build(profile,map?map.corridorWidth:4.5f,fallback);
        gate.Pose(locked?1:0);
    }
    void Update(){
        if(UnityEngine.InputSystem.Keyboard.current?.spaceKey.wasPressedThisFrame==true)locked=!locked;
        gate.SetLocked(locked);
    }
}
using UnityEngine;

public sealed partial class CasinoPrototype
{
    bool weaponGym;
    float labTotal, labLast, labStart;
    int labHits;
    string labAction;
    AudioSource labAudio;
    AudioClip[] labSounds;

    void StartWeaponGym()
    {
        string selected = Weapons[0];
#if UNITY_EDITOR
        selected = UnityEditor.SessionState.GetString("Nine.Weapon", selected);
        var json=UnityEditor.SessionState.GetString("Nine.WeaponDraft","");
        if(json.Length>0 && balance.FindWeapon(selected)!=null){
            if(!balance.name.EndsWith("(Clone)"))balance=Instantiate(balance);
            JsonUtility.FromJsonOverwrite(json,balance.FindWeapon(selected));
        }
#endif
        Weapon item = CreateWeapon(0,-1);
        for(int i=0;i<Weapons.Length;i++)
        {
            if(Weapons[i]==selected) item=CreateWeapon(i,-1);
            if(i>=VariantNames.Length) continue;
            for(int j=0;j<VariantNames[i].Length;j++)
                if(VariantNames[i][j]==selected) item=CreateWeapon(i,j);
        }
        bag.Clear();
        bag.Add(item);
        rule=-1;
        labTotal=labLast=0;
        labHits=0;
        labAction="等待攻击";
        if(!labAudio)
        {
            labAudio=gameObject.AddComponent<AudioSource>();
            if(!FindFirstObjectByType<AudioListener>()) view.gameObject.AddComponent<AudioListener>();
            labSounds=new AudioClip[3];
            for(int i=0;i<3;i++)
            {
                int n=i==1?11025:4400;
                var samples=new float[n];
                float hz=i==0?600:i==1?320:150;
                for(int j=0;j<n;j++){
                    float t=j/44100f;
                    samples[j]=.2f*Mathf.Sin(6.283f*t*(hz-500*t))*Mathf.Pow(1f-j/(float)n,3);
                }
                labSounds[i]=AudioClip.Create("试听 "+i,n,1,44100,false);
                labSounds[i].SetData(samples,0);
            }
        }
        StartFight(false,gymEncounter:true);
    }

    void LabSound(AudioClip clip,int index)
    {
        if(!weaponGym || !labAudio) return;
        labAudio.PlayOneShot(clip?clip:labSounds[index]);
    }

    void LabPanel()
    {
        if(bag.Count==0)return;
        GUILayout.BeginArea(new Rect(14,Screen.height*.28f,240,200),GUI.skin.box);
        GUILayout.Label("武器测试  /  "+WeaponName(bag[0]));
        GUILayout.Label(labAction);
        GUILayout.Label($"命中 {labHits} 次    最近 {labLast:0.##}");
        GUILayout.Label($"累计 {labTotal:0.##}    DPS {labTotal/Mathf.Max(1,Time.time-labStart):0.##}");
        GUILayout.Label("无限能量    F1  重置测试");
        GUILayout.EndArea();
    }
}
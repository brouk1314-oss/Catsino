using UnityEngine;
using UnityEngine.UI;
using System;

[ExecuteAlways, AddComponentMenu("九命猫/全 UI 调试台")]
public sealed class CasinoUiWorkshop : MonoBehaviour
{
    public enum View { HUD, Home, Loadout, Route, Shop, Magician, Event,  Loot, Replace, Won, Lost, Skills, Codex, Gym, Developer, Tooltip, RoomClear, LowPower, DamageNumbers, RelicChest, ReelResult, GachaWeapon }
    [Header("预览界面 · 仅影响调试场景")]
    public View view=View.HUD;
    public bool showHudBehindPanels;
    [Header("正式游戏画布顺序 · 预览固定置顶")]
    public int gameCanvasSortingOrder=20;
    [Range(0,1)] public float healthFraction=.65f;
    [Min(1)] public float maximumHealth=110;
    [Min(0)] public int previewGold=1234;
    public int mapSeed=42;
    [Range(0,12)] public int previewRouteTier;
    public Vector3 weaponEnergy=new Vector3(.8f,.45f,.2f);
    [Range(0,2)] public int selectedWeapon;
    [Range(0,16)] public int previewStatusCount;
    [Header("正式资源实例 · 修改后用 Inspector 的保存按钮同步")]
    public CasinoChoiceCanvas interfaceView;
    public CasinoUiSettings settings;
    public CasinoGoldCounter gold;
    [Header("预览辅助对象 · 不会保存进正式界面")]
    public RectTransform damageRoot;
    public Text normalDamage,criticalDamage,lowPowerDamage;
    [Header("Relic chest preview - edits apply to the game prefab")]
    public CasinoRelicChest relicChest;
    [Header("扭蛋武器名称提示 · 独立预制体")]
    public CasinoGachaWeaponNamePopup gachaWeaponPopup;
    public CasinoPrototype.Relic previewRelic = CasinoPrototype.Relic.SpringFist;
    public bool previewRelicTooltip = true;
    bool dirty=true,animating;
    float elapsed;
    CasinoUiPanelMotion motion;
    public bool Animating => animating;
    public CasinoCombatHud Hud => interfaceView?interfaceView.GetComponentInChildren<CasinoCombatHud>(true):null;
    public CasinoReelResultNotice ReelResult => interfaceView?interfaceView.GetComponentInChildren<CasinoReelResultNotice>(true):null;
    public CasinoRoomClearBanner Banner => interfaceView?interfaceView.GetComponentInChildren<CasinoRoomClearBanner>(true):null;
    public CasinoLowPowerWarning Warning => interfaceView?interfaceView.GetComponentInChildren<CasinoLowPowerWarning>(true):null;
    public GameObject CurrentPanel
    {
        get
        {
            if(view==View.GachaWeapon&&gachaWeaponPopup)return gachaWeaponPopup.gameObject;
            if(view==View.ReelResult&&ReelResult)return ReelResult.gameObject;
            if(view==View.RelicChest && relicChest)
            {
                var canvas=relicChest.GetComponentInChildren<Canvas>(true);
                return canvas?canvas.gameObject:relicChest.gameObject;
            }
            if(!interfaceView)return null;
            string key=view.ToString();
            var panel=Array.Find(interfaceView.Panels,p=>p.key==key);
            return panel==null?Hud?Hud.gameObject:null:panel.root;
        }
    }
    void OnEnable(){dirty=true;}
    void OnValidate(){dirty=true;}
    void OnDisable(){StopAnimation();}
    void Update(){if(dirty)Refresh();if(Application.IsPlaying(gameObject)&&animating)Advance(Time.unscaledDeltaTime);}
    public void Refresh()
    {
        StopAnimation();dirty=false;
        if(!interfaceView)return;
        interfaceView.GetComponent<Canvas>().sortingOrder=10000;
        var hud=Hud;var banner=Banner;var warning=Warning;
        if(banner)banner.Hide();if(warning)warning.StopPreview();
        string key=view.ToString();
        foreach(var p in interfaceView.Panels)if(p.root)p.root.SetActive(p.key==key);
        bool showHud=showHudBehindPanels||view==View.HUD||view==View.Tooltip||view==View.LowPower||view==View.RoomClear||view==View.DamageNumbers||view==View.RelicChest||view==View.ReelResult;
        if(hud)
        {
            hud.gameObject.SetActive(true);
            hud.Begin(maximumHealth*healthFraction,maximumHealth);
            hud.Reel(0,"hud.reel.0.0","增益","伤害 +25%",true,interfaceView.ReelColor(0));
            hud.Reel(1,"hud.reel.1.0","减益","移动速度 -20%",true,interfaceView.ReelColor(1));
            hud.Reel(2,"hud.reel.2.0","规则","躲避地面火焰",true,interfaceView.ReelColor(2));
            hud.Weapon(0,"weapon.0","长剑","近战武器\n伤害 +10 · 暴击率 +5%",Mathf.Clamp01(weaponEnergy.x),selectedWeapon==0);
            hud.Weapon(1,"weapon.1","手枪","远程武器 · 点击开火",Mathf.Clamp01(weaponEnergy.y),selectedWeapon==1);
            hud.Weapon(2,"weapon.2","法杖","元素武器",Mathf.Clamp01(weaponEnergy.z),selectedWeapon==2);
            for(int i=0;i<previewStatusCount;i++)hud.AddStatus("relic.frenzy","狂热","短时间提升攻击速度");
            hud.End();
            if(view==View.Tooltip&&hud.WeaponSlots.Length>0)hud.ShowTooltip(hud.WeaponSlots[0]);
            hud.gameObject.SetActive(showHud);
            var minimap=hud.GetComponentInChildren<CasinoDungeonMinimap>(true);
            if(minimap){var ds=Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");if(ds)minimap.SetMap(CasinoDungeonGraph.Generate(mapSeed,CasinoDungeonGraph.Kind.Combat,false,ds,1),0);}
        }
        if(gold){gold.gameObject.SetActive(true);gold.ApplyAppearance();gold.Present(previewGold,false);}
        if(view==View.Route)
        {
            var route=interfaceView.GetComponentInChildren<CasinoRouteMap>(true);
            if(route)
            {
                var state=UnityEngine.Random.state;UnityEngine.Random.InitState(mapSeed);
                route.Initialize(null);route.ResetMap();route.PreviewAtTier(previewRouteTier);UnityEngine.Random.state=state;
                var scroll=route.GetComponentInChildren<ScrollRect>(true);
                if(scroll&&previewRouteTier==0)scroll.verticalNormalizedPosition=1;
            }
        }
        if(damageRoot)damageRoot.gameObject.SetActive(view==View.DamageNumbers);
        CasinoUiWorkshopSamples.Apply(interfaceView,view);
        if(ReelResult){if(view==View.ReelResult)ReelResult.PreviewStatic();else ReelResult.Hide();}
        if(gachaWeaponPopup){if(view==View.GachaWeapon)gachaWeaponPopup.Preview();else gachaWeaponPopup.Hide();}
        PreviewRelicChest();
        if(view==View.LowPower&&warning)warning.Preview(0);
        if(view==View.RoomClear&&banner)banner.gameObject.SetActive(true);
        if(view==View.DamageNumbers&&settings)
        {
            DamagePose(normalDamage,settings.damageNumberLifetime*.2f,false,false,new Vector2(-.8f,-.4f),-140);
            DamagePose(criticalDamage,settings.damageNumberLifetime*.2f,true,false,new Vector2(.7f,-.5f),0);
            DamagePose(lowPowerDamage,settings.damageNumberLifetime*.2f,false,true,new Vector2(.8f,.3f),140);
        }
    }
    public void PlayAnimation()
    {
        StopAnimation();elapsed=0;animating=true;
        if(view==View.ReelResult){if(ReelResult)ReelResult.Preview();else animating=false;}
        else if(view==View.RelicChest&&relicChest){relicChest.PreviewClosed();relicChest.OpenChest();}
        else if(view==View.RoomClear){if(Banner)Banner.Play();}
        else if(view==View.LowPower){if(Warning)Warning.Preview(0);}
        else if(view==View.HUD){if(gold)gold.PreviewPickup();}
        else if(view!=View.DamageNumbers)
        {motion=CurrentPanel?CurrentPanel.GetComponent<CasinoUiPanelMotion>():null;if(motion)motion.PlayPreview();else animating=false;}
    }
    public void Advance(float dt)
    {
        if(!animating)return;
        dt=Mathf.Clamp(dt,0,.1f);elapsed+=dt;
        if(view==View.ReelResult){if(ReelResult){ReelResult.Step(dt);if(ReelResult.Finished)animating=false;}else animating=false;}
        else if(view==View.RelicChest){if(!relicChest)animating=false;else{relicChest.Advance(dt);if(relicChest.State==CasinoRelicChest.ChestState.Open){relicChest.ShowTooltip(previewRelicTooltip);animating=false;}}}
        else if(view==View.RoomClear){if(!Banner||Banner.Advance(dt))animating=false;}
        else if(view==View.LowPower){if(Warning)Warning.Preview(elapsed);if(elapsed>4)StopAnimation();}
        else if(view==View.HUD){if(gold&&!Application.IsPlaying(gold.gameObject))gold.StepEditorPreview(dt);if(!gold||!gold.PreviewAnimating)animating=false;}
        else if(view==View.DamageNumbers)
        {
            DamagePose(normalDamage,elapsed,false,false,new Vector2(-.8f,-.4f),-140);
            DamagePose(criticalDamage,elapsed,true,false,new Vector2(.7f,-.5f),0);
            DamagePose(lowPowerDamage,elapsed,false,true,new Vector2(.8f,.3f),140);
            if(elapsed>settings.damageNumberLifetime/Mathf.Max(.05f,settings.lowPowerDamageNumberSpeed)+.2f)StopAnimation();
        }
        else if(motion){if(!Application.IsPlaying(motion.gameObject))motion.Advance(dt);if(!motion.Playing)animating=false;}
        else animating=false;
    }
    void PreviewRelicChest()
    {
        if (!relicChest) return;
        bool visible = view == View.RelicChest;
        relicChest.gameObject.SetActive(visible);
        if (!visible) return;
        CasinoText.Load(settings ? settings.textCatalog : null);
        var balance = Resources.Load<CasinoBalance>(CasinoBalance.ResourceName);
        string key = "relic." + previewRelic.ToString().ToLowerInvariant();
        string title = CasinoText.T(key);
        string detail = "Relic effect";
        if (balance)
        {
            switch (previewRelic)
            {
                case CasinoPrototype.Relic.SpringFist: detail=CasinoText.T("hud.relic.spring",balance.springFistDamageMultiplier);break;
                case CasinoPrototype.Relic.Frenzy: detail=CasinoText.T("hud.relic.frenzy",balance.frenzyMultiplier,balance.frenzyDuration,balance.frenzyPenaltyMultiplier*100,balance.frenzyPenaltyDuration,0);break;
                case CasinoPrototype.Relic.Tempo: detail=CasinoText.T("hud.relic.tempo",balance.tempoStartMultiplier*100,balance.tempoEndMultiplier*100,balance.tempoRampSeconds);break;
                case CasinoPrototype.Relic.ElementalBurst: detail=CasinoText.T("hud.relic.elemental",balance.elementalBurstThreshold,balance.elementalBurstDamage,balance.elementalBurstRadius,balance.elementalBurstCooldown);break;
                case CasinoPrototype.Relic.Afterimage: detail=CasinoText.T("hud.relic.echo",balance.afterimageDelay,balance.afterimageLifetime);break;
                case CasinoPrototype.Relic.MultiHand: detail=CasinoText.T("hud.relic.multi");break;
                case CasinoPrototype.Relic.DashRush: detail=CasinoText.T("hud.relic.dash",balance.postDashSpeedBonus*100,balance.postDashSpeedDuration);break;
            }
        }
        string placeholder = "?";
        var def = Hud ? Hud.IconFor(key) : null;
        if (def != null) placeholder = def.placeholder;
        relicChest.Configure((int)previewRelic,def!=null?def.sprite:null,placeholder,title,detail,
            settings&&settings.font?settings.font:Resources.Load<Font>(CasinoText.DefaultFont),null);
        relicChest.OpenChest();
        relicChest.Advance(10f);
        relicChest.ShowTooltip(previewRelicTooltip);
    }

    void DamagePose(Text text,float seconds,bool critical,bool lowPower,Vector2 direction,float x)
    {
        if(!text||!settings)return;
        float lifetime=settings.damageNumberLifetime/(lowPower?Mathf.Clamp(settings.lowPowerDamageNumberSpeed,.05f,1):1);
        float t=seconds/Mathf.Max(.01f,lifetime);
        CasinoDamageNumberMotion.Evaluate(settings,t,direction,out Vector2 offset,out float opacity);
        text.rectTransform.anchoredPosition=new Vector2(x+offset.x,-offset.y);
        text.font=settings.font?settings.font:Resources.Load<Font>(CasinoText.DefaultFont);
        text.fontSize=Mathf.RoundToInt(settings.damageNumberSize*(critical?settings.criticalNumberScale:1));
        var color=lowPower?settings.lowPowerDamageNumberColor:critical?settings.criticalNumberColor:settings.damageNumberColor;
        color.a*=t<=1?opacity:0;text.color=color;
    }
    public void StopAnimation()
    {
        animating=false;
        if(motion)motion.Restore();motion=null;
        if(gold)gold.ResetPulse();
        if(Banner)Banner.Hide();
        if(Warning)Warning.StopPreview();
        if(ReelResult)ReelResult.Hide();
    }
}

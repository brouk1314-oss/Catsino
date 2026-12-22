using UnityEngine;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    CasinoGachaMachine exitMachine;
    CasinoGachaWeaponNamePopup gachaWeaponPopup;
    readonly Weapon[] gachaOffers=new Weapon[3];
    bool gachaRewardPending;
    bool InExitRoom => dungeon!=null&&cat&&dungeon.rooms.Exists(r=>r.kind==CasinoDungeonGraph.Kind.Exit&&r.bounds.Contains(new Vector2(cat.position.x,cat.position.z)));

    void ResetExitRoom(){if(gachaWeaponPopup)gachaWeaponPopup.Hide();exitMachine=null;relicChest=null;chapterRelicPending=false;gachaRewardPending=false;System.Array.Clear(gachaOffers,0,gachaOffers.Length);}
    void BuildExitRoom(int index,Transform parent)
    {
        if(IsChapterServiceExit) { BuildChapterExit(dungeon.rooms[index],parent); return; }
        var source=dungeonSettings.exitRoomPrefab?dungeonSettings.exitRoomPrefab:Resources.Load<CasinoGachaMachine>("CasinoGachaMachine");
        if(!source)return;
        var room=dungeon.rooms[index];int from=dungeon.links.Find(l=>l.a==index||l.b==index).a;
        if(from==index)from=dungeon.links.Find(l=>l.a==index||l.b==index).b;
        Vector3 toward=(dungeon.rooms[from].Center-room.Center).normalized;
        exitMachine=Instantiate(source,parent,false);exitMachine.name="Exit Room - Gacha and Exit";
        exitMachine.Place(room.Center,toward,room.bounds.size,view);
        if(!gachaWeaponPopup){var prefab=Resources.Load<CasinoGachaWeaponNamePopup>("CasinoGachaWeaponNamePopup");if(prefab)gachaWeaponPopup=Instantiate(prefab,transform,false);}
        if(gachaWeaponPopup)gachaWeaponPopup.Hide();

        BuildRelicChest(room,parent);
    }
    void UpdateExitInteraction(bool pressed)
    {
        if(IsChapterServiceExit)
        {
            if(gachaWeaponPopup)gachaWeaponPopup.Hide();
            if(dungeon.BattlesCleared && Vector3.Distance(cat.position,ChapterExitCenter)<3 && pressed) CompleteDungeonLevel();
            return;
        }
        if(!exitMachine){if(gachaWeaponPopup)gachaWeaponPopup.Hide();return;}
        if(relicChest && relicChest.PanelOpen){exitMachine.ShowPrompt(null,Vector3.zero);if(gachaWeaponPopup)gachaWeaponPopup.Hide();return;}
        exitMachine.SetAvailable(dungeon.BattlesCleared);
        if(!dungeon.BattlesCleared){if(gachaWeaponPopup)gachaWeaponPopup.Hide();return;}
        int offer=-1;bool machine=false,exit=false;Vector3 target=Vector3.zero;
        float best=exitMachine.interactionDistance*exitMachine.interactionDistance;
        float Distance(Vector3 point){Vector3 delta=cat.position-point;delta.y=0;return delta.sqrMagnitude;}
        if(exitMachine.CurrentState==CasinoGachaMachine.State.Ready &&
            dungeon.rooms.Exists(r=>r.kind==CasinoDungeonGraph.Kind.Combat))
        {
            float distance=Distance(exitMachine.transform.position);
            if(distance<best){best=distance;machine=true;target=exitMachine.transform.position;}
        }
        bool chest=false;
        if(relicChest && relicChest.CanOpen)
        {
            float distance=Distance(relicChest.transform.position);
            if(distance<best){best=distance;machine=false;offer=-1;chest=true;target=relicChest.transform.position;}
        }
        if(exitMachine.CurrentState==CasinoGachaMachine.State.Offering)
            foreach(var orb in exitMachine.Orbs)
            {
                if(!orb||!orb.Landed)continue;float distance=Distance(orb.transform.position);
                if(distance<best){best=distance;machine=false;chest=false;offer=orb.OfferIndex;target=orb.transform.position;}
            }
        if(exitMachine.exitMarker)
        {
            float distance=Distance(exitMachine.exitMarker.position);
            if(distance<best){machine=false;chest=false;offer=-1;exit=true;target=exitMachine.exitMarker.position;}
        }
        if(gachaWeaponPopup){if(offer>=0)gachaWeaponPopup.Show(WeaponDisplayName(gachaOffers[offer]));else gachaWeaponPopup.Hide();}
        string message=chest?"E - Open Relic Chest":exit?T("exit.interact"):offer>=0?"E - Take Weapon":machine?T("gacha.interact"):null;
        exitMachine.ShowPrompt(message,target);
        if(!pressed)return;
        if(chest){relicChest.OpenChest();exitMachine.ShowPrompt(null,target);return;}
        if(exit){CompleteDungeonLevel();return;}
        if(machine)
        {
            RollWeaponOffers();var icons=new Sprite[3];var colors=new Color[3];
            System.Array.Copy(offers,gachaOffers,3);
            for(int i=0;i<3;i++)
            {
                icons[i]=Tuning(offers[i])?.icon;
                if(!icons[i]&&combatHud)icons[i]=combatHud.IconFor("weapon."+offers[i].type)?.sprite;
                colors[i]=WeaponRarityColor(offers[i].rarity);
            }
            exitMachine.Activate(icons,colors,view);
        }
        else if(offer>=0)
        {
            System.Array.Copy(gachaOffers,offers,3);
            pendingOffer=offer;gachaRewardPending=true;
            if(bag.Count<3){bag.Add(offers[offer]);FinishWeaponReward();}
            else {phase=Phase.Replace;exitMachine.ShowPrompt(null,target);if(gachaWeaponPopup)gachaWeaponPopup.Hide();}
        }
    }
    void FinishGachaReward()
    {
        gachaRewardPending=false;if(gachaWeaponPopup)gachaWeaponPopup.Hide();exitMachine.Consume();phase=Phase.Explore;
    }
}

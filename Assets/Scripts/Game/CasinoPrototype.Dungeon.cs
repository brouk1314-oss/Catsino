using UnityEngine;
using UnityEngine.InputSystem;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    CasinoDungeonGraph dungeon;
    CasinoDungeonSettings dungeonSettings;
    CasinoDungeonMinimap dungeonMap;
    int dungeonRoom=-1,dungeonCombatRoom=-1;
    bool dungeonElite;
    CasinoDoorWorkshop doorSettings;
    readonly System.Collections.Generic.List<CasinoDoorView> dungeonDoors=new System.Collections.Generic.List<CasinoDoorView>();
    Vector3 CombatCenter => dungeon!=null&&dungeonCombatRoom>=0?dungeon.rooms[dungeonCombatRoom].Center:Vector3.zero;

    void ResetDungeonState()
    {
        chapterRewardGranted=false;
        ResetBarVisit();ResetExitRoom();dungeon=null;dungeonRoom=dungeonCombatRoom=-1;dungeonDoors.Clear();
        if(dungeonMap)dungeonMap.SetMap(null,-1);
        if(arena)arena.gameObject.SetActive(true);
    }

    void BeginDungeon(CasinoRouteMap.RoomType type)
    {
        ClearActors();arena.gameObject.SetActive(false);
        chapterRewardGranted=false;
        dungeonSettings=Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings");
        if(!dungeonSettings)dungeonSettings=ScriptableObject.CreateInstance<CasinoDungeonSettings>();
        dungeonElite=type==CasinoRouteMap.RoomType.ToughBattle;
        dungeon=CasinoDungeonGraph.Generate(Random.Range(0,int.MaxValue),type==CasinoRouteMap.RoomType.Shop?CasinoDungeonGraph.Kind.Shop:
            type==CasinoRouteMap.RoomType.Event?CasinoDungeonGraph.Kind.Event:CasinoDungeonGraph.Kind.Combat,type==CasinoRouteMap.RoomType.Boss,dungeonSettings,
            null);
        dungeonDoors.Clear();
        doorSettings=Resources.Load<CasinoDoorWorkshop>("CasinoDoorWorkshop");
        if(!doorSettings)doorSettings=ScriptableObject.CreateInstance<CasinoDoorWorkshop>();
        BuildDungeonGeometry();dungeonRoom=0;phase=Phase.Explore;boss=false;
        BuildCat(dungeon.rooms[0].Center);PlayerStats.RefillDash();
        if(choiceCanvas)dungeonMap=choiceCanvas.GetComponentInChildren<CasinoDungeonMinimap>(true);
        if(dungeonMap)dungeonMap.SetMap(dungeon,0);
    }

    void BuildDungeonGeometry()
    {
        var root=new GameObject("Generated Dungeon - Rooms and Corridors").transform;root.SetParent(actors,false);
        var templates=new System.Collections.Generic.Dictionary<CasinoDungeonGraph.Room,CasinoRoomLayout>();
        foreach(var r in dungeon.rooms)if(r.kind==CasinoDungeonGraph.Kind.Combat){var t=DrawRoom();if(t){templates[r]=t;r.bounds=new Rect(r.bounds.center-t.Dimensions*.5f,t.Dimensions);}}
        dungeon.RebuildCorridors(dungeonSettings.corridorWidth);
        foreach(var corridor in dungeon.corridors)
        {
            if (art && art.environmentStyle && art.environmentStyle.BuildCorridor(corridor, root)) continue;
            DungeonArtBox("Corridor Floor",new Vector3(corridor.center.x,-.18f,corridor.center.y),new Vector3(corridor.width,.3f,corridor.height),dungeonSettings.floor*.8f,root);
            if(corridor.width<corridor.height)
            {
                foreach(int side in new[]{-1,1})DungeonArtBox("Corridor Rail",new Vector3(corridor.center.x+side*corridor.width*.5f,.2f,corridor.center.y),new Vector3(.25f,.4f,corridor.height),dungeonSettings.wall,root);
            }
            else foreach(int side in new[]{-1,1})DungeonArtBox("Corridor Rail",new Vector3(corridor.center.x,.2f,corridor.center.y+side*corridor.height*.5f),new Vector3(corridor.width,.4f,.25f),dungeonSettings.wall,root);
        }
        for(int i=0;i<dungeon.rooms.Count;i++)
        {
            var room=dungeon.rooms[i];var group=new GameObject(i+" - "+room.kind).transform;group.SetParent(root,false);
            Color tint=room.kind==CasinoDungeonGraph.Kind.Shop?Gold*.35f:room.kind==CasinoDungeonGraph.Kind.Boss?Red*.4f:dungeonSettings.floor;
            CasinoRoomShell shell = null; CasinoRoomLayout layout=null;
            if(room.kind==CasinoDungeonGraph.Kind.Combat)
            {
                CasinoRoomLayout template;templates.TryGetValue(room,out template);if(template)
                {
                    layout=Instantiate(template,group,false);layout.transform.position=room.Center;
                    layout.transform.localScale=new Vector3(room.bounds.width/template.Dimensions.x,1,room.bounds.height/template.Dimensions.y);
                    shell = layout.GetComponent<CasinoRoomShell>();
                }
            }
            var carpet=layout ? layout.GetComponent<CasinoCarpetRoute>() : null;
            if(!carpet){carpet=group.gameObject.AddComponent<CasinoCarpetRoute>();carpet.fallbackMaterial=CasinoCarpetRoute.DefaultRedMaterial;}
            var exits=new System.Collections.Generic.List<Vector2Int>();
            foreach(var dir in CasinoCarpetRoute.Directions)
                if(dungeon.links.Exists(l=>(l.a==i&&dungeon.rooms[l.b].cell-room.cell==dir)||(l.b==i&&dungeon.rooms[l.a].cell-room.cell==dir)))exits.Add(dir);
            var carpetAnchor=new GameObject("地毯定位（房间中心）").transform;
            carpetAnchor.SetParent(group,false);
            carpetAnchor.position=room.Center;
            CasinoCarpetRoute.Build(carpet,carpetAnchor,exits.ToArray(),new Vector2(room.bounds.width,room.bounds.height));
            if (!shell || !shell.HasFloor)
                DungeonArtBox("Room Floor",room.Center+Vector3.down*.18f,new Vector3(room.bounds.width,.3f,room.bounds.height),tint,group);
            foreach(var direction in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
            {
                bool opening=dungeon.links.Exists(l=>(l.a==i&&dungeon.rooms[l.b].cell-room.cell==direction)||(l.b==i&&dungeon.rooms[l.a].cell-room.cell==direction));
                if(opening)
                {
                    var profile=doorSettings.For(room.kind);
                    bool battle=room.kind==CasinoDungeonGraph.Kind.Combat||room.kind==CasinoDungeonGraph.Kind.Boss;
                    if(battle||profile.frame||profile.ornament)
                    {
                        var gate=new GameObject("Door "+direction).AddComponent<CasinoDoorView>();
                        gate.transform.SetParent(group,false);
                        gate.transform.position=room.Center+new Vector3(direction.x*room.bounds.width*.5f,profile.height*.5f,direction.y*room.bounds.height*.5f);
                        gate.transform.rotation=Quaternion.LookRotation(new Vector3(direction.x,0,direction.y));
                        var fallback=art&&art.environmentStyle?art.environmentStyle.Module("Combat Door - Locked"):null;
                        if(!fallback&&art)fallback=art.combatDoor;
                        gate.Build(profile,dungeonSettings.corridorWidth,battle?fallback:null);
                        gate.room=i;
                        dungeonDoors.Add(gate);
                    }
                }
                if (shell && shell.FindSide(direction) != null)
                {
                    shell.SetConnected(direction, opening);
                    continue;
                }
                bool horizontal=direction.y!=0;
                float length=horizontal?room.bounds.width:room.bounds.height;
                Vector3 center=room.Center+new Vector3(direction.x*room.bounds.width*.5f,0,direction.y*room.bounds.height*.5f);
                float gap=opening?dungeonSettings.corridorWidth:0;
                if(!opening)Wall(center,length,horizontal,group);
                else
                {
                    float segment=(length-gap)*.5f;
                    Vector3 axis=horizontal?Vector3.right:Vector3.forward;
                    Wall(center-axis*(gap*.5f+segment*.5f),segment,horizontal,group);
                    Wall(center+axis*(gap*.5f+segment*.5f),segment,horizontal,group);
                }
            }
            if(room.kind==CasinoDungeonGraph.Kind.Shop) BuildChapterShop(room,group);
            else if(room.kind==CasinoDungeonGraph.Kind.Event)
                DungeonArtBox("Event Altar",room.Center+Vector3.up*.6f,new Vector3(2.2f,1.2f,1.2f),Purple,group);
            if(room.kind==CasinoDungeonGraph.Kind.Exit)
                BuildExitRoom(i,group);
        }
    }
    void Wall(Vector3 position,float length,bool horizontal,Transform parent)
    {
        DungeonArtBox("Wall",position+Vector3.up*dungeonSettings.wallHeight*.5f,
            horizontal?new Vector3(length,dungeonSettings.wallHeight,.45f):new Vector3(.45f,dungeonSettings.wallHeight,length),dungeonSettings.wall,parent);
    }

    Transform DungeonArtBox(string title, Vector3 position, Vector3 size, Color color, Transform parent)
    {
        var style = art ? art.environmentStyle : null;
        GameObject prefab = style ? style.Module(title) : null;
        if (!prefab) prefab = !art ? null : title switch
        {
            "Room Floor" => art.roomFloor,
            "Corridor Floor" => art.corridorFloor,
            "Corridor Rail" => art.corridorRail,
            "Wall" => art.wall,
            "Combat Door - Locked" => art.combatDoor,
            "Shop Counter" => art.shopCounter,
            "Event Altar" => art.eventAltar,
            _ => null
        };
        if (!prefab)
        {
            var box = Box(title, position, size, color, parent);
            var material = style ? style.Surface(title) : null;
            if (material) box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }
        var root = new GameObject(title).transform;
        root.SetParent(parent, false);
        root.localPosition = position;
        root.localScale = size;
        if ((title=="Wall"||title=="Corridor Rail")&&size.z>size.x)
        {
            var visual=Instantiate(prefab,root,false).transform;
            visual.localRotation=Quaternion.Euler(0,90,0);
        }
        else AddVisual(prefab, root);
        return root;
    }
    void TickDungeon(float dt)
    {
        for(int i=effects.Count-1;i>=0;i--)if(Time.time>=effectEnds[i])
        {if(effects[i])Destroy(effects[i].gameObject);effects.RemoveAt(i);effectEnds.RemoveAt(i);}
        HandlePlayer(dt);UpdateWeaponEffects(dt);UpdateShots(dt);
        if(exitMachine&&!InExitRoom)exitMachine.ShowPrompt(null,Vector3.zero);
        if(gachaWeaponPopup&&!InExitRoom)gachaWeaponPopup.Hide();
        for(int i=0;i<dungeon.rooms.Count;i++)
        {
            var room=dungeon.rooms[i];Rect inner=room.bounds;
            if(!inner.Contains(new Vector2(cat.position.x,cat.position.z)))continue;
            dungeonRoom=i;if(dungeonMap)dungeonMap.SetMap(dungeon,i);
            if(!room.cleared&&(room.kind==CasinoDungeonGraph.Kind.Combat||room.kind==CasinoDungeonGraph.Kind.Boss)&&
                doorSettings.For(room.kind).CanStart(inner,cat.position,room.Center,room.kind==CasinoDungeonGraph.Kind.Boss))StartDungeonCombat(i);
            else if(room.kind==CasinoDungeonGraph.Kind.Exit)
                UpdateExitInteraction(Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame);
            else if(room.kind==CasinoDungeonGraph.Kind.Shop)
            {
                VisitChapterShop(room);
                UpdateBarInteraction(Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame);
            }
            else if(room.kind==CasinoDungeonGraph.Kind.Event&&
                ((!room.cleared&&Vector3.Distance(cat.position,room.Center)<3)||(Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)))
            {
                phase=Phase.Event;
            }
            break;
        }
    }
    void StartDungeonCombat(int index)
    {
        dungeonCombatRoom=index;var room=dungeon.rooms[index];
        boss=room.kind==CasinoDungeonGraph.Kind.Boss;eliteRoom=dungeonElite;
        PrepareDeveloperRoomRule(boss);phase=Phase.Fight;
        ClearEncounterObjects();ResetWeaponRoom();ResetRoomRules();
        lastHurt=Time.time;hurtUntil=rageUntil=charge=sigilTime=rageDamage=0;shield=false;
        PlayerStats.RefillDash();
        InitializeRuleVisuals();
        // Reuse each module's editable enemy spawn markers in world coordinates.
        roomSpawnPositions.Clear();
        foreach(var layout in actors.GetComponentsInChildren<CasinoRoomLayout>())
            if(Vector3.Distance(layout.transform.position,room.Center)<1&&layout.enemySpawns!=null)
                foreach(var point in layout.enemySpawns)if(point&&Vector3.Distance(point.position,cat.position)>3)roomSpawnPositions.Add(Clamp(point.position));
        if(boss)Spawn(Kind.Roulette,CombatCenter);
        else
        {
            var encounter=balance.EncounterAt(Mathf.Max(0,(routeMap?routeMap.CombatTier:1)-1));
            int count=Mathf.Max(1,encounter?.enemyCount??3)+Mathf.Max(0,balance.globalEnemyCountBonus)+(eliteRoom?Mathf.Max(0,encounter?.extraEnemies??2):0);
            for(int j=0;j<count;j++)Spawn(SelectFloorEnemy(encounter,j),EnemySpawn(j,count));
        }
        foreach(var door in dungeonDoors)if(door&&door.room==index)door.SetLocked(true);
    }
    void ClearEncounterObjects()
    {
        ClearRuleVisuals();
        if(rouletteRing)Destroy(rouletteRing.gameObject);rouletteRing=null;
        if(afterimage)Destroy(afterimage.gameObject);ResetBuildRoom();
        foreach(var flight in shieldFlights)if(flight.body)Destroy(flight.body.gameObject);
        foreach(var shot in shots)if(shot.body)Destroy(shot.body.gameObject);shots.Clear();
        foreach(var effect in effects)if(effect)Destroy(effect.gameObject);effects.Clear();effectEnds.Clear();
        foreach(var emitter in emitters)if(emitter.body)Destroy(emitter.body.gameObject);
        foreach(var chip in chipEffects)if(chip.body)Destroy(chip.body.gameObject);
        if(helper)Destroy(helper.gameObject);helper=null;
        if(fireArea)Destroy(fireArea.gameObject);fireArea=null;
        foreach(var weapon in bag)RemoveWeaponVisuals(weapon);
    }
    void MarkDungeonRoomClear()
    {
        if(dungeon==null||dungeonCombatRoom<0)return;
        bool firstClear=!dungeon.rooms[dungeonCombatRoom].cleared;
        dungeon.rooms[dungeonCombatRoom].cleared=true;
        // The map-node reward belongs to the whole level, not to each internal combat room.
        if(firstClear && dungeon.BattlesCleared) GrantChapterReward();
        if(dungeonMap)dungeonMap.SetMap(dungeon,dungeonRoom);
        if(exitMachine)exitMachine.SetAvailable(dungeon.BattlesCleared);
    }
    void ResumeDungeon()
    {
        foreach(var door in dungeonDoors)if(door&&door.room==dungeonCombatRoom)door.SetLocked(false);
        ClearEncounterObjects();boss=false;ResetWeaponRoom();dungeonCombatRoom=-1;phase=Phase.Explore;
    }
    void CompleteDungeonLevel()
    {
        if(exitMachine)exitMachine.Consume();
        Route();
    }
    void LeaveDungeonService()
    {
        if(dungeon==null){Route();return;}
        dungeon.rooms[dungeonRoom].cleared=true;phase=Phase.Explore;
    }
    Vector3 ClampDungeon(Vector3 position)
    {
        if((phase==Phase.Fight||phase==Phase.Clear||phase==Phase.Reels)&&dungeonCombatRoom>=0)
        {
            Rect r=dungeon.rooms[dungeonCombatRoom].bounds;
            return new Vector3(Mathf.Clamp(position.x,r.xMin+.7f,r.xMax-.7f),0,Mathf.Clamp(position.z,r.yMin+.7f,r.yMax-.7f));
        }
        return dungeon.Clamp(position);
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using static CasinoText;

public sealed class CasinoRouteMap : MonoBehaviour
{
    public enum RoomType { Entrance, Battle, Event, Shop, Boss, ToughBattle, End }
    public const int BattleFloors = CasinoMapGraph.TierCount;

    [Serializable]
    sealed class Node
    {
        public int tier;
        public int lane;
        public CasinoMapGraph.Reward reward;
        public Button button;
        public Text label;
        [NonSerialized] public RoomType type;
        [NonSerialized] public Sprite defaultSprite;
    }

    [Serializable]
    sealed class Link
    {
        public int from;
        public int to;
        public Image image;
        [NonSerialized] public bool open;
    }

    [SerializeField] Node[] nodes = Array.Empty<Node>();
    [SerializeField] Link[] links = Array.Empty<Link>();
    [SerializeField] ScrollRect scroll;
    [Header("房间类型贴图 · 留空使用节点自身的图片")]
    [SerializeField] Sprite battleSprite, eventSprite, bossSprite, toughBattleSprite;
    [UnityEngine.Serialization.FormerlySerializedAs("restSprite")]
    [SerializeField] Sprite shopSprite;
    [Header("自动路线排版 · 外层面板可直接用 Rect Transform 拖动")]
    [SerializeField, Min(100)] float contentHeight=2040;
    [SerializeField] float firstRowY=930,lastRowY=-930;
    [SerializeField, Min(20)] float laneSpacing=180;
    [SerializeField] Vector2 nodeSize=new Vector2(110,80),labelSize=new Vector2(172,36),labelOffset=new Vector2(0,-31);
    [Header("节点状态颜色")]
    [SerializeField] Color available = new Color(.95f, .65f, .32f);
    [SerializeField] Color currentColor = new Color(.51f, .81f, .65f);
    [SerializeField] Color visitedColor = new Color(.46f, .45f, .54f);
    [SerializeField] Color futureColor = new Color(.46f, .32f, .53f);
    [SerializeField] Color skippedColor = new Color(.22f, .18f, .27f);

    readonly HashSet<int> visited = new HashSet<int>();
    readonly HashSet<int> reachable = new HashSet<int>();
    readonly Queue<int> frontier = new Queue<int>();
    Action<RoomType> enterRoom;
    int current;
    bool choosing;
    int activeNodeCount;
    public int CurrentTier => current >= 0 && current < activeNodeCount ? nodes[current].tier : 0;

    public CasinoMapGraph.Reward CurrentReward => nodes[current].reward;
    public int CombatTier => CurrentTier > 5 ? Mathf.Min(8, CurrentTier - 1) : CurrentTier;

    void EnsureCapacity(int nodeCount, int linkCount)
    {
        var pool = new List<Node>(nodes);
        while(pool.Count < nodeCount)
        {
            var source=nodes[1];
            var button=Instantiate(source.button,source.button.transform.parent,false);
            button.name="Chapter Room " + pool.Count;
            var texts=button.GetComponentsInChildren<Text>(true);
            var node=new Node { button=button, label=texts[0], defaultSprite=source.defaultSprite };
            button.onClick=new Button.ButtonClickedEvent();
            int index=pool.Count;
            button.onClick.AddListener(()=>Select(index));
            pool.Add(node);
        }
        nodes=pool.ToArray();
        var strokes=new List<Link>(links);
        while(strokes.Count<linkCount)
        {
            var image=Instantiate(links[0].image,links[0].image.transform.parent,false);
            image.transform.SetAsFirstSibling();
            strokes.Add(new Link { image=image });
        }
        links=strokes.ToArray();
    }

    public void ResetMap()
    {
        CasinoRunSettings settings = Resources.Load<CasinoRunSettings>("CasinoRunSettings");
        Vector3 weights = settings ? settings.nodeWeights : new Vector3(65, 20, 15);
        var map = CasinoMapGraph.Generate(Random.Range(0, int.MaxValue), weights.x, weights.y, weights.z,
            settings ? settings.eliteChance : .15);
        EnsureCapacity(map.rooms.Count,map.edges.Count);
        if(scroll && scroll.content) scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);

        choosing = false;
        current = 0;
        visited.Clear();
        visited.Add(0);
        activeNodeCount = map.rooms.Count;
        float firstY = firstRowY, lastY = lastRowY;
        for (int i = 0; i < nodes.Length; i++)
        {
            nodes[i].button.gameObject.SetActive(i < activeNodeCount);
            if (i >= activeNodeCount) continue;
            var room = map.rooms[i];
            Node node = nodes[i];
            node.tier = room.tier;
            node.lane = room.lane;
            node.reward = room.reward;
            node.type = (RoomType)room.type;
            if (room.elite) node.type = RoomType.ToughBattle;
            int count = map.rooms.FindAll(other => other.tier == room.tier).Count;
            float x = (room.lane - (count - 1) * .5f) * laneSpacing;

            RectTransform rect = node.button.image.rectTransform;
            rect.sizeDelta = nodeSize;
            node.label.rectTransform.sizeDelta = labelSize;
            node.label.rectTransform.anchoredPosition = labelOffset;
            rect.anchoredPosition = new Vector2(x,
                Mathf.Lerp(firstY, lastY, room.tier / (float)CasinoMapGraph.LastTier));
        }
        for (int i = 0; i < links.Length; i++)
        {
            links[i].open = i < map.edges.Count;
            if (!links[i].open) continue;
            (links[i].from, links[i].to) = map.edges[i];
        }
        Refresh();
    }

    public void Initialize(Action<RoomType> onEnter)
    {
        enterRoom = onEnter;

        for (int i = 0; i < nodes.Length; i++)
        {
            int index = i;
            nodes[i].defaultSprite = nodes[i].button.image.sprite;
            nodes[i].button.onClick.AddListener(() => Select(index));
        }
    }

    public void PreviewAtTier(int tier)
    {
        if(activeNodeCount==0)return;
        tier=Mathf.Clamp(tier,0,CasinoMapGraph.LastTier);current=0;visited.Clear();visited.Add(0);
        for(int step=0;step<CasinoMapGraph.LastTier&&nodes[current].tier<tier;step++)
        {
            var edge=Array.Find(links,l=>l.open&&l.from==current);
            if(edge==null)break;current=edge.to;visited.Add(current);
        }
        Refresh();
        if(scroll&&scroll.content&&scroll.viewport)
        {
            Canvas.ForceUpdateCanvases();
            float overflow=scroll.content.rect.height-scroll.viewport.rect.height;
            float y=nodes[current].button.GetComponent<RectTransform>().anchoredPosition.y;
            scroll.verticalNormalizedPosition=overflow>0?Mathf.Clamp01((y+scroll.content.rect.height*.5f-90)/overflow):1;
        }
    }

    public void BeginSelection() => choosing = true;

    void OnEnable()
    {
        if (!Application.isPlaying || !scroll || !scroll.content || !scroll.viewport ||
            current < 0 || current >= nodes.Length) return;
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
        float y = nodes[current].button.GetComponent<RectTransform>().anchoredPosition.y;
        scroll.verticalNormalizedPosition = overflow > 0
            ? Mathf.Clamp01((y + scroll.content.rect.height * .5f - 90) / overflow)
            : 0;
        var smoothScroll = scroll.GetComponent<CasinoMapSmoothScroll>();
        if (!smoothScroll) smoothScroll = scroll.gameObject.AddComponent<CasinoMapSmoothScroll>();
        smoothScroll.ResetScroll();

    }

    void FindReachableNodes()
    {
        reachable.Clear();
        reachable.Add(current);
        frontier.Enqueue(current);
        while (frontier.Count > 0)
        {
            int index = frontier.Dequeue();
            foreach (Link link in links)
                if (link.open && link.from == index && reachable.Add(link.to))
                    frontier.Enqueue(link.to);
        }
    }

    bool IsAvailable(int index) => Array.Exists(links,
        link => link.open && link.from == current && link.to == index);

    void Select(int index)
    {
        if (!choosing || !IsAvailable(index)) return;
        choosing = false;
        current = index;
        visited.Add(index);
        Refresh();
        enterRoom?.Invoke(nodes[index].type);
    }

    void Refresh()
    {
        FindReachableNodes();
        for (int i = 0; i < activeNodeCount; i++)
        {
            Node node = nodes[i];
            bool selectable = IsAvailable(i);
            node.button.interactable = selectable;
            Color color = i == current ? currentColor : visited.Contains(i) ? visitedColor :
                selectable ? available : reachable.Contains(i) ? futureColor : skippedColor;
            node.button.image.color = color;
            Sprite sprite = node.type switch
            {
                RoomType.Battle => battleSprite,
                RoomType.Event => eventSprite,
                RoomType.Shop => shopSprite,
                RoomType.Boss => bossSprite,
                RoomType.ToughBattle => toughBattleSprite,
                _ => null
            };
            node.button.image.sprite = sprite ? sprite : node.defaultSprite;
            string name = T(node.type switch
            {
                RoomType.Entrance => "node.entrance",
                RoomType.Event => "node.event.short",
                RoomType.Shop => "node.shop.short",
                RoomType.Boss => "node.boss.short",
                RoomType.ToughBattle => "node.elite",
                _ => "node.battle"
            });
            node.label.text = node.type == RoomType.End ? "结束" : node.type == RoomType.Entrance ? "开始" :
                node.type == RoomType.Shop ? "小酒吧 · 食物 / 遗物" : node.type == RoomType.Boss ? "最终 Boss" :
                name + " · " + (node.reward == CasinoMapGraph.Reward.Gacha ? "扭蛋机" : node.reward == CasinoMapGraph.Reward.Relic ? "遗物" : node.reward == CasinoMapGraph.Reward.Gold ? "金币" : "属性精华");
            if(node.button.image is CasinoRouteRoomIcon icon) icon.Present(node.type,i==current,i);
        }
        foreach (Link link in links)
        {
            link.image.gameObject.SetActive(link.open);
            if (!link.open) continue;
            RectTransform line = link.image.rectTransform;
            Vector2 from = nodes[link.from].button.transform.localPosition;
            Vector2 to = nodes[link.to].button.transform.localPosition;
            Vector2 delta = to - from;
            line.anchoredPosition = (from + to) * .5f;
            line.sizeDelta = new Vector2(delta.magnitude, line.sizeDelta.y);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            link.image.SetVerticesDirty();
            link.image.color = link.from == current ? available :
                visited.Contains(link.from) && visited.Contains(link.to) ? currentColor :
                reachable.Contains(link.from) ? futureColor : skippedColor;
        }
    }
}

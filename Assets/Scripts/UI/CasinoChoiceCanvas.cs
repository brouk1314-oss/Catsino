using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class CasinoChoiceCanvas : MonoBehaviour
{
    [Serializable]
    public sealed class Panel
    {
        public string key;
        public GameObject root;
        public Text title;
        public Text[] descriptions;
        public Button[] buttons;
        public Text[] buttonLabels;
        public Button closeButton;
    }

    [SerializeField] Panel[] panels = Array.Empty<Panel>();
    public Panel[] Panels => panels;
    [Header("老虎机文字颜色 · 结算卡片与右侧效果栏共用")]
    [SerializeField] Color reelBuffColor = new Color(.32f, .72f, .47f);
    [SerializeField] Color reelDebuffColor = new Color(.94f, .63f, .66f);
    [SerializeField] Color reelRuleColor = new Color(.33f, .79f, .82f);
    Panel current;
    int descriptionIndex, buttonIndex, clicked = -1;
    bool closeClicked;
    Font builtin, fallback;

    public void Initialize(Font fallbackFont)
    {
        PrepareBarPanel();
        builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        fallback = fallbackFont;
        if (TryGetComponent(out CasinoPixelText pixelText)) pixelText.UseFont(fallbackFont);
        Font defaultFont = Resources.Load<Font>(CasinoText.DefaultFont);
        foreach (Panel panel in panels)
        {
            if (!panel.root) continue;
            panel.root.SetActive(false);
            if (panel.closeButton)
            {
                panel.closeButton.gameObject.SetActive(false);
                panel.closeButton.onClick.AddListener(() => { if (current == panel) closeClicked = true; });
            }
            foreach (Text text in panel.root.GetComponentsInChildren<Text>(true))
                if (fallback && (!text.font || text.font == builtin || text.font == defaultFont)) text.font = fallback;
            for (int i = 0; i < panel.buttons.Length; i++)
            {
                int index = i;
                if (panel.buttons[i])
                    panel.buttons[i].onClick.AddListener(() =>
                    {
                        if (current == panel) clicked = index;
                    });
            }
        }
    }

    void PrepareBarPanel()
    {
        Panel shop=Array.Find(panels,p=>p.key=="Shop");
        if(shop==null||!shop.root||shop.buttons.Length==0||shop.buttons.Length>=6)return;
        var buttons=new System.Collections.Generic.List<Button>(shop.buttons);
        while(buttons.Count<6)
        {
            Button b=Instantiate(shop.buttons[0],shop.buttons[0].transform.parent,false);
            b.name="酒吧交互 "+buttons.Count;
            b.onClick=new Button.ButtonClickedEvent();buttons.Add(b);
        }
        shop.buttons=buttons.ToArray();
        shop.buttonLabels=Array.ConvertAll(shop.buttons,b=>b.GetComponentInChildren<Text>(true));
        if(shop.root.transform is RectTransform rect)rect.sizeDelta=new Vector2(rect.sizeDelta.x,620);
        for(int i=0;i<shop.buttons.Length;i++)
            if(shop.buttons[i].transform is RectTransform br)br.anchoredPosition=new Vector2(br.anchoredPosition.x,-35-i*48);
    }

    public void Begin(string key)
    {
        Panel next = Array.Find(panels, panel => panel.key == key);
        if (current != next)
        {
            if (current?.root) current.root.SetActive(false);
            current = next;
            clicked = -1;
            closeClicked = false;
            if (current?.root) current.root.SetActive(true);
            if (key == "Route" && current?.root) current.root.transform.SetAsLastSibling();
        }
        descriptionIndex = buttonIndex = 0;
        if (current?.closeButton) current.closeButton.gameObject.SetActive(false);
    }

    public bool DeveloperClose()
    {
        if (current?.closeButton) current.closeButton.gameObject.SetActive(true);
        return closeClicked;
    }

    public Color ReelColor(int column) => column == 0 ? reelBuffColor : column == 1 ? reelDebuffColor : reelRuleColor;

    void OnDisable()
    {
        if (!Application.isPlaying) return;
        if (current?.root) current.root.SetActive(false);
        current = null;
    }

    public void Title(string text) => Write(current?.title, text);

    public void Describe(string text)
    {
        if (current != null && descriptionIndex < current.descriptions.Length)
            Write(current.descriptions[descriptionIndex++], text);
    }

    public bool Choice(string text, bool enabled)
    {
        if (current == null || buttonIndex >= current.buttons.Length) return false;
        int index = buttonIndex++;
        Button button = current.buttons[index];
        if (!button) return false;
        button.gameObject.SetActive(true);
        button.interactable = enabled;
        if (index < current.buttonLabels.Length) Write(current.buttonLabels[index], text);
        return enabled && index == clicked;
    }

    public void SkipChoices(int count)
    {
        if (current == null) return;
        while (count-- > 0 && buttonIndex < current.buttons.Length)
        {
            Button button = current.buttons[buttonIndex++];
            if (button) button.gameObject.SetActive(false);
        }
    }

    public void End()
    {
        clicked = -1;
        closeClicked = false;
        if (current == null) return;
        for (int i = descriptionIndex; i < current.descriptions.Length; i++)
            Write(current.descriptions[i], "");
        for (int i = buttonIndex; i < current.buttons.Length; i++)
            if (current.buttons[i]) current.buttons[i].gameObject.SetActive(false);
    }

    static void Write(Text target, string value)
    {
        if (target && target.text != value) target.text = value;
    }
}

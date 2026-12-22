using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public static class CasinoUiWorkbenchLabels
{
    static readonly Dictionary<string,string> labels=new Dictionary<string,string>();
    static readonly HashSet<string> legacy=new HashSet<string>{"menuOffset","healthOffset","reelsOffset","weaponsOffset","bossOffset","menuBackground","hudBackground","accent","health","buttonSize"};
    static CasinoUiWorkbenchLabels()
    {
        string data=@"relicChest|遗物宝箱预制体实例
previewRelic|预览遗物
previewRelicTooltip|显示遗物悬浮说明
relicIcons|遗物图标列表
chestVisual|宝箱模型根节点
lidPivot|宝箱盖旋转轴
interiorGlow|箱内发光面
glowLight|箱内光源
panelRoot|遗物卡片根节点
panelGroup|卡片透明度与交互
iconImage|遗物图标
iconFallback|图标占位符
tooltipRoot|悬浮说明根节点
tooltipTitle|遗物名称
tooltipBody|遗物效果
takeButton|领取按钮
leaveButton|暂不领取按钮
interactionDistance|交互距离
openDuration|开箱时间
closeDuration|关箱时间
panelDuration|卡片弹出时间
glowFadeDuration|光芒消退时间
glowIntensity|发光强度
x|X
y|Y
z|Z
w|W
m_Script|脚本
panels|页面绑定
key|绑定标识
root|页面根对象
title|标题文字
descriptions|说明文字列表
buttons|操作按钮列表
buttonLabels|按钮文字列表
closeButton|关闭按钮
reelBuffColor|老虎机增益文字颜色
reelDebuffColor|老虎机减益文字颜色
reelRuleColor|老虎机规则文字颜色
healthFill|生命条填充图像
healthText|生命数值文字
statusSlots|遗物与状态槽列表
reelSlots|老虎机效果槽列表
weaponSlots|武器槽列表
icons|动态图标资源表
sprite|图标图片
placeholder|无图片时的占位文字
positive|正面效果背景色
negative|负面效果背景色
neutral|普通效果背景色
selectedWeapon|选中武器背景色
tooltip|悬浮说明面板
tooltipTitle|悬浮说明标题
tooltipBody|悬浮说明正文
tooltipOffset|悬浮说明相对鼠标偏移
tooltipWidth|悬浮说明最大宽度
tooltipPadding|悬浮说明内边距
tooltipSectionGap|标题与正文间距
tooltipNumberColor|说明中的数字高亮色
goldCounter|金币计数器实例
goldCounterPrefab|金币计数器共用预制体
roomColor|未清理房间颜色
clearedColor|已清理房间颜色
shopColor|酒吧房间颜色
eventColor|事件房间颜色
bossColor|首领房间颜色
frame|槽位背景图像
icon|槽位图标图像
energyFill|武器能量填充图像
weaponName|武器名称文字
font|字体资源
fontSize|数字字号
minimumFontSize|自动适配最小字号
symbolFontSize|货币符号字号
autoFit|自动适配文字大小
useThousandsSeparator|显示千位分隔符
currencySymbol|货币符号
textOffset|数字文字偏移
rightPadding|右侧留白
coinSprite|金币图标图片
iconOffset|图标偏移
iconSize|图标尺寸
backgroundColor|背景颜色
numberColor|数字颜色
iconColor|图标颜色
symbolColor|货币符号颜色
pickupHighlight|拾取时高亮颜色
pulseAmplitude|拾取弹动幅度
pulseDuration|拾取弹动时长（秒）
pulseDamping|拾取弹动衰减速度
pulseFrequency|拾取弹动角频率（弧度/秒）
previewAmount|编辑器示例金币（非游戏存款）
amountText|金币数值文字引用
symbolText|货币符号文字引用
pulseRoot|弹动层对象引用
background|背景图像引用
accent|图标图像引用
flash|通关闪光图像
label|提示文字引用
appearDuration|入场时长（秒）
holdDuration|停留时长（秒）
shrinkDuration|退场缩小时长（秒）
flashDuration|闪光时长（秒）
flashOpacity|闪光最大不透明度
overshoot|入场回弹强度
swayDegrees|文字摇摆角度
swayFrequency|文字摇摆频率（次/秒）
glow|文字描边效果引用
heightAbovePlayer|相对玩家头顶高度
screenOffset|屏幕位置偏移
flashesPerSecond|闪烁频率（次/秒）
minimumOpacity|闪烁最低不透明度
glowColor|描边发光颜色
animateOnEnable|显示页面时播放入场动画
duration|页面入场时长（秒）
slideFrom|入场起始位移
startScale|入场起始缩放
fade|入场时淡入
group|面板透明度组件
nodes|地图节点对象列表
links|地图连线对象列表
scroll|地图滚动组件
battleSprite|普通战斗房图片
eventSprite|事件房图片
bossSprite|首领房图片
toughBattleSprite|精英战斗房图片
shopSprite|酒吧房图片
contentHeight|地图内容高度
firstRowY|起点行纵坐标
lastRowY|结束行纵坐标
laneSpacing|同一行节点横向间距
nodeSize|地图节点尺寸
labelSize|节点标签尺寸
labelOffset|节点标签相对偏移
available|可选节点颜色
currentColor|当前节点颜色
visitedColor|已走过节点颜色
futureColor|后续可达节点颜色
skippedColor|不可达节点颜色
tier|节点所在行
lane|节点所在列
reward|节点奖励类别
button|节点按钮引用
from|起始节点索引
to|目标节点索引
image|连线图像引用
bend|连线弯折幅度
dashLength|虚线线段长度
gapLength|虚线间隔长度
roomShape|房间占位轮廓样式
roomType|房间类别
skin|IMGUI 皮肤资源
textCatalog|运行时文字表（JSON）
headingSize|世界提示标题字号
textSize|世界提示正文字号
textColor|世界提示文字颜色
reelSpinDuration|老虎机转动时长（秒）
damageNumberSize|普通伤害跳字字号
criticalNumberScale|暴击跳字字号倍率
damageNumberColor|普通伤害跳字颜色
criticalNumberColor|暴击伤害跳字颜色
lowPowerDamageNumberColor|低能量伤害跳字颜色
lowPowerDamageNumberSpeed|低能量跳字速度倍率
damageNumberLifetime|伤害跳字持续时长（秒）
damageNumberTravel|伤害跳字散开距离
damageNumberArcHeight|伤害跳字抛物线高度
view|当前预览页面
showHudBehindPanels|预览时同时显示战斗 HUD
healthFraction|示例生命比例（0至1）
maximumHealth|示例最大生命
previewGold|示例金币数量
mapSeed|示例地图随机种子
previewRouteTier|示例地图推进行（0至12）
weaponEnergy|三个武器槽的示例能量比例
previewStatusCount|示例状态图标数量
interfaceView|正式界面预览实例
settings|全局界面设置实例
gold|金币界面预览实例
damageRoot|跳字预览容器（仅调试）
normalDamage|普通伤害预览文字
criticalDamage|暴击伤害预览文字
lowPowerDamage|低能量伤害预览文字
m_Material|材质资源
m_Color|颜色
m_RaycastTarget|接收鼠标射线
m_RaycastPadding|射线检测边距
m_Maskable|受遮罩裁剪
m_OnCullStateChanged|裁剪状态变化回调
m_Sprite|图片资源（Sprite）
m_Type|图像绘制类型
m_PreserveAspect|保持图片宽高比
m_FillCenter|绘制九宫格中心
m_FillMethod|填充方式
m_FillAmount|填充比例
m_FillClockwise|顺时针填充
m_FillOrigin|填充起点
m_UseSpriteMesh|使用图片网格
m_PixelsPerUnitMultiplier|图片单位像素倍率
m_FontData|文字排版设置
m_Font|字体资源
m_FontSize|字号
m_FontStyle|字体样式
m_BestFit|自动适配字号
m_MinSize|最小字号
m_MaxSize|最大字号
m_Alignment|文字对齐方式
m_AlignByGeometry|按字形几何对齐
m_RichText|启用富文本
m_HorizontalOverflow|横向溢出方式
m_VerticalOverflow|纵向溢出方式
m_LineSpacing|行间距倍率
m_Text|文字内容（运行时可能替换）
m_EffectColor|描边颜色
m_EffectDistance|描边偏移
m_UseGraphicAlpha|描边受文字透明度影响
m_Navigation|键盘与手柄导航
m_Mode|导航模式
m_WrapAround|循环导航
m_SelectOnUp|向上选中对象
m_SelectOnDown|向下选中对象
m_SelectOnLeft|向左选中对象
m_SelectOnRight|向右选中对象
m_Transition|按钮状态切换方式
m_Colors|按钮状态颜色
m_NormalColor|正常颜色
m_HighlightedColor|悬停颜色
m_PressedColor|按下颜色
m_SelectedColor|选中颜色
m_DisabledColor|禁用颜色
m_ColorMultiplier|颜色强度倍率
m_FadeDuration|状态颜色过渡时长
m_SpriteState|按钮状态图片
m_HighlightedSprite|悬停图片
m_PressedSprite|按下图片
m_SelectedSprite|选中图片
m_DisabledSprite|禁用图片
m_AnimationTriggers|按钮动画触发器名称
m_NormalTrigger|正常状态触发器
m_HighlightedTrigger|悬停状态触发器
m_PressedTrigger|按下状态触发器
m_SelectedTrigger|选中状态触发器
m_DisabledTrigger|禁用状态触发器
m_Interactable|允许交互
m_TargetGraphic|按钮着色目标图像
m_OnClick|点击事件回调
m_PersistentCalls|持久回调绑定
m_Calls|回调列表
m_Target|回调目标对象
m_TargetAssemblyTypeName|回调目标类型
m_MethodName|回调方法名称
m_Arguments|回调参数
m_CallState|回调执行条件
m_ObjectArgument|对象参数
m_ObjectArgumentAssemblyTypeName|对象参数类型
m_IntArgument|整数参数
m_FloatArgument|浮点参数
m_StringArgument|文字参数
m_BoolArgument|开关参数
m_UiScaleMode|画布缩放模式
m_ReferencePixelsPerUnit|参考单位像素数
m_ScaleFactor|画布缩放倍率
m_ReferenceResolution|参考分辨率
m_ScreenMatchMode|屏幕适配模式
m_MatchWidthOrHeight|宽高适配权重
m_PhysicalUnit|物理单位
m_FallbackScreenDPI|备用屏幕 DPI
m_DefaultSpriteDPI|默认图片 DPI
m_DynamicPixelsPerUnit|动态单位像素数
m_PresetInfoIsWorld|世界空间画布内部标记
m_IgnoreReversedGraphics|忽略背面图像
m_BlockingObjects|射线阻挡对象类型
m_BlockingMask|射线阻挡层
m_Padding|遮罩内边距
m_Softness|遮罩边缘柔化
m_Content|滚动内容对象
m_Horizontal|允许横向滚动
m_Vertical|允许纵向滚动
m_MovementType|滚动边界方式
m_Elasticity|回弹强度
m_Inertia|滚动惯性
m_DecelerationRate|滚动减速率
m_ScrollSensitivity|鼠标滚轮灵敏度
m_Viewport|滚动可视区域
m_HorizontalScrollbar|横向滚动条
m_VerticalScrollbar|纵向滚动条
m_HorizontalScrollbarVisibility|横向滚动条显示方式
m_VerticalScrollbarVisibility|纵向滚动条显示方式
m_HorizontalScrollbarSpacing|横向滚动条间距
m_VerticalScrollbarSpacing|纵向滚动条间距
m_OnValueChanged|滚动位置变化回调";
        foreach(string line in data.Split('\n')){var pair=line.Trim().Split('|');if(pair.Length==2)labels[pair[0]]=pair[1];}
    }
    static string LegacyName(string name)
    {
        switch(name)
        {
            case "menuOffset":return "菜单偏移";
            case "healthOffset":return "生命条偏移";
            case "reelsOffset":return "老虎机栏偏移";
            case "weaponsOffset":return "武器栏偏移";
            case "bossOffset":return "首领栏偏移";
            case "menuBackground":return "菜单背景色";
            case "hudBackground":return "HUD 背景色";
            case "accent":return "强调色";
            case "health":return "生命条颜色";
            case "buttonSize":return "按钮字号";
            default:return name;
        }
    }
    public static bool Legacy(Type type,string name)=>type==typeof(CasinoUiSettings)&&legacy.Contains(name);
    public static bool Known(Type type,string name)=>labels.ContainsKey(name)||Legacy(type,name);
    public static GUIContent Field(Type type,SerializedProperty property)
    {
        string name=property.name, value;
        var element=System.Text.RegularExpressions.Regex.Match(property.propertyPath,@"^(\w+)\.Array\.data\[(\d+)\]$");
        if(element.Success)
        {string parent;labels.TryGetValue(element.Groups[1].Value,out parent);return new GUIContent((parent??"列表")+" · 第"+(int.Parse(element.Groups[2].Value)+1)+"项",property.propertyPath);}
        if(Legacy(type,name))value="旧版未生效参数 · "+LegacyName(name);
        else if(name=="m_Mode"&&property.propertyPath.Contains("m_Calls"))value="回调参数模式";
        else if(type==typeof(CasinoUiWorkshop)&&name=="selectedWeapon")value="示例选中武器槽（从0开始）";
        else if(!labels.TryGetValue(name,out value))value=property.displayName;
        string tip=Legacy(type,name)?"当前 UGUI 界面不读取此参数，请在对应 UI 对象或所属配置中修改。":
            "数据字段："+type.Name+"."+property.propertyPath+"。"+property.tooltip;
        if(type==typeof(CasinoUiWorkshop)&&name=="weaponEnergy")tip="仅影响预览。X / Y / Z 分别对应武器槽1 / 2 / 3，取值0至1。";
        if(type==typeof(CasinoUiWorkshop)&&name=="previewRouteTier")tip="地图行索引：0开始；1至4战斗；5酒吧；6至9战斗；10酒吧；11首领；12结束。";
        if(name=="key")tip="运行时代码使用的绑定标识，不是界面显示文字。修改显示文字应编辑文字对象或全局文字表。";
        return new GUIContent(value,tip);
    }
    public static string ButtonRole(string page,int index)
    {
        string[] values=null;
        switch(page)
        {
            case "Home":values=new[]{"开始冒险","切换难度","永久成长","图鉴","开发者规则"};break;
            case "Loadout":values=new[]{"选择长剑","选择手枪","选择法杖","选择筹码旋刃","选择小火球"};break;
            case "Skills":values=new[]{"升级最大生命","升级伤害属性","返回"};break;
            case "Codex":values=new[]{"上一页","下一页","返回"};break;
            case "Event":values=new[]{"接受事件","离开事件"};break;
            case "Replace":values=new[]{"替换武器槽1","替换武器槽2","替换武器槽3","返回选择"};break;
            case "Won":case "Lost":values=new[]{"重新开始"};break;
            case "Developer":return "动态操作槽"+(index+1)+"（工具 / 武器 / 规则共用）";
            case "Gym":
                if(index==12)return "开始训练";
                if(index<12)return new[]{"武器槽1","武器槽2","武器槽3","敌人类型","房间规则","房间模板"}[index/2]+(index%2==0?"·上一项":"·下一项");
                break;
            case "Shop":return index<5?"遗物商品槽"+(index+1):index==5?"离开柜台":"备用操作槽"+(index+1);
            case "Magician":return "魔法师动态操作槽"+(index+1)+"（进阶 / 选武器 / 猜奇偶共用）";
            case "Loot":return index<3?"奖励武器候选"+(index+1):"备用操作槽"+(index+1);
        }
        return values!=null&&index<values.Length?values[index]:"备用操作槽"+(index+1);
    }
    public static Dictionary<int,string> Roles(CasinoUiWorkshop w)
    {
        var map=new Dictionary<int,string>();
        Action<Component,string> add=(c,s)=>{if(c)map[c.transform.GetInstanceID()]=s;};
        foreach(var p in w.interfaceView.Panels)
        {
            if(!p.root)continue;
            add(p.root.transform,"页面 · "+p.key);
            add(p.title,"标题文字");
            for(int i=0;i<p.descriptions.Length;i++)add(p.descriptions[i],"说明文字槽"+(i+1));
            for(int i=0;i<p.buttons.Length;i++)add(p.buttons[i],"按钮"+(i+1).ToString("00")+" · "+ButtonRole(p.key,i));
            for(int i=0;i<p.buttonLabels.Length;i++)add(p.buttonLabels[i],"按钮文字");
            add(p.closeButton,"关闭按钮");
        }
        foreach(var c in w.interfaceView.GetComponentsInChildren<MonoBehaviour>(true).Concat(new MonoBehaviour[]{w.gold}))
        {
            if(!c||!c.GetType().Name.StartsWith("Casino"))continue;
            if(c is CasinoChoiceCanvas||c is CasinoRouteMap)continue;
            var so=new SerializedObject(c);var p=so.GetIterator();
            while(p.NextVisible(true))
            {
                if(p.propertyType!=SerializedPropertyType.ObjectReference)continue;
                var component=p.objectReferenceValue as Component;
                if(component&&!map.ContainsKey(component.transform.GetInstanceID()))
                    add(component,Field(c.GetType(),p).text);
            }
        }
        var route=w.interfaceView.GetComponentInChildren<CasinoRouteMap>(true);
        if(route)
        {
            var serialized=new SerializedObject(route);var nodes=serialized.FindProperty("nodes");
            for(int i=0;i<nodes.arraySize;i++)
            {
                var node=nodes.GetArrayElementAtIndex(i);
                var button=node.FindPropertyRelative("button").objectReferenceValue as Button;
                var text=node.FindPropertyRelative("label").objectReferenceValue as Text;
                string role=button&&button.gameObject.activeSelf?
                    "地图节点 · 第"+node.FindPropertyRelative("tier").intValue+"行 / 第"+(node.FindPropertyRelative("lane").intValue+1)+"列":
                    "备用节点池槽"+(i+1);
                add(button,role);add(text,"节点标签文字");
            }
            var links=serialized.FindProperty("links");
            for(int i=0;i<links.arraySize;i++)
            {
                var link=links.GetArrayElementAtIndex(i);var image=link.FindPropertyRelative("image").objectReferenceValue as Image;
                add(image,image&&image.gameObject.activeSelf?
                    "路线连线 · 节点索引"+link.FindPropertyRelative("from").intValue+" → "+link.FindPropertyRelative("to").intValue:
                    "备用连线池槽"+(i+1));
            }
        }
        return map;
    }
    public static string Path(Transform value,Transform root,Dictionary<int,string> roles)
    {
        var result=new List<string>();
        while(value&&value!=root)
        {
            string role;if(!roles.TryGetValue(value.GetInstanceID(),out role))
            {
                if(value.GetComponent<Text>())role="文字";
                else if(value.GetComponent<Image>())role="图像 · "+value.name;
                else role=value.name;
            }
            result.Add(role);value=value.parent;
        }
        result.Reverse();return result.Count==0?"页面根节点":string.Join("/",result);
    }
}

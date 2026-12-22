using UnityEngine;
using UnityEngine.UI;
using System;

public static class CasinoUiWorkshopSamples
{
    public static void Apply(CasinoChoiceCanvas canvas,CasinoUiWorkshop.View view)
    {
        string key=view==CasinoUiWorkshop.View.Magician?"Magician":view.ToString();
        var p=Array.Find(canvas.Panels,x=>x.key==key);if(p==null)return;
        string title="",body="";string[] buttons=null;
        switch(view)
        {
            case CasinoUiWorkshop.View.Home:
                title="九命猫 · 赌场";body="成长点数 5 · 难度 1";
                buttons=new[]{"开始冒险","切换难度","永久成长","图鉴","开发者工具"};break;
            case CasinoUiWorkshop.View.Loadout:
                title="选择初始武器";body="选择两把不同武器，进入赌场。";
                buttons=new[]{"长剑","手枪","法杖","筹码旋刃","小火球"};break;
            case CasinoUiWorkshop.View.Shop:
                title="赌场小酒吧 · 老板的藏品";body="金币 1,234 · 本次展示5件遗物\n老板：吃点东西再上路吧，回复25%生命。";
                buttons=new[]{"弹簧拳 · 45 金币","狂热 · 45 金币","节奏 · 45 金币","元素爆发 · 45 金币","残影 · 已售出","离开柜台，回到酒吧"};break;
            case CasinoUiWorkshop.View.Magician:
                title="酒吧魔法师 · 幸运骰子";body="免费进阶可使用一次 · 赌博入场费 20 金币\n猜中升一级，可继续或收手；失败保留当前品质。";
                buttons=new[]{"免费进阶 · 白色长剑","免费进阶 · 绿色手枪","免费进阶 · 蓝色法杖","付费猜奇偶 · 选择武器","回到酒吧"};break;
            case CasinoUiWorkshop.View.Event:
                title="随机事件";body="以生命换取金币？";
                buttons=new[]{"接受交易","离开事件"};break;
            case CasinoUiWorkshop.View.Loot:
                title="选择一份战利品";body="三件武器，选择其中一件。";
                buttons=new[]{"绿色长剑","蓝色手枪","橙色法杖"};break;
            case CasinoUiWorkshop.View.Replace:
                title="替换一把武器";body="背包已满。选择要替换的武器。";
                buttons=new[]{"替换长剑","替换手枪","替换法杖","返回"};break;
            case CasinoUiWorkshop.View.Won:
                title="第一章通关";body="最终 Boss 已被击败！\n得分 1,600 · 获得成长点数 16";buttons=new[]{"重新开始"};break;
            case CasinoUiWorkshop.View.Lost:
                title="本次冒险结束";body="得分 850 · 获得成长点数 8";buttons=new[]{"重新开始"};break;
            case CasinoUiWorkshop.View.Skills:
                title="永久成长";body="可用成长点数 12";buttons=new[]{"最大生命 · 等级 2","伤害属性 · 等级 1","返回"};break;
            case CasinoUiWorkshop.View.Codex:
                title="赌场图鉴";body="第 1 / 5 页\n已发现：长剑、手枪、弹簧拳\n未发现：？？？";buttons=new[]{"上一页","下一页","返回"};break;
            case CasinoUiWorkshop.View.Route:
                title="第一章 · 赌场路线";body="战斗层 0/8 · 金币 1,234\n四层战斗后进入小酒吧，击败最终 Boss 后结束。";break;
            case CasinoUiWorkshop.View.Gym:
                title="测试训练场";body="配置武器、敌人、规则和房间。此处仅为界面预览。";
                buttons=new[]{"上一项","下一项","上一项","下一项","上一项","下一项","上一项","下一项","上一项","下一项","上一项","下一项","开始训练"};break;
            case CasinoUiWorkshop.View.Developer:
                title="开发者工具";body="工具首页示例。此页面的操作槽也用于武器和规则子菜单。";
                buttons=new[]{"武器调试","房间规则","重置游戏存档","一击必杀开关","房间视觉测试"};break;
        }
        if(!string.IsNullOrEmpty(title)&&p.title)p.title.text=title;
        for(int i=0;i<p.descriptions.Length;i++)if(p.descriptions[i])p.descriptions[i].text=i==0?body:"";
        if(view==CasinoUiWorkshop.View.Gym)
        {
            var lines=new[]{body,"武器槽1：长剑","武器槽2：手枪","武器槽3：法杖","敌人：混合普通敌人","规则：无","房间：随机"};
            for(int i=0;i<p.descriptions.Length&&i<lines.Length;i++)if(p.descriptions[i])p.descriptions[i].text=lines[i];
        }
        if(buttons!=null)
        for(int i=0;i<p.buttons.Length;i++)
        {
            if(!p.buttons[i])continue;
            p.buttons[i].gameObject.SetActive(i<buttons.Length);
            if(i<buttons.Length&&i<p.buttonLabels.Length&&p.buttonLabels[i])p.buttonLabels[i].text=buttons[i];
        }
    }
}

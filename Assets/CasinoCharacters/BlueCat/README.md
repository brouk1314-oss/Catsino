# 蓝猫主角

共享模型：`BlueCat.prefab`。正式场景与 Gym 都已在 Hierarchy 的 **美术资源（拖入模型或 Prefab） > 主角猫** 下实例化此模型；`CasinoArt.asset` 的 Cat 也指向同一 Prefab。

- **Head - Blue Cat**：头、耳朵、眼白、瞳孔、鼻子和嘴，可分别调整位置、形状或替换 Mesh。
- **Clothing - Yellow Cloth**：黄色布衣、衣领、斜襟和布扣。
- **Left / Right Floating Hand**：独立悬浮的小手，没有连接手臂。
- **Feet - Standing Pose**：站立的双脚。
- **Materials**：蓝色毛发、阴影、内耳、黄色布衣、衣领、布扣和眼睛的独立材质，可直接替换或修改颜色。
- **Casino Blue Cat Visual**：悬浮高度、频率和摆动角度；手的基础位置直接编辑子物体 Transform。
- **Casino Creature Outline**：主角使用独立的黑色描边材质；Excluded Renderers 排除了眼睛、衣领和布扣等内部细节，避免小比例下重复描边。材质的 Outline Width 可以继续调整。

根节点位于脚底，面向本地 +Z。模型不带固定剑盾，不改变角色的移动、战斗数值和碰撞逻辑。保留黑色描边及原有受击变色。

直接编辑共享 Prefab 可同时影响正式局与 Gym。在场景实例中编辑后，使用 Unity 的 Prefab Overrides > Apply 将修改应用到共享资源。

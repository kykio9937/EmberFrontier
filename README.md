# 余烬边界 Ember Frontier

一款用 Unity 2022.3 和 C# 开发的单机生存动作 Demo。从隔离设施撤离后，玩家回到荒原堡垒，在守城与探索中取得通行资格，乘列车进入霓虹城市，最后在异星调查求援信号。

**第一次看项目**　[玩法与代码导读](docs/客户端代码导读.md) · [章节演示](docs/章节演示与回归.md) · [技术架构](docs/技术架构与核心系统.md) · [学习手册](docs/学习手册正文.md)

## 实机画面与玩法

以下画面来自 Interview39 Windows 独立包，点击图片可查看大图。

![余烬边界主菜单，角色站在明亮的门前](docs/screenshots/iv39/menu.jpg)

### 从医院苏醒到撤离

|医院苏醒|核心实验室|
|---|---|
|![隔离设施内的病床、路线提示与楼层地图](docs/screenshots/iv39/ward.jpg)|![实验室入口与首领挑战提示](docs/screenshots/iv39/lab.jpg)|

新游戏从病房开始。玩家沿着任务提示搜集补给、打开防火门，进入核心实验室。击败首领后，撤离入口才会解锁。想直接体验这场战斗，可以从「章节演示」选择「医院决战」，演示用的检查点与普通存档分开保存。

### 荒原堡垒的两种战斗视角

|第一人称 · NOVA 脉冲步枪|第三人称 · 长剑|
|---|---|
|![第一人称持枪，左下角显示弹匣和备弹](docs/screenshots/iv39/nova.jpg)|![第三人称持剑，可见角色与堡垒入口的距离](docs/screenshots/iv39/sword.jpg)|

到达 10 级后，按 **T** 切换视角，按 **1** 选长剑、**2** 选步枪，也可以按 **Q** 在两者之间切换。换武器会保留当前视角。左下角显示武器状态，底部中央的绿色经验条显示升级进度。

### 从列车站到霓虹街区

|列车中转站|霓虹街区|
|---|---|
|![站台上的调度员、列车与出行提示](docs/screenshots/iv39/transit.jpg)|![霓虹街区入口、任务追踪和城区地图](docs/screenshots/iv39/neon.jpg)|

从中转站前往霓虹城市需要 200 信用点。购票后，存档会记下目的地和实付金额，途中读档可以凭票续乘。抵达南港后，坐观景电梯下到街区，调查补给点领取补助，再去看看可以买下的 7B 公寓。

## 从一个操作看客户端实现

|玩家操作|客户端处理|代码入口|
|---|---|---|
|切换长剑和 NOVA 步枪|10 级开放枪械和第三人称。装备切换保留当前视角，训练场提供练习|[装备](Assets/Scripts/Player/WeaponLoadout.cs) · [视角](Assets/Scripts/Player/PlayerViewMode.cs) · [步枪表现](Assets/Scripts/Player/RifleView.cs)|
|进入章节演示再回到普通档|隔离演示数据与检查点，恢复原有进度|[存档](Assets/Scripts/Core/SaveSystem.cs) · [检查点](Assets/Scripts/Core/CheckpointSystem.cs)|
|参加守城或前往村庄|守城结果影响通行，旧荒原场景名兼容映射到堡垒|[攻城](Assets/Scripts/Gameplay/FortressSiege.cs) · [路线](Assets/Scripts/Core/CampaignRoute.cs)|
|购票后取消或读档|记录目的地与实付票价，防止重复购票，按实付退款|[行程](Assets/Scripts/Gameplay/TransitJourney.cs) · [异步加载](Assets/Scripts/Core/SceneLoader.cs)|
|从南港走到公寓，再前往异星|城区支持购房和走访。求援信号提供当前场景内的一次性线索|[霓虹城市](docs/场景设计/W4_霓虹城市.md) · [信号交互](Assets/Scripts/Gameplay/W5SignalBeacon.cs)|

## 演示路线

从主菜单进入「章节演示」。七个入口允许重复检查不同进度，同一场景可以有多个入口。章节使用临时数据，普通槽位用于连续游玩。

1. **医院决战**　确认首领战前后的出口变化。恢复检查点，观察奖励是否重复发放。
2. **荒原堡垒**　按 1 选长剑、2 选步枪、Q 往返、T 切换视角。经共用训练入口前往 W0。
3. **怪物攻城与堡垒失守**　分别查看防守和失守后的任务目标。常规交通路线检查 20 级门槛。
4. **列车中转与霓虹都市**　检查余额、目的地和退票，再到南港乘电梯进入街区。异星区域通过交通路线抵达。

## 版本和验证范围

公开玩法代码基于 Interview37 的 `b31ba59`。更新的本地验收记录单独标明版本，仓库没有附带 Interview39 可执行文件。Interview39 的两轮 Windows 独立包检查均通过 7 个章节入口和 3 组战斗。普通档从医院到 W5 采用脚本辅助、分段读档，详见[测试范围与复现练习](docs/客户端代码导读.md)。

## 阅读与运行

- 使用 Unity 2022.3.11f1c1、Built-in Render Pipeline，目标平台 Windows x64。场景入口为 [MainMenu](Assets/Scenes/MainMenu.unity)，顺序见 [EditorBuildSettings](ProjectSettings/EditorBuildSettings.asset)。
- 只读源码可以直接查看 [运行时代码](Assets/Scripts) 和 [编辑器工具](Assets/Editor)。保留 MedusaHorror 命名空间及旧存档键，兼容已有引用。
- 仓库不含完整授权美术与音频。完整运行需要按授权补齐场景、角色、FieldKit 界面图、Assault16 手臂动画与 NOVA 等依赖，保留对应导入设置和引用。参考[素材记录](docs/素材使用记录.md)及[构建前检查](Assets/Editor/InterviewBuild.cs)。仅克隆仓库无法复现完整画面。
- 在独立测试环境使用 [ChapterSmoke](Assets/Scripts/Diagnostics/ChapterSmoke.cs) 的 `-chapterSmoke -checkExperience` 参数，检查章节、战斗和经验条。使用测试档并核对日志，避免将模拟输入当作真人操作。

## 开发分工

个人作品。我负责系统设计、需求拆解、资源整合、效果验收和迭代决策，使用 AI 编程助手完成大量代码生成与调试。第三方美术、动画及音频的权利归各自权利人所有。

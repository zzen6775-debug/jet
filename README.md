# JET · 群岛空战

一款使用 **Unity 2022.3 + Blender** 制作的方块风 **5v5 第三人称空战游戏**。驾驶五型差异化战机，在群岛、山区与城市三个战区中缠斗、购买升级、弹射跳伞、游回机场、徒步补给并重返战场；支持单人对战 AI 和局域网联机。

> 当前版本：**Fleet V2 / Aviator V2**（2026-12-25）  
> 远程仓库：[zzen6775-debug/jet](https://github.com/zzen6775-debug/jet)

![机库中的五型战机与新数值面板](Docs/JET-Visual-Assets/05-hangar.png)

![5v5 实战画面：敌机红色标记、队友青色标记与新人物](Docs/JET-Visual-Assets/06-flight-jet05.png)

## 本版本内容

### 5v5 联机与单人

- 蓝红各 5 席，共 10 名飞行员；单人开始时空位由 AI 补齐，AI 同样遵守购买、维修、油弹与伤害规则。
- 局域网房主权威房间：房主生成一次性邀请码，最多 9 位队友加入；TCP `38761`，要求同一版本与同一局域网，不使用公网匹配或中继。
- 本地账号、偏好、个人战绩与再战/同房再来一局；房间内可选昵称。

### 三张战区

- **群岛 / 山区 / 城市** 三张地图，水平 X/Z 各缩为原来的 1/2（面积 1/4），建筑、机场套件保持原尺寸。
- 三时段光照（白天 / 黄昏 / 夜晚）、彩色战术小地图（M）与实机展示截图。
- 空域边界、跑道、武器库、加油站、商店、转盘与随机积分球/升级球。

### 五型战机 Fleet V2

| 机型 | 定位 | 巡航 / 加力 m/s | 加速 | 转向系数 | 机炮单发 | 导弹单发 | 机体 HP |
|---|---|---:|---:|---:|---:|---:|---:|
| JET01 先锋 | 入门基线 | 90 / 140 | 8 | 20 | 12 | — | 80 |
| JET02 游隼 | 极限狗斗 | 106 / 160 | 16 | 34 | 16 | — | 100 |
| JET03 海矛 | 全能分水岭 | 112 / 172 | 12 | 28 | 22 | 65 × 3 | 125 |
| JET04 重锤 | 重甲炮台 | 94 / 142 | 6 | 20 | 30 | 90 × 5 | 200 |
| JET05 极光 | 顶级高速截击 | 132 / 196 | 20 | 30 | 38 | 100 × 无限 | 300 |

- 价格 0 / 220 / 250 / 350 / 450 分；武器容量、射速与机炮热量规则保持不变。
- 跨两级作战成本明显拉开：JET01 打 JET03 需 11 发机炮，JET03 打 JET01 只需 4 发；JET02 打 JET04 需 13 发、JET04 打 JET02 只需 4 发；JET03 打 JET05 需 14 发，且 3 枚导弹全中也只有 195 < 300 HP。
- 机库面板直接显示 HP、机炮单发伤害、导弹伤害与容量；受击后按机型显示当前/最大 HP。

### 战斗手感

- **机炮**：子弹速度 **1660 m/s**（旧 830 m/s 的 2 倍），单发伤害按机型，射速、热量、弹药量不变。
- **空空导弹**：速度 **570 m/s**（初版 190 的 3 倍）；转向系数 **450**，实际转向角速度约 **45.23°/s**（初版 6 倍）；带前置量追踪。热诱弹仍可可靠诱偏。
- **敌机标记**：屏幕 HUD 用珊瑚红菱形、距离标签和红色边缘方向箭头标出全部存活敌机；M 键战术地图用红色菱形标出敌机并带「敌方 / ENEMY」图例。
- **受击反馈**：中弹或重着陆时屏幕四周出现红色边缘渐变闪光，伤害越高越亮，约 0.35–0.65 秒淡出，核心 HUD 与准星保持可读。
- 模块损伤（翼面 / 引擎 / 油箱）影响操控、推力、加力与漏油；支持返航维修、补弹、加油站与备用机领取。

### Aviator V2 人物与动作

- 新人物模型 15 个刚性网格部件、17 个关节变换、9,680 三角面；分面头盔、风挡、氧气面罩、耳罩、飞服背心/背带/胸袋、救生背包、手套、护具、口袋与战靴。
- 程序化关节动画：走 / 跑 / 跳 / 游泳均重制，AI 同步；落地屈膝缓冲、持油枪与伞降姿态。
- 伞降提速：下降 8.5–12 m/s（中立 10.5），平移 5.5–16 m/s（中立 10.5），转向 85°/s；连续拱形伞衣、悬挂伞绳与落地缓冲。

## 运行

仓库包含 Unity 项目和源资产，**不包含 Unity 缓存或打包程序**。

1. 使用 Unity Hub 添加仓库根目录，选择 **Unity 2022.3.62f3c1**，安装 Windows Build Support (x86_64)。
2. 打开 `Assets/Scenes/Sortie.unity`，点击 Play；也可以游客身份直接开始，或在设置中创建本机账号。
3. 若要生成干净的 Windows Release（未定义 `JET_QA`）：

   ```powershell
   Unity.exe -batchmode -nographics -quit -projectPath <仓库路径> `
     -executeMethod ReleaseBuild.Build -logFile release-build.log
   ```

   输出为 `Builds/Release/jet.exe`。请整体分发同目录下的 `jet_Data/`、`MonoBleedingEdge/`、`UnityPlayer.dll` 等文件。
4. 局域网联机需要各端使用同一构建；由房主在大厅生成邀请码，其余玩家输入完整邀请码加入。详细操作见[玩法与操作说明](Docs/Controls.txt)。

## 测试与验证

QA 构建入口为 `Step01QA.Build`，输出 `Builds/Step01QA/jet.exe`（定义 `JET_QA`）。最终版本通过的自动项包括：

- `--damage-flash-test` 7/0：受击红边触发、HUD 绘制、连续衰减与归零。
- `--balance-matrix-test` 14/0：五型机 HP/转向/机炮/导弹矩阵与跨两级成本。
- `--missile-test` 8/0：旧弹基线、570 m/s 新弹追满舵 JET05 与最高转向 JET02、直线命中、热诱弹诱偏。
- `--minimap-test` 16/0：地图底图、建筑、敌我航空器标记与屏幕标记计数。
- `--pilot-anim-test` 15/0、`--chute-test` 8/0、`--step08-test` 13/0、`--step09-test` 20/0、`--step05-test` 19/0 等其余单机测试全部通过。
- 六组双进程联机回归全部 0 失败：settings 14/14、step07 15/16、step09 7/6、step10 10/4、step12 4/3、step15 15/8。
- 最终干净 Release 构建已做启动冒烟。

> 单人流程是主要验收路径；真实多台电脑的长时间局域网稳定性仍建议在交付前实测。

## 项目结构

- `Assets/Flight/`：运行时玩法与 HUD——飞行/武器、五型规格（`JetSpec.cs`）、人物动画（`PilotRig.cs`）、地勤、小地图、标记、联机房间、教程、账号档案、战报与 QA 脚本。
- `Assets/Flight/Resources/`：着色器、Pilot 预制体与地图资源。
- `Assets/Editor/`：`ReleaseBuild.cs`（干净 Release）、`Step01QA.cs`（QA 构建）、`PilotBuild.cs`（人物资产装配）、`NewMapBuild.cs`（地图资产）；`BuildMatch.cs` 是旧 Fleet→Sortie 场景生成器，不建议对当前手工维护的 `Sortie` 场景运行。
- `ArtSource/NewMaps/`：山区 / 城市 Blender 源文件与生成脚本。
- `ArtSource/Pilot/`：Aviator V2 Blender 源文件、预览与生成脚本。
- `Docs/`：操作说明、进度记录、视觉升级记录、地图说明、评审建议、QA 截图与总览。
- `Docs/JET-Visual-Assets/`：当前版本实机截图与总览；`JET-Visual-Upgrade.md` 记录了完整改动和验证数据。

## 文档索引

- [玩法与操作说明](Docs/Controls.txt)
- [视觉升级与总览](Docs/JET-Visual-Upgrade.md)
- [地图与战区说明](Docs/JET-Maps.md)
- [详细进度与测试记录](Docs/JET-Progress.md)
- [游戏评审与优化建议](Docs/JET_游戏评审与优化建议_v2.0.md)
- [Aviator V2 动作总览](Docs/JET-Visual-Assets/JET-Avatar-Overview.jpg)
- [视觉总览](Docs/JET-Visual-Assets/JET-Visual-Overview.jpg)
- [三战区战术小地图总览](Docs/JET-Visual-Assets/JET-Minimap-Overview.jpg)

## 已知边界

- 仅提供 Windows x86_64 构建流程；未提供移动端、主机或手柄映射。
- 联机为同一局域网的主机权威 TCP 房间（端口 `38761`），没有公网匹配、NAT 穿透、中继或专用服务器。
- 仓库不附带已打包程序；可运行成品在本地发布目录或另行分发的压缩包中。
- 仓库未附开源许可证；如需再分发，请先确认作者许可。

账号和偏好仅保存在本机。仓库不包含个人存档、Unity 缓存、日志或已打包程序。

# JET 视觉升级 / Golden Hour Editorial

本轮只升级表现层与文案，不改玩法数值、输入逻辑、联机协议或存档结构。保留原有低多边形 / 像素块航空器的识别度，把它整理成一套更完整的 **「黄金时刻航空队画报」** 视觉语言：暖金夕照、冷蓝阴影、圆角玻璃仪表、克制的金色强调与有呼吸感的字体层级。

## 成片

- [视觉总览](<D:/jet/Docs/JET-Visual-Assets/JET-Visual-Overview.jpg>)
- [白天 / 黄昏 / 夜晚三时段总览](<D:/jet/Docs/JET-Visual-Assets/JET-Time-of-Day-Overview.jpg>)
- [群岛 / 山区 / 城市三战区总览](<D:/jet/Docs/JET-Visual-Assets/JET-Map-Overview.jpg>)
- [地图建模精修与无 UI 俯瞰总览](<D:/jet/Docs/JET-Visual-Assets/JET-Map-Detail-Overview.jpg>)
- [5v5 十席 / 对局 / 战报总览](<D:/jet/Docs/JET-Visual-Assets/JET-5v5-Overview.jpg>)
- [三战区彩色战术小地图总览](<D:/jet/Docs/JET-Visual-Assets/JET-Minimap-Overview.jpg>)
- [Aviator V2 人物模型与走跑跳游总览](<D:/jet/Docs/JET-Visual-Assets/JET-Avatar-Overview.jpg>)
- 完整 1600×900 实机截图位于 [JET-Visual-Assets](<D:/jet/Docs/JET-Visual-Assets>)
  - `01-title`、`02-settings`、`03-lobby`、`03b-guide`
  - `04-ground`、`04b-workshop`、`04c-wheel`、`05-hangar`
  - `06-flight-jet05`、`07-flight-damaged`、`08-final-three`、`09-results`
  - `10-title-day`、`11-title-dusk`、`12-title-night`、`13-flight-day`、`14-flight-dusk`、`15-flight-night`
  - `16-title-archipelago`、`17-title-mountain`、`18-title-city`、`19-flight-archipelago`、`20-flight-mountain`、`21-flight-city`
  - `22-flight-mountain-day`、`23-flight-mountain-night`、`24-flight-city-day`、`25-flight-city-night`
  - `26-showcase-mountain-day`、`26b-showcase-mountain-station`、`27-showcase-mountain-dusk`、`28-showcase-city-day`、`28b-showcase-city-harbor`、`29-showcase-city-night`
  - `30-minimap-archipelago`、`31-minimap-mountain`、`32-minimap-city`

## 美术方向

- **主标题 / 准备页**：大留白、深靛玻璃面板、金色短线与小号英文眉题；中文标题保持稳，英数读数用更有航空仪表感的 Bahnschrift。
- **配色**：暖金 `#FFB530` 为唯一主强调色，冷青与珊瑚只用于阵营；背景从原先偏白的高亮天光调整为金光与靛蓝的夕照，既有对比又不压暗可玩性。
- **界面材质**：所有主面板、主要按钮、提示条、seat 卡、机库行、结算队员行和输入框统一成抗锯齿圆角；添加柔和投影、顶部漫射高光、细描边和强调短线。小号装饰线仍保持克制，不遮挡内容。
- **飞行体验**：天空改为程序化多层云海与 HDR 太阳；海面压深并带暖金反光；新全屏后处理提供泛光、轻胶片色调映射、冷暖分离、暗角、微色散和细颗粒。所有界面由独立 UI 相机渲染，文字保持锐利。
- **机体材质**：烤漆 shader 加入细粒/大块色差、金属反射与天空色轮廓光；座舱采用实时座舱玻璃 shader（菲涅尔天空边缘 + 太阳侧高光）。
- **机体建模细节**：按每架飞机的真实网格包围盒自动加装左红右绿航行灯与尾部白色频闪灯（带呼吸与双闪节奏，由 HDR 泛光提亮）；高速巡航时玩家机翼尖出现更细、更短的水汽丝带，加力时恢复完整强度。尾焰缩小并柔化。
- **可读性细节**：HUD 改成双行身份牌（`PILOT 01 / ALPHA` + 机型），`SCORE / 个人积分` 分行，队友名牌限制在安全区域并改成圆角玻璃底；弹射键提示并入底部控制条，不再压住机身中心或通知；底部控制条持续显示但在开局后降低存在感。

## 主要文件

- 着色器：[JetGrade.shader](<D:/jet/Assets/Flight/Resources/JetGrade.shader>)、[Daybreak.shader](<D:/jet/Assets/Flight/Resources/Daybreak.shader>)、[Enamel.shader](<D:/jet/Assets/Flight/Resources/Enamel.shader>)、[JetGlass.shader](<D:/jet/Assets/Flight/Resources/JetGlass.shader>)、[Tide.shader](<D:/jet/Assets/Flight/Resources/Tide.shader>)
- 渲染与机体：[Coast.cs](<D:/jet/Assets/Flight/Coast.cs>)、[ChaseView.cs](<D:/jet/Assets/Flight/ChaseView.cs>)
- UI 系统：[Interface.cs](<D:/jet/Assets/Flight/Interface.cs>)、[FlightDeck.cs](<D:/jet/Assets/Flight/FlightDeck.cs>)、[PilotDesk.cs](<D:/jet/Assets/Flight/PilotDesk.cs>)、[Instruments.cs](<D:/jet/Assets/Flight/Instruments.cs>)、[Front.cs](<D:/jet/Assets/Flight/Front.cs>)、[Report.cs](<D:/jet/Assets/Flight/Report.cs>)、[Briefing.cs](<D:/jet/Assets/Flight/Briefing.cs>)
- 自动截图 QA：[VisualCaptureChecks.cs](<D:/jet/Assets/Flight/VisualCaptureChecks.cs>)（`--visual-capture`、`--flicker-capture`、`--time-capture` 与 `--map-capture`，仅 `JET_QA` 构建）
- 地图建模与验证：[build_maps.py](<D:/jet/ArtSource/NewMaps/build_maps.py>)、[NewMapBuild.cs](<D:/jet/Assets/Editor/NewMapBuild.cs>)、[MapChecks.cs](<D:/jet/Assets/Flight/MapChecks.cs>)、[三战区说明](<D:/jet/Docs/JET-Maps.md>)
- 审阅总览：[JET-Visual-Overview.jpg](<D:/jet/Docs/JET-Visual-Assets/JET-Visual-Overview.jpg>)

## 追加修复｜地图块闪烁（z-fighting）

**根因**：群岛 FBX 的地表由完整 `Land`（沙地/草地顶层在 8.00–8.02 m）和一层装饰性的 `Meadow` 草斑（8.027–8.039 m）叠加。两层只差 7–19 mm；相机近裁面 0.3、远裁面 10500 的 24 位透视深度精度在数百米外已经大于这个间隔，镜头稍微一转，同一块地形就在绿色 Land 与浅色/草斑层之间反复抢占深度，表现为地图块闪烁。

**修复**：

- 不再渲染冗余 `Meadow` 叠加层（10 个 `Meadow*` 渲染器在 `Coast.WorldArt()` 中停用）。`Land` 本身包含完整沙岸与草地，停用后颜色更干净、层次稳定，不移动任何碰撞体、角色高度或地图布局。
- 地形渲染器不再向自己的 1 cm 薄叠层投射阴影（仍正常接收树木、建筑、角色投下的阴影）。
- 所有 `PaintRRGGBB` 世界材质在转换到 `Enamel` 后显式从名字解码回原色；此前部分 Paint 被清成默认灰，导致修复后露出的草层发灰。修好后 Land 恢复应有的草绿/沙色。
- 阴影、烤漆材质仍走统一的视觉语言；`Step01QA` 中新增 `--flicker-capture`：冻结同一场景，仅切换相机近裁面（0.3 → 0.8）捕捉深度量化变化，并保留旧叠加层的对照帧。

**验证**：冻结飞行场景的 A/B 中，修复态两座主岛在 `near=0.3` 与 `near=0.8` 两帧的最大通道差 ≤1（稳定）；重新开启旧 Meadow 叠加层的对照帧，左岛最大差 14、右岛最大差 7，左岛有 13 个像素差 >8。重新出图的标题、地面与飞行画面里草地稳定为绿色，原来的块状跳色消失。全量单机与双进程 QA 再次全部通过（数字见下）。

## 追加功能｜三时段：白天 / 黄昏 / 夜晚

准备页右上角新增 **`TIME OF DAY / 时段`** 三段选择：`白天`、`黄昏`、`夜晚`。房主点击即可在准备页与后续整局切换并同步给同房玩家；选择写入本机偏好，下一局/重开保留（`Rematch` 携带 `World.timeOfDay`）。对局规则、地图碰撞和数值完全不变。

- **白天**：清透蔚蓝天顶、松散暖白云团、低雾度亮地平线；近白暖阳主光 + 淡蓝天空补光，海面转为明亮的青蓝与高对比反光；后处理降低暗角与泛光，提高饱和度，飞机呈现明亮涂装。
- **黄昏**：保留原有黄金时刻基调——桃橙地平线、靛蓝天顶、金受光云团、暖金海面反光、暖主光 + 冷补光、较暖后处理。
- **夜晚**：深靛蓝夜空、细小星群、冷白月光与月晕、蓝灰云层；月光主光 + 冷色补光、压低环境地色、深蓝海面与月光碎银反光；后处理略微降低色温、增强泛光/暗角，机体航行灯与尾焰更突出。
- **实现**：`Daybreak.shader` 增加 `_Phase` / `_SunDir` 与三套天空/云/星空/月亮调色；`Tide.shader` 增加 `_Phase` / `_SunDir` 与三套海水反光/浮沫；`Coast.ApplyWorldTime()` 统一切换主光、补光、环境光、雾、天空与海面材质并同步 `ChaseView.dayPhase`；`ChaseView` 根据时段调整泛光阈值/强度、曝光、对比、饱和、暖度、暗角、颗粒与色调映射。UI 独立渲染，不受日夜配色影响。
- **验证**：`--time-capture` 在标题与飞行场景各输出白天/黄昏/夜晚三张 1600×900 截图（`10`–`15`）；`Probe(900,60)/(1010,60)/(1120,60)` 点击三段控件后日志为 `TIME_UI day 0 / dusk 1 / night 2`。最终构建后全量单机与双进程 QA 再次通过。

## 追加功能｜三战区：群岛 / 山区 / 城市

准备页右上角在时段控件旁新增 `THEATRE / 地图` 三段选择：`群岛`、`山区`、`城市`。房主切换后同步给同房玩家、写入本机偏好、在 `Rematch()` 中保留；进入对局前即可切换真实地图背景与碰撞环境。详细设计与复现命令见 [JET-Maps.md](<D:/jet/Docs/JET-Maps.md>)。

- **山区（Alpine Range，当前半尺寸版）**：112×156 连续低多边形山体（约 3.5 万三角形、单元随版图缩半），最高峰约 748 m；河谷、4 座椭圆高山冰湖与地形整体按 X/Z 1/2 缩放，雪线/岩层/草甸按低频噪声成片分色；8 个台地保留 1 座哨所 + 2 座原尺寸雪顶木屋（16 座 Chalet）、201 棵半尺寸针叶树、4 座原尺寸山顶中继塔，以及中央地标 `Frostline Alpine Institute`（尺寸不变，双木翼学院、阶梯金顶天文台、暖窗带与天线，1.25×）。
- **城市（Metro City，当前半尺寸版）**：7,312 个 **50×50 m** 地表格（原 100 m 格网缩半，面积 1/4），188 栋**原尺寸**建筑，另有公园水景与 152 棵半尺寸街树；高层保留裙楼/退台/屋顶冠部/天线/霓虹鳍条/屋顶广告牌，低层保留屋顶设备与雨棚；东/西两座原尺寸货运码头（4 台门吊、集装箱堆场、CIQ 小棚）、中央 `JET Spire` 原尺寸保留。夜间窗灯使用 Enamel `_EmissionColor` 随三时段调节。
- **实现**：`ArtSource/NewMaps/build_maps.py`（Blender 4.5，保存 `.blend` + FBX + JSON）→ `Assets/Editor/NewMapBuild.cs`（导入 FBX、共享机场 kit、碰撞与资源映射，生成 `Resources/Maps/Mountain.prefab`、`City.prefab`）→ `Coast.DressMap/EnsureMap/ApplyWorldMap`（运行时按需实例化、设施归属当前地图根、切回时规范化跑道归属）。`World.map` 随快照同步、`Rematch` 保留；标题页/准备页的战区名称、眉题、页脚随地图变化。
- **验证**：`--map-capture` 点击地图三按钮日志 `MAP_UI archipelago 0 applied 0 / mountain 1 applied 1 / city 2 applied 2`；`--map-test` 两新区 `pads=8/8`、`runways=2`、`depots=2`、`pumps=14`，蓝方起点 `grounded=True onRunway=True`；全新进程 `--map-red-test` 红方起点 `jet=(0,10.15,14003.70)`、`friendlyRunway=1 enemyRunway=1`，无异常。新增 `--map-beauty` 无 UI 俯瞰/近景截图 6 张（`26`–`29`，含 `26b`/`28b`）。最终构建后全量单机与双进程 QA 再次全部通过。

## 追加修复｜界面文字遮挡与截断

- **准备页地图/时段分组标题**：`THEATRE / 地图` 与 `TIME OF DAY / 时段` 原在 y=27，字号 10 的行高与 y=43 的三段按钮重叠，标签下半被按钮遮住；现上移到 y=16，标签与按钮之间留出安全间距。`03-lobby.png` 与 `ui-audit-lobby-longname.png` 已复核两者完整可读。
- **对局中打开设置**：`对局仍在进行…` 提示原来居中在 x=370，与左侧「设置」大标题重叠；现改为左对齐于 x=304、文案精简为 `对局进行中 · 战机会继续飞行`，与标题和右上返回按钮都不相碰（`ui-audit-settings-match.png`）。
- **动态昵称**：准备页席位名 7 字后截断加 `…`，结算/战况总览席位名 6 字后截断；14 字长昵称在席位卡、战况总览中均不再压到头像、加号或「战机」列（`ui-audit-lobby-longname.png`、`ui-audit-results-tab-longname.png`）。
- **入场遮罩**：原先写死的 `群 岛 战 区` 改为随 `World.map` 切换（群岛 / 山区 / 城市），避免选其他战区仍显示群岛。
- **新增 `--ui-audit`**：额外检查/留存准备页长昵称、5 页新手指引、对局中设置、带长昵称的 Tab 战况总览共 8 张（`verification/ui-audit3/`）；所有文字均在面板内，无相互覆盖。最终构建后全量单机 QA 与双进程联机 QA 再次通过。

## 追加规则｜5v5：十席、每队五人

- **核心常量**：`Sortie.TeamSize=5`、`Sortie.TotalPilots=10`；`World.seats / names / victories / losses / formation` 与 `jets` 全部扩展到 10，蓝方 0–4、红方 5–9。`Home`、队伍颜色、助攻/击落/弹射记分、Bot 敌我搜索与重生、`Coast` 机轮/尾迹/受损烟数组全部改为按 `TeamSize/TotalPilots` 计算。
- **准备页十格**：标题与页头文案改为 `5 v 5 / 20:00`；左右两队各 5 行（01–05），行高由 63 压到 40、步长 43，新增行从 y=222 起，人机难度/训练/开始按钮坐标保持不变。房主可把玩家移到红方或任一空位；`world.names.Length` 与握手上限同步到 10。
- **九个人机的流程**：单机 1 人 + 9 AI 满员；两队各 5 个停机位，编队改为 `{-2,-1,0,1,2}`，停机位 x=-24·formation、z=Base±(32·formation−3.7)，滑行/候场边界 `OnApron` 扩到 |x|<55、|z|<80。补齐外圈停机位到舱门的 `WalkY` 高度判定，外圈人机也能完成 商店→登机→滑行→起飞 全流程。`--step12-test` 日志确认 9 架 AI 全部进入 Patrol。
- **HUD 与战报**：四名队友标记只取本队 5 人；标签改为向上层叠，并同时躲避已放置标签与其他队友的准星/箭头图标，活动范围避开两侧 HUD 与底部操作栏。结算与 Tab 战况总览各显示 5 行（行高 40、步长 45），按钮与提示位置保留；BattleReport 的 `seats` 数组写出 10 个角色。
- **联机**：`ProtocolVersion` 升到 3（旧 3v3 客户端会因版本不同被拒绝）；握手随机分配 0–9 的空席、`Seat()` 范围扩到 10、房间/再战复制 10 席的昵称/战绩/编队与飞机 life。双进程测试覆盖的设置、伤害、贡献、弹射、重连/再战全部通过。
- **验证**：新增 `--five-test` 7 项：常量、十个状态数组、玩家能坐到红方 05 席并返回蓝方、1 人+9 AI、10 架飞机都在场、蓝5/红5 各自基地坐标，全 PASS。最终构建单机全量与六组双进程联机 QA 全绿（见 `verification/fivefinal2-*` 日志）；`--ui-audit` 8 张长昵称/五页指引/对局中设置/Tab 总览均无遮挡。

## 追加设置｜显示模式：全屏 / 窗口

- **设置页 UI**：右栏标题改为「声音、显示与控制」，在「显示缩放」与「Y 轴反转」之间新增 `显示模式` 一行：两个紧邻按钮 `全屏`（当前选中时金色高亮）/ `窗口`。为容纳新行，右栏各行步长由 49 收至 47，新手指引下移到 y=526、底部返回/离开按钮下移到 y=572，仍在设置卡片内且无遮挡；`02-settings.png` 已用最终构建重拍。
- **默认与持久化**：偏好键 `JET_Fullscreen` 缺失时默认 **1（全屏）**；`LoadOptions()` 读取，点选按钮立即 `PlayerPrefs.Save()`。选择窗口后重开游戏仍以窗口启动；删除偏好或首次运行恢复全屏。
- **实际切换**：`ApplyDisplayPreference()` 在 `StartSound()` 的选项加载后执行；全屏使用 `Screen.SetResolution(Display.main.systemWidth, systemHeight, FullScreenMode.FullScreenWindow)`；窗口模式取显示器宽 83.3%（上限 1600），按 16:9 得到 1600×900 并在较小桌面上自动缩小到可用高度以内；`PlayerSettings` 的 `fullscreenMode` 也由 Windowed(3) 改为 FullScreenWindow(1)。
- **命令行优先**：检测 `-screen-fullscreen`、`-screen-width`、`-screen-height`、`-window-mode`、`-windowed`、`-popupwindow`、`-batchmode`、`-nographics`；命中任一参数时跳过偏好应用，因此 `--visual-capture` / `--map-capture` 等 1600×900 窗口截图与全量批处理 QA 不被全屏偏好干扰，也不会写入该偏好。
- **实测**：新增 `--display-test` **10/0 PASS**：CLI 覆盖检测 3 项、未设置时默认全屏、窗口/全屏偏好保存与重读、1920×1080→1600×900、小桌面窗口适配、真实点击两个按钮的 `Probe` 验证。实机 `--display-smoke`（2560×1440 主屏）：清空偏好后首次启动 `fullscreen=True / FullScreenWindow / 2560×1440`；点击/切换到窗口 `fullscreen=False / Windowed / 1600×900`，保存偏好后全新进程直接以 1600×900 窗口启动；再切回全屏 `fullscreen=True / FullScreenWindow / 2560×1440`。测试结束已删除偏好，交付为干净的首次启动默认全屏状态。
- **回归**：设置页新按钮坐标同步更新 `ProfileChecks` 的指引按钮点击点（x=790,y=546）；最终构建单机全量（含 display 10/0、five 7/0、pilot 22/22、settings 23/0 等）与六组双进程 QA 再次全部 0 失败。`Docs\Controls.txt` 已补充显示模式说明。

## 追加功能｜M 键彩色战术小地图

- **唤出方式**：仅在对局内（page=2、无面板/机库打开、入场字幕结束后）按 `M` 切换打开/收起；`Esc` 也会先关闭地图；地图不暂停战斗、不抢鼠标，面板/机库/结算/Tab 战况会覆盖或关闭它。底部 HUD 操作条改为 `… · M 地图 · Tab 战况 · Esc 菜单`（字号 13），新手指引同步提及 M。`MinimapTest` 用 `ToggleMinimap` 验证开/关状态。
- **三张彩色地形底图**：`Assets/Flight/Resources/Maps/minimap_{archipelago,mountain,city}.png`，660×1140，由 Blender Workbench 从各图实际 FBX+JSON 编排的顶视渲染（`ArtSource/NewMaps/make_minimaps_blender.py`，其中群岛按运行时同一半尺寸规则处理），再以 Python 合成深海渐变、海岸光晕与战术网格（`ArtSource/NewMaps/compose_minimaps.py`）。底图覆盖版图缩放后的空域 x=±2750、z=2250…11750；红方主机场在上、蓝方主机场在下。地形色调：群岛=水域/草甸/海岸沙滩/跑道；山区=冰湖/河谷草甸/岩地/雪线；城市=水域港池/公园绿地/城区屋顶/道路码头。
- **实时标记**：金色自机箭头（位置与朝向实时取自 `crew.Position/ crew.Facing` 或 `transform` 对应值）、4 名队友（白边亮青圆点，仅己方队伍，死亡时隐藏；步行用 `person` 位置）；`--minimap-capture` 用四个空域位置展示队友点，正常对局位置持续由世界状态实时刷新。
- **机场与加油站**：
  - 2 座**主机场**：蓝方 (0,0)、红方 (0,14000)，阵营色环形跑道图标 + 名称标签；
  - 4 座**小机场**：(-1190,4080)/(1190,4080) 蓝方，(-1190,9920)/(1190,9920) 红方，小号环形图标 + “小机场”标签；
  - 4 座**简易加油站**：x=-3300/-1100/1100/3300, z=7000，金色菱形。
- **双方建筑**：从当前地图根实时统计 `HangarBlue/HangarRed/TowerBlue/TowerRed/Depot` 的真实位置，验证计数：群岛蓝12/红12，山区蓝6/红6，城市蓝6/红6；因为基地建筑实际聚集在极小范围，在对应机场图标上方按“最近基地”聚合绘制同数量的 3.6px 实心阵营方块（主基地 3×2 格、群岛小机场 3 格），并在右侧图例与说明注明「按基地聚合显示机库、塔台与武器库」。这样既保留真实阵营归属，也能在所有缩放下看清颜色与数量。
- **图例与排版**：模态卡片 852×672；左 310×535 彩色地图，右侧「LEGEND / 图例」（自己、队友、蓝/红主机场、蓝/红小机场、简易加油站、蓝/红建筑）+ 每图专属「TERRAIN / 地形着色」色块 + 实时提示 + M/Esc 收起提示；所有文字在卡片内无截断。
- **纹理导入**：四张 PNG（含 `minimap_self.png` 40×40 金色纸飞机箭头）使用 `nPOTScale=0`、`enableMipMap=0`、`textureCompression=0`，保持 660×1140 原尺寸与清晰边缘。
- **验证**：新增 `--minimap-test` **14/0 PASS**（三张底图加载与精确尺寸、空域朝向、2/4/4 站点分类、三地图双方建筑计数与边界、开/关、自机标记随位置变化、队伍标记数据源、UI 绘制）；`--minimap-capture` 输出 `30-minimap-archipelago`、`31-minimap-mountain`、`32-minimap-city` 并合成 `JET-Minimap-Overview.jpg`。最终构建单机全量（minimap 14/0、display 10/0、five 9/0、map 测试、settings 23/0、battlelog 14/0、onboarding 15/0、pilot 22/22、step04–14 全 0 失败）与六组双进程（settings 14/14、step07 13/14、step09 6/6、step10 9/4、step12 3/3、step15 15/8）再次全部通过；`Docs/JET-Visual-Assets` 现有 37 张 PNG 实机图。

## 追加版图｜三战区水平缩小 1/2（面积 1/4）

- **统一规则**：以 `(0,7000)` 为中心，所有地形/海岸/城市地面/湖泊在水平 X/Z 各缩为原来一半，面积变 1/4；高度不缩。`Airspace` 边界改为 **x=±2750、z=2250…11750**（原 x=±5500、z=-2500…16500），入界缓冲从100缩为50 m，HUD 边界告警从450缩为225 m。`WorldLayout` 集中定义缩放、新基地锚点与 10 个原始/新版锚点。
- **群岛**：`Coast.ScaleArchipelago()` 在 `DressMap` 前对 Sortie 场景内 10 个 legacy `Island` 根进行内存压缩：`Land/Meadow/Clearing/Field` 与 `Tree` 的 X/Z 缩半（树整体半尺寸），船场/跑道/铺装 `Strip` 与 `Runway/HostileRunway` 及 Depot/Hangar/Tower/Pump **保持原尺寸**，按最近旧锚点（2 主机场+4 小机场+4 中立站）刚性地移动到新中心；`SHOP/LUCK/Apron/Mast/Tug` 随后由 DressMap 按新位置生成。日志 `ARCH_SCALE terrain=34 buildings=38 trees=2694 unknown=0`（另有12项 `Strip/Runway` 不缩放，随后 DressMap 补齐设施）。
- **山区**：`build_maps.py` 以原高度函数的前缩放坐标取样重建 112×156 山面，峰高约 748 m，地形、湖泊、河谷轮廓缩半；8 个机场/补给台地和基地的平整区保留足够承载原尺寸机场套件与建筑，Outposts/Chalets/AlpineStation/SummitTower/机场套件尺寸不变、位置迁到半尺寸锚点，树改为201棵半尺寸。旧最高峰约755 m/390棵为新版生成参数之前的记录。
- **城市**：`build_city_v3()` 重排 50 m 地表格（仍为 7,312 格但单格面积1/4）、道路/公园/水池/码头随轮廓缩半；**建筑模型与高度完全不再缩放**，在 100 m 间距地块上保留 188 栋（裙楼/退台/屋顶冠部/广告牌/霓虹等原有建模语言，188≈707/4 的面积密度），街区保留区/道路/公园做碰撞与占位检查，避免互相压叠与侵入主基地、8 个小机场/加油站区、Spire。码头门吊/集装箱/海关棚原尺寸搬到新岸边，街树152棵半尺寸；Spire 尺寸不变。
- **运行时联动**：`WorldLayout` 替代旧基地坐标（蓝色主基地 z=3500、红方 z=10500；小机场±595,z5540/8460；加油站x=-1650/-550/550/1650,z7000），更新 `Room.Home`、`Squad.Base`、`Sortie.Location/Bot` 的 orb/巡逻轨道（1250→625、900→450、orb散布偏移减半）、AI 进近航线（1600/1450/480/350 → 800/725/240/175，入口偏置450→225）、训练/测试出生点、小地图站点数组。修复多处 `Home>0` 旧假设（蓝方 home 不再是0）为 `Home > CenterZ/有符号判断`。
- **验证**：`--five-test` 增至 **9/0**（新增版图缩放常量/空气墙断言），`--map-test` 新区 `pads=8/8, runways=2, depots=2, pumps=14`，蓝/红出生 `crew.z=3500/10500、jet.z=3496.3/10503.7`；`--minimap-test` 14/0（新坐标与地图对齐），并重渲染三张660×1140小地图。最终构建全量单机与六组双进程 QA 全部通过；37张截图、6张总览已用新地图重拍。`JET-Maps.md` 已记录新尺寸/坐标与构建说明。

## 追加角色｜Aviator V2 精细航飞服与走跑跳游重制

- **模型重建**：新增 `ArtSource/Pilot/build_pilot.py`（Blender 4.5，保存 `pilot_v2.blend`、导出 `Assets/Flight/Pilot/Pilot.fbx` + `Pilot.json`）；新增 `Assets/Editor/PilotBuild.cs`（正常 FBX 网格 + 手工 Standard 材质 → 装配 `Assets/Flight/Resources/Pilot.prefab`）。最终 **15 个网格部件 / 17 个关节变换 / 9,680 三角面 / 运行时 16,992 顶点**，高1.91m、宽0.79m；旧版为两张方块肢体+单个块面身体。  
- **细节**：低多边形圆润头盔（分面白壳、红色贯通顶脊、深色环绕风挡+青色反光条、呼吸面罩/中央调节阀/双侧气管/话筒杆/耳罩/天线），定制飞行服（立领、拉链、背带、快拆扣、四个胸袋、腰带+金扣、侧袋、背心、救生背包、背翼徽章/名牌）；护肩、橙色袖带、臂章、肘垫、护腕、手套带五指与拇指；大腿工具袋、腿带、膝垫、胫骨护板、战靴（鞋底/包头/鞋带/拉环）；使用 Standard 材质与既有深蓝/青/橙/金/白配色。   
- **结构/防穿模**：`PilotRig.cs` 用分层刚性网格关节：`Spine→Head`、`Spine→Arm0/1→Elbow0/1→Wrist0/1`、`Root→Boot0/1→Knee0/1→Ankle0/1`，肩球、肘垫、膝垫、踝口在关节处做重叠球/套筒遮缝；护具/口袋贴在各自肢体，抬臂/屈膝不会把装饰留在原地；迁移时移除旧的 `Coast "Pack"` 浮片叠层并让 `GroundCrew.Awake()` 用新 prefab 替换旧序列化模板（玩家、AI 与 `--map-beauty` 共用），`GroundCrew.Setup()` 改为把手套/油枪挂到真实右腕。
- **动作**：`PilotRig.PoseGait(phase, walkBlend, runBlend, carryBlend, breath)` 交替髋/膝/踝+反相摆臂，走路屈膝轻、跑步屈膝更深/前倾/屈肘摆臂；`PoseAir` 收膝、抬臂、下降伸腿；`PoseLanding` 对称屈膝缓冲；`PoseSwim` 自由泳划水+打腿并与踩水姿态混合；`PoseParachute` 双臂上举。`GroundCrew` 增加状态平滑混合（走/跑/携带/游泳），按当前髋膝踝计算最低鞋底并把整个人抬到/贴住地面，消除落脚穿地；脚步相位保留原速度（走3.4m/s、跑7m/s、跳高约1.6m不变）。AI 行人改用同一 rig 的走/跑/跳姿态；水面基准高度从 `-0.55` 提到 `-0.38`（水面状态检测仍为 y≤0），让肩臂动作更易读。  
- **验证**：新增 `--pilot-anim-test` **15/0 PASS**（rig/15网格/16992顶点；idle 脚底间隙0.000m；walk 髋20.99°/膝32.5°/肘21.99°、最大脚底穿地0.001m；run 髋38°/膝76°/肘68°、穿地0.004m；jump 高1.596m、屈膝66°、抬臂30°、落地穿地0.000m；swim 臂摆76.38°、屈膝37.32°且保持水面）。新增 `--pilot-capture` 输出 `33-avatar-idle.png`–`37-avatar-swim.png`、`38-avatar-parachute.png`（另有 `33b-avatar-closeup.png` 与 `JET-Avatar-Overview.jpg`）；`04-ground` 用最终模型重拍。最终全量单机+双进程 QA 全通过（见 `JET-Progress.md` 最新追加；`pilotfinal-*` 日志）。

## 追加运动｜伞降提速与伞控手感

- **速度**：`GroundCrew.Chute` 由旧的中立下降6.5m/s、平移7m/s、前倾加速11m/s、后拉减速3.5m/s、转向65°/s，提升为 **中立下降10.5m/s (`+61.5%`)、W俯冲下降12m/s、S缓降8.5m/s；中立平移10.5m/s、W前冲16m/s、S后拉5.5m/s；转向85°/s**。所有下降模式均快于旧值，同时保留比旧版更快的缓降档便于着陆。
- **手感**：水平速度用 `chuteSpeed` 以24m/s²加速/20m/s²减速平滑过渡，避免W/S瞬间跳速；`chuteBank`平滑形成转向坡度，驾驶舱外视角随坡度滚转与俯仰，伞衣做位置漂移/倾斜/浮沉摆动，新增7片连续拱形伞衣和4根悬挂线。伞降人员姿态 `PilotRig.PoseParachute` 增加双腿交替摆动、双臂随转弯差动和躯干/头部轻微风摆；落地自动收伞并转入0.32s的屈膝缓冲姿态，不再直接跳回站立。水面落地后仍切入游泳状态。
- **验证**：新增 `--chute-test` **8/0 PASS**：中立下降10.5m/s、中立平移10.5m/s、俯冲下降12m/s/平移16m/s、缓降下降8.5m/s/平移5.5m/s、0.26s转向22.10°；伞降落地自动收伞/保持飞行员存活，落地屈膝缓冲65°。`--step10-test` 8/0（原弹射/伞降测试）及全量单机/双进程 QA 全通过。

## 验证

- `Step01QA.Build` 成功，最终 `jet.exe` 在 `D:\jet\Builds\Step01QA\jet.exe`。
- 最终构建以 `--visual-capture`、`--time-capture`、`--map-capture`、`--map-beauty`、`--minimap-capture`、`--pilot-capture` 实际窗口渲染生成 **45 张 PNG**（含新角色六姿态+特写、受击红边 `39-damage-flash.png`、6 张无 UI 展示、3 张 M 键战术小地图）与 **7 张 JPG 总览**；检查了标题、设置、准备、图鉴、地面、商店、转盘、机库、飞行、受损、最后三分钟、结算、三图小地图，以及白天/黄昏/夜晚与群岛/山区/城市（含新区日夜、地标与港区）和新人物 idle/walk/run/jump/swim/parachute 画面。视觉资源已用最终构建重新捕获。
- 美术轮之后全量回归通过：
  - 单机：settings 23/0、battlelog 14/0、onboarding 15/0、pilot 22/22、step04 6/0、step05 19/0、step06 18/0、step07 8/0、step08 12/0、step09 20/0、step10 8/0、step11 24/0、step12 8/0、step13 27/0、step14 13/0。
  - 双进程：settings 14/14（双方）、step07 13/14、step09 6/6、step10 9/4、step12 3/3、step15 15/8。
- 未做任何 git commit / push / 发布。

## 建议下一轮人工审阅

- 用 1920×1080 与 2560×1440 实际显示器看一局：验证泛光强度、细颗粒是否在真实屏幕尺寸上仍合口味。
- 重点看实战中云层是否影响找岛、太阳是否偶尔被 UI 遮住，以及高速时翼尖水汽是否分散注意力。
- 非 16:9 分辨率下已有统一 `unit` 缩放和圆角输入框，但建议再跑一次窗口化实机点击验收。

## 追加平衡｜五型战机差异（Fleet V2）

- **最终数值**（按确认调整：JET02转向34、JET04转向20/HP200、JET05转向30/HP300）：

| 机型 | 定位 | 巡航/加力 m/s | 加速 | 转向 | 机炮单发 | 导弹单发 | 机体HP |
|---|---|---:|---:|---:|---:|---:|---:|
| JET01 先锋 | 入门基线 | 90 / 140 | 8 | 20 | 12 | — | 80 |
| JET02 游隼 | 极限狗斗 | 106 / 160 | 16 | 34 | 16 | — | 100 |
| JET03 海矛 | 全能分水岭 | 112 / 172 | 12 | 28 | 22 | 65 | 125 |
| JET04 重锤 | 重甲炮台 | 94 / 142 | 6 | 20 | 30 | 90 | 200 |
| JET05 极光 | 顶级高速截击 | 132 / 196 | 20 | 30 | 38 | 100 | 300 |

- **差距**：转向系数17–26→20–34，加速8–14→6–20，HP全100→80–300，机炮全20→12–38，导弹全75→65/90/100（前两型无导弹）；武器容量、价格、射速与热量规则不变。
- **跨两级成本**：机炮命中数 JET01→JET03 = 11 vs 4；JET02→JET04 = 13 vs 4；JET03→JET05 = 14 vs 4。JET03 的3枚65伤害导弹全中也只有195<300，无法纯导弹击落JET05；JET04的90导弹可一发击落80HP JET01，JET05的100导弹可一发击落JET01/JET02。
- **入口/显示**：`JetSpec` 增加 `hp/gunDamage/missileDamage`；`JetFlight.MaxHealth`、HUD“当前/最大HP”、维修/复活、AI、联机伤害校验统一按机型；`FlightDeck` 机库面板与 `FleetDesk` 地面机库面板显示机体HP、机炮单发伤害与导弹伤害/数量。换机按血量比例保留损伤；重生/维修/再战回满当前机型HP。
- **导弹联动**：由于 JET05 转向提高至30、JET02为34，旧导弹转向系数75在近距离不再追上满舵目标；将 `MissileTurnRateScale` 从2.0升至2.8（系数105，285m/s下21.11°/s）。`--missile-test` 8/0：旧弹满舵全部EVADED，新弹对JET05及最高转向JET02在300/420/600/900m全命中，直线命中，满舵+热诱弹仍FLARE HIT诱偏。热诱弹仍是可靠反制。
- **QA**：新增 `--balance-matrix-test` **13/0**；全量单机与六组双进程回归全部通过（日志 `jet-qa-temp/fleetv2-*`），明细见 `JET-Progress.md` 最新追加。`Controls.txt` 已更新机库数值表、五队人数笔误修正与导弹说明。

- **收尾**：机库面板新增「机体 HP / 机炮伤害 / 导弹伤害」，boost 标题使用「加力」；重拍 `05-hangar` 等主视觉并更新 `JET-Visual-Overview.jpg`。最终 QA（`fleetv2final-*` / `fleetv2final-room-*`）全绿；`G:\jet\JET-5v5-Release-20261225.zip` 已用 Fleet V2 的干净 Release 覆盖刷新（SHA-256 `E679033F26D66D1C3CE33F75F7D3650E7169153FF888BFFF0A56CFA66F468931`）。
## 追加识别与火力｜敌方标记、机炮弹速翻倍、导弹再强化

- **屏幕**：`FlightOverlay` 现在为全部其他存活飞机绘制标记——青色队友、珊瑚红敌机（视野内红菱形、视野外沿屏幕边界的红色箭头、`敌 N 距离`标签），支持最多9个其他目标的标签避让。截图见 `06-flight-jet05.png`。
- **地图**：`MinimapOverlay` 新增红色菱形 `MiniEnemy` 标记所有存活敌机；图例加入「敌方 / ENEMY」，底部说明更新。见 `30-minimap-archipelago.png`–`32-minimap-city.png` 与 `JET-Minimap-Overview.jpg`。
- **机炮**：子弹速度 **830→1660 m/s（×2）**（`JetWeapons.GunBulletSpeed`），伤害/射速/热量/弹药量/曳光寿命不变。
- **导弹**：转向系数 **105→150**，转向倍率 **2.8→4.0**，285m/s下角速度 **21.11→30.16°/s**（初版4倍、上一版×1.429）。`--missile-test` 8/0：新弹仍能在300/420/600/900m追中满舵JET05与JET02，热诱弹仍能诱偏。
- **QA**：`Step01QA.Build` 后 `hudmarkers-*`：balance-matrix **14/0**、minimap **16/0**（新增敌方地图/屏幕全量计数）、missile **8/0**，全量单机与六组双进程全部通过。文档截图已刷新，`Controls.txt` 同步。
- **收尾（敌方标记/弹速/追踪）**：最终 `Step01QA.Build`（`markers-build1.log`）后 `hudmarkers-*` 全量单机与 `hudmarkers-room-*` 六组双进程全部通过（balance-matrix14/0、missile8/0、minimap16/0、pilot-anim15/0、chute8/0、display10/0、step05 19/0等；房间 settings14/14、step07 15/16、step09 7/6、step10 10/4、step12 4/3、step15 15/8）。重编 Release（`markers-release-build.log`）冒烟正常，`G:\jet\JET-5v5-Release-20261225.zip` 已覆盖刷新：34,072,698 bytes，SHA-256 `C34B6B789C40FF4ED532880CB5529894214A00DFBC9DD5F80FED7A004C1EF41E`（136条目，含版本说明与玩法说明）。

## 追加反馈｜受击红色屏幕边缘闪光

- 玩家受到机炮/导弹命中或重着陆等环境伤害时，屏幕四周出现红色边缘渐变闪光（HUD/准星在上层保持可读）；伤害越高越亮，约0.35–0.65s淡出；画面中央保持透明。主/客机伤害都通过 `ApplyDamage`，环境伤害通过 `ReportEnvironmentLoss` 触发，Begin/End 清空。
- 新增 QA `--damage-flash-test` **7/0**（初始清零、机炮触发>0.5、绘制计数、连续衰减、导弹重击更亮、非致命不误杀、1.4s后归零）；`--visual-capture` 新增 `39-damage-flash.png`（`Docs/JET-Visual-Assets` 现45 PNG+7 JPG）。最终单机全量与六组双进程 QA 全绿。

- **收尾（受击反馈）**：最终 `Step01QA.Build`（`hitflash-build2.log`）后 `hitflash-*` 全量单机与 `hitflash-room-*` 六组双进程全部通过；已重拍全部主视觉截图并新增 `39-damage-flash.png`，Docs 现为45 PNG + 7 JPG。重编干净 Release（`hitflash-release-build.log`）并启动冒烟正常；覆盖刷新 `G:\jet\JET-5v5-Release-20261225.zip`：34,073,432 bytes，SHA-256 `9FE6B1C6A2C406228D47F5C0017F08B92E744E769C7BB13A3127D1926FDF6FBD`。

## 追加导弹｜速度570m/s与45.23°/s转向

- `MissileSpeedScale 1.5→3.0`：导弹 **285→570 m/s（×2）**；`MissileTurnRateScale 4.0→6.0`：转向系数 **150→450**，实际角速度 **30.16→45.23°/s**（初版6倍、上一版1.5倍）；烟迹间隔减半保持连续。
- `--missile-test` 8/0：对满舵JET05命中0.68/0.96/1.36/1.98s，对最高转向JET02命中0.64/0.90/1.28/1.88s；420m直线0.96s命中，满舵+热诱弹在0.82s被诱偏`FLARE HIT`。全量单机与六组双进程回归全绿；`Controls.txt`同步。

- **收尾（570m/s导弹）**：最终 `Step01QA.Build`（`missile2-build1.log`）后 `missile2-*` 全量单机与 `missile2-room-*` 六组双进程全部通过；`Controls.txt`已更新。重编干净 Release（`missile2-release-build.log`）并启动冒烟正常；覆盖刷新 `G:\jet\JET-5v5-Release-20261225.zip`：34,073,520 bytes，SHA-256 `FE38F374BDA3EDCC8F8EDC49A32DBA44EFF69C4C8ADA8CB19A1D1885038CAE6A`（136条目，含版本说明与玩法说明）。

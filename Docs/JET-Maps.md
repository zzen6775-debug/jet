# JET 战区扩展｜群岛 / 山区 / 城市

进入对局前由房主在「作战准备」右上角选择 **地图** 与 **时段**。三张地图共享同一套空域、**5v5（蓝红各 5 席、共 10 名玩家/AI）**规则、机场/武器库/油泵/重生/得分/联机协议与 QA 契约；选择实时生效并随世界快照同步，重开和再战保留，写入本机偏好。

**当前版图（三张地图统一）**：地形/岛链/城市地面等所有地表网格以世界中心 `(0,7000)` 为缩放中心，在水平 X/Z 两方向各缩为原来的 **1/2**（面积 **1/4**），高度不缩；空气墙同步收至 `x=±2750、z=2250…11750`。机库、塔台、武器库、加油站、主楼、`JET Spire`、城镇高楼、码头门吊、跑道与停机坪等建筑/设施模型保持原尺寸，仅把位置迁移到新锚点；拥挤处按“整组刚性移动 + 重新排布”调整位置。

## 三个战区

| 战区 | 视觉与建模 | 玩法锚点 |
| --- | --- | --- |
| 群岛战区 | 保留并修稳原有群岛地图。 | 原始 10 岛、6 个机场跑道、6 个武器库、14 个油泵、8 个中立补给地。 |
| 山区战区 | 半尺寸低多边形连续山体 + 阶梯雪线，最高峰约 748 m；更窄的中央河谷跑道走廊、4 座高山冰湖、8 个高山台地（各 1 座哨所 + 2 座雪顶木屋，共 16 座木屋）、201 棵亚高山针叶树（随版图缩为半尺寸）、4 座山顶中继塔，以及中央地标 `Frostline Alpine Institute`（木质双翼、阶梯玻璃穹顶、天线与暖色窗带）；共用机场套件与 2 个队伍基地。 | 蓝/红基地锚点改为 z=3500 / 10500；建筑保持原尺寸，机场套件/停机/商店/武器库按新锚点整体排布；8 个功能区全部有可站立/可拾取地形；`Field` MeshCollider 由连续山面自身提供。 |
| 城市战区 | 半尺寸切块海岸都会：7,312 个 50×50 m 地表格（总面积1/4）、188 栋原尺寸建筑（裙楼、逐层外凸窗带、退台上部、屋顶机电/天线、霓虹侧条、屋顶广告牌）、公园水景、东/西两座货运码头（4 台门吊 + 集装箱堆场）、中央 `JET Spire`（观光环、金色塔冠、发光鳍，尺寸不变）、两座近端天际线组团；夜间暖/冷窗灯发光。 | 两个队伍基地改至 z=3500 / 10500，8 个小机场/加油站锚点按同中心缩半；都会地表是 `Field` MeshCollider，188 栋合体建筑群是 `CityBuildings` MeshCollider；保留直飞山谷/大街跑道的清晰视觉轴。 |

### 共用设计

- **Blender 4.5 建模源**：`ArtSource/NewMaps/build_maps.py`（保存 `Mountain.blend`、`City.blend`）。脚本与群岛 `islands.py` 使用同一坐标/轴向约定和低多边形像素块语言，输出 `Assets/Islands/Mountain.fbx`、`City.fbx` 与布局 `Mountain.json`、`City.json`。
- **山区地形**：112×156 连续低多边形地表（约 3.5 万三角形，单元大小随版图减半）而不是方块堆；高度由原始 fbm/山脊函数按前缩放坐标采样，保留原峰高度（新网格最高约 748 m）而水平轮廓变为 1/2；河谷宽与冰湖半径同中心减半，基地、8 个功能区与中央站区仍平整到 y=8，保证起降/步行物理且容纳未缩小的建筑。雪线、岩层、草甸按高度 + 低频噪声分色；201 棵半尺寸亚高山树只长在平缓非平整坡面。
- **城市地面**：切块海岸缩为原面积 1/4，50 m 地表格；道路、公园、水景池按半尺寸中心重排（250 m 街区）。188 栋建筑采用 100 m 间距的地块排布，四邻不占道路/公园/保留区，模型尺寸和高度与原城市相同；避免建筑互相压叠与侵入跑道、广场、基地停机区。码头向新海岸外移，门吊/集装箱/海关棚尺寸不变。
- **都会水岸**：东/西两侧水面伸出两座 360×520 m 货运码头（混凝土桩基与铺面），共 4 台黄色门吊（吊臂、驾驶舱、吊索、集装箱）、成排彩色集装箱和 CIQ 小棚，从城市上空与侧面均可辨认。
- **地标**：中央 `JET Spire` 高约 320 m，增加第二观光环、金色横带、四条 LED 鳍与四座底部照明塔；山区 `Frostline Alpine Institute` 位于 z=7000 谷地中心，双木翼学院 + 阶梯金顶天文台 + 暖窗带 + 雷达桅杆，成为中轴终点。
- **共享机场套件**：`NewMapBuild.cs` 从 `Archipelago.fbx` 取 `Strip2 / Depot / Pump / Hangar / Tower / Tree`，在各战区相同锚点放下并生成与群岛一致的 Collider：`Runway`、`HostileRunway`、`Warehouse`、`Fuel cabinet`、`Canopy`、`Tank`、`Pillar`、树 `CapsuleCollider`（layer 2）、机库/塔 `BoxCollider`；山区 `Outpost`/`SummitTower` 和城市建筑/中央塔也加入碰撞。
- **Prefab 生成**：`Assets/Editor/NewMapBuild.cs` 读取 Blender FBX/JSON，建立 `Assets/Flight/Resources/Maps/Mountain.prefab` 与 `City.prefab`；共用调色材质写入 `Assets/Islands/Paint*.mat`。运行时按需实例化，用 `Coast.DressMap()` 统一转换成 `Enamel` 材质并生成 SHOP / LUCK / Apron / Threshold / Mast / Sock / Tug 等共用设施，设施挂到各自地图根，不串图。
- **战区切换**：`World.map`（0/1/2）随 `Snapshot()` 传给客机；`Coast.ApplyWorldMap()` 只在变化时切换三棵地图根并重建当前跑道命名基线；`World.timeOfDay`（0/1/2）三时段同理由 `ApplyWorldTime()` 应用。两者都在准备页由房主点击，禁用状态对客机生效，房主操作会立即更新背景。
- **时间 × 地图**：白天/黄昏/夜晚可与任一地图组合。Enamel 的窗灯 `_EmissionColor` 随时段变化：白天几乎不发光、黄昏微亮、夜晚暖灯 1.15×/冷灯 0.32×，让都会夜景有真正的万家灯火；山区月夜雪山与中继塔同样受三套灯光/后处理控制。
- **战术小地图**：对局中按 `M` 打开的 660×1140 彩色顶视底图分别来自三张地图的 FBX+JSON（`Assets/Flight/Resources/Maps/minimap_*.png`，生成脚本 `ArtSource/NewMaps/make_minimaps_blender.py` + `compose_minimaps.py`）。实时叠加自己/4 名队友、2 主机场、4 小机场、4 简易加油站与双方建筑小方块；建筑按最近基地聚合显示，蓝/红按阵营色区分，图例含每图专属地形配色（详见 `JET-Visual-Upgrade.md` 的「M 键彩色战术小地图」）。

## 准备页操作

右上角两段三段控件：

- `THEATRE / 地图`：`群岛` / `山区` / `城市`。
- `TIME OF DAY / 时段`：`白天` / `黄昏` / `夜晚`。

房主点击后写入 `World.map` / `World.timeOfDay` 与 `PlayerPrefs`（`JET_Map` / `JET_TimeOfDay`），并 `Snapshot()`；客机只读显示当前选中。`Rematch()` 同时保留地图与时段。

## 复现构建

```powershell
# 1. Blender 4.5 生成新地图 FBX/JSON/.blend
& 'D:\Apps\blender-4.5.18-windows-x64\blender.exe' -b -P 'D:\jet\ArtSource\NewMaps\build_maps.py'

# 2. Unity 导入 FBX，生成两张地图 prefab
& 'D:\Apps\Unity\2022.3.62f3c1\Editor\Unity.exe' -batchmode -nographics -quit `
  -projectPath 'D:\jet' -executeMethod NewMapBuild.BuildAll -logFile 'D:\jet-baselines\step01-6b2e9ab-20261224\verification\maps-unity-build3.log'

# 3. 构建 QA 可执行文件（不运行会重建 Sortie 场景的 BuildMatch.Build）
& 'D:\Apps\Unity\2022.3.62f3c1\Editor\Unity.exe' -batchmode -nographics -quit `
  -projectPath 'D:\jet' -executeMethod Step01QA.Build -logFile 'D:\jet-baselines\step01-6b2e9ab-20261224\verification\maps-build-final3.log'
```

## 自动验证

- `--map-capture`：`Probe(630/720/810,60)` 点击地图三按钮，日志 `MAP_UI archipelago 0 applied 0 / mountain 1 applied 1 / city 2 applied 2`；再点击 `Probe(900/1010/1120,60)` 的时段三按钮，日志 `TIME_UI day 0 / dusk 1 / night 2`。
- `--map-test`（蓝方）：两新区 `pads=8/8`、`runways=2`、`depots=2`、`pumps=14`；`Begin()` 后 `grounded=True onRunway=True`，`crew=(-44.30,8.27,3500)`，`home=(-48,8,3500)`。旧群岛 `pads=4/8` 为原有地面物件占中心的既有结果。
- `--map-red-test`（红方，全新进程）：山区/城市 `jet=(0,10.15,10503.70)`、`crew=(-44.3,8.27,10500)`、`friendlyRunway=1 enemyRunway=1`，无 NRE。
- `--five-test`（含版图缩放，9 项）：`WorldLayout.Scale=0.5`、空气墙 2750×4750、基地锚点3500/10500、将越界点推回 x=2750、`TeamSize=5 / TotalPilots=10`、准备页 10 席、红方05/蓝方、1人+9 AI、10架飞机在场且蓝5/红5基地坐标正确，9 项全 PASS；`--ui-audit` 8 张复核十席长昵称与五行战报无遮挡。
- `--minimap-test`（14 项）与 `--minimap-capture`：三底图加载/660×1140 尺寸、红上蓝下朝向、2/4/4 站点数量、三地图双方建筑计数（群岛 12/12，山区 6/6，城市 6/6）、边界范围、地图开关、自机/队友数据源与实机绘制；截图 `30-minimap-archipelago.png`、`31-minimap-mountain.png`、`32-minimap-city.png`，总览 `JET-Minimap-Overview.jpg`。
- 最终构建单机全量 QA（settings 23/0、battlelog 14/0、onboarding 15/0、pilot 22/22、step04–14 全部 0 失败）；双进程（settings 14/14、step07 13/14、step09 6/6、step10 9/4、step12 3/3、step15 15/8）。
- 最终截图：`Docs/JET-Visual-Assets/16-title-*.png`–`25-flight-city-night.png`、`26-showcase-mountain-day.png`–`29-showcase-city-night.png`、`30-minimap-archipelago.png`–`32-minimap-city.png`、`33-avatar-idle.png`–`38-avatar-parachute.png`、`33b-avatar-closeup.png`、`39-damage-flash.png`、`JET-Avatar-Overview.jpg`、`JET-Map-Overview.jpg`、`JET-Map-Detail-Overview.jpg`、`JET-Minimap-Overview.jpg`、`JET-Time-of-Day-Overview.jpg`、`JET-Visual-Overview.jpg`、`JET-5v5-Overview.jpg`。
- 无 UI 俯瞰/近景审图通过 `--map-beauty` 输出 6 张（山区日/暮/学院近景、都会日/港区/夜景），镜头临时接管 `ChaseView.externalView` 并关闭 UI 相机，仅用于 QA 与展示。
- 未做任何 git commit / push / 发布。

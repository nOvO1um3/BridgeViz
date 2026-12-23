# 跨越山水的木构记忆 —— 中国廊桥文化遗产数据可视化与信息交互系统

本科毕业设计原型 · Unity 2022.3 LTS（2022.3.62f3c1）· URP · 单场景 `Assets/Scenes/Main.unity`

> 数据可视化 × 信息可视化 × 三维交互：把全国廊桥宏观数据、桥型与营造知识、木拱结构拆解和营造工序放进同一个可探索的 Unity 应用。

## 当前完成度（原型 v0.7 · 五场景 + 动态溪水 + 四桥高精度模型 + 自然山水地形植被）

- **七个模块**：总览 / 数据地图 / 廊桥图鉴 / 结构实验室 / 代表档案 / 数据故事 / 营造工坊，顶部导航与“退出”按钮常驻；总览、结构实验室、代表档案、数据故事、营造工坊各 3 个子页，**数据地图、廊桥图鉴升级为 4 个子页**。
- **五套可切换三维场景**：山水廊桥主场景（总览首页）、结构拆解实验室、营造工坊、**三维数据展厅**（数据地图第 4 子页）、**三维图鉴长廊**（廊桥图鉴第 4 子页）。总览首页右下角新增“切换暮色 / 切换日景”按钮。
- **总览（3 子页）**：总览首页（三维廊桥主视觉 + 三项核心指标 + 日/暮色切换；**动态溪水**：`BridgeViz/Water` 着色器实时绘制顺流波纹、流光亮带、波峰泡沫与碎闪，15 条水纹顺流循环漂移，乌篷船随波轻微浮沉、漂移与侧倾；**自然山水地形与植被**：由 `landscape_gen.py` 程序化生成 `LandscapeSet.fbx`（约 18 万三角面，13 个网格根对象）——左右岸起伏草甸与远山三层剪影、石砌驳岸与青苔压顶石、河岸与河中苔石、两列踏步石小径、约 800 丛双面草叶草甸、白/黄/粉/紫野花簇、灌木、多枝阔叶树、层叠松树、临水垂柳（垂枝帘）、香蒲芦苇、睡莲与荷花；另配 12 只 `AmbientLife` 蝴蝶在花丛草甸上空巡游扇翅）、数据速览（6 个指标卡 + 省域构成分段条 + 指标口径说明）、阅读路径（推荐路线 + 模块入口卡，路径说明含各模块 4 个子页）。
- **数据地图（4 子页）**：省域排行（柱阵对比 + 省份快速筛选 + 详情卡）、全国廊桥数据总表、口径与地图、**三维展厅**（4 组省域数据柱：福建 547 / 湖南 516 / 浙江 296 / 其他 12 省区 834；柱高映射数量、颜色区分省域；可点击柱体或右上悬浮展签，右侧卡片与对应柱体高亮同步；背景为 6 个年代 × 8 条演示样本的时间轴墙；支持自动旋转、重置视角与返回二维柱阵）。当前仍不展示未经授权的行政区划底图。
- **廊桥图鉴（4 子页）**：桥型图鉴（四张可点击桥型卡 + 详情面板）、年代演变、营造流程、**三维长廊**（四个展台分别陈列四类廊桥的高精度缩比模型：木拱廊桥沿用 10.8 万面高精度模型，风雨桥 3.26 万面 / 44 种材质，石拱廊桥 2.1 万面 / 36 种材质，平廊桥 1.9 万面 / 41 种材质；由 Blender Python 生成 `GalleryBridges.fbx`，具备重檐桥亭、飞檐翘角、瓦垄、分水尖石墩、楔形拱券、错缝桥台、马头墙、栏杆（美人靠）、花格窗、灯笼与匾额等细节；点击展台/模型同步右侧卡片与地灯高亮；支持自动旋转、重置视角与返回桥型图鉴）。
- **结构实验室（3 子页）**：构件拆解（八个构件，支持按钮/模型点选、爆炸拆解、复位、自动旋转与构件说明；增补环形展台、两侧灯带与后墙 3D 标题）、受力原理、操作指南。
- **代表档案（3 子页）**：单桥档案（8 条演示样本）、双桥对比（A/B 独立切换、自动避开重复并高亮差异字段）、样本核验（核验表 + 核验流程 + 扩充计划）。
- **数据故事（3 子页）**：核心结论（三条结论 + 100% 堆叠条 + 推导）、保护行动、数据口径。
- **营造工坊（3 子页）**：搭建挑战（按真实工序：下拱 → 上拱 → 横梁 → 桥面 → 立柱 → 屋顶；带计时、错误计数、完成反馈；场景增补木料架、工具板、两盏吊灯与墙面板）、工序手册、挑战记录。
- **高精度廊桥模型**：由 Sculta-Pipe 生成并经 `LangqiaoModelImporter` 按“部件 × 材质”合并为 **8 个部件根节点 + 68 个材质组**（107,984 三角面，66 种 PBR 配色），同时驱动结构实验室、营造工坊与三维图鉴长廊的木拱展台；景观模式隐藏展示底座，将桥台嵌入两岸。
- **字体与视觉**：思源宋体 + Noto Sans SC，深青绿 / 木色 / 暖金配色；运行时 UI 与 3D 场景均由脚本生成。
- **场景美术强化（Blender 道具套件）**：用 Blender Python 程序化建模 11 件低面数国风道具并合并为单一 FBX（`Assets/Resources/Models/SceneProps.fbx`，保留多材质槽）：六角宫灯（发光灯身 + 红流苏）、石灯、层叠松树、竹丛、香蒲/芦苇、乌篷船、匾额框、木格栅屏（金色回纹框）、柱础、带斗拱柱头的大殿立柱、圆木堆。山水首页加入乌篷船、岸边香蒲、石灯暖光、松树与竹丛；结构实验室加入宫灯与后墙格栅；营造工坊加入宫灯、圆木堆与木格栅；三维数据展厅与图鉴长廊加入立柱、梁架、木格栅墙与成对/成组宫灯，让五个场景从“数据展台”变成完整的国风展厅空间。生成脚本与可编辑工程见 `C:\Users\iieao\Desktop\毕设\sculta_bridge\scene_props_gen.py` / `scene_props.blend`。

## 运行

1. **直接运行构建**：`Build/Windows/BridgeViz.exe`（Windows x64，构建体积约 101.5 MB；该目录被 `.gitignore` 忽略，需本地构建生成）。
2. **在编辑器中打开**：用 Unity 2022.3.62f3c1 打开本目录，打开 `Assets/Scenes/Main.unity` 点击 Play。
3. **命令行重新构建**（PowerShell）：

```powershell
& "D:\iieao\Documents\2022.3.62f3c1\Editor\Unity.exe" -batchmode -quit `
  -projectPath "D:\BridgeViz" `
  -executeMethod BridgeViz.EditorTools.BridgeProjectSetup.BuildWindows `
  -logFile "D:\BridgeViz\Logs\build.log"
```

`BridgeProjectSetup.SetupAndBuild` 会先执行初始化（字体资产、材质资产、场景）再构建。

## 代码结构

| 路径 | 作用 |
| --- | --- |
| `Assets/Scripts/Data/BridgeData.cs` | 全国汇总口径 + 8 条演示样本 + 桥型/构件/工序知识文本 |
| `Assets/Scripts/UI/UiKit.cs` | 运行时圆角面板、按钮、文字与配色工具 |
| `Assets/Scripts/Core/BridgeApp.cs` | 七个模块的全运行逻辑：导航、子页切换、筛选、档案对比、实验室、工坊计时、三维展厅/长廊点击与相机模式切换、日暮色切换 |
| `Assets/Scripts/Core/SceneFactory.cs` | 运行时搭建山水、实验室、工坊、三维数据展厅、三维图鉴长廊五套场景；展厅/长廊含世界空间展签、悬浮数据卡与程序化小模型 |
| `Assets/Scripts/Core/WorkshopChallenge.cs` | 营造工坊步骤判定与反馈 |
| `Assets/Scripts/Core/WaterMotion.cs` | 山水首页水景动画：驱动乌篷船浮沉漂移与 15 条水纹顺流循环移动 |
| `Assets/Scripts/Core/AmbientLife.cs` | 山水首页蝴蝶动画：12 只蝴蝶在桥头花丛与草甸上空按 8 字轨迹巡游并扇动翅膀 |
| `Assets/Resources/Models/GalleryBridges.fbx` | Blender 生成的后三座高精度桥模型（WindRain / StoneArch / FlatBridge，材质名 `M_lq_*` 复用 Langqiao 材质库），生成脚本 `C:\Users\iieao\Desktop\毕设\sculta_bridge\gallery_bridges_gen.py` |
| `Assets/Shaders/BridgeVizWater.shader` | 动态溪水着色器（顺流波纹、流光亮带、波峰泡沫与阳光碎闪），材质为 `Resources/Materials/M_WaterFlow.mat` |
| `Assets/Scripts/Interaction/*.cs` | 构件点击、爆炸拆解、相机轨道旋转与缩放、展项点击高亮（`ExhibitHotspot`）、展签朝向相机与浮动（`Billboard`） |
| `Assets/Models/Langqiao/langqiao.fbx` | Blender 导出的高精度廊桥 FBX 源模型（8 个部件根节点，2446 个原始构件） |
| `Assets/Models/Langqiao/Generated/` | 合并后的 68 个“部件 × 材质”网格资产 |
| `Assets/Resources/Models/SceneProps.fbx` | Blender 程序化生成的 11 件场景道具套件（宫灯、石灯、松树、竹丛、香蒲、乌篷船、匾额、木格栅、柱础、大殿立柱、圆木堆），由 `SceneFactory.SpawnProp` 按名称实例化并按材质名重映射 |
| `Assets/Resources/Models/LandscapeSet.fbx` | Blender 程序化生成的自然地形与植被套装（Terrain / Revetment / Rocks / Path / FarMountains / Meadow / Flowers / Shrubs / Trees / Pines / Willows / Reeds / Lilies），生成脚本 `C:\Users\iieao\Desktop\毕设\sculta_bridge\landscape_gen.py`，可编辑工程 `landscape_set.blend` |
| `Assets/Resources/Models/LangqiaoHighDetail.prefab` | 运行时加载的合并高精度廊桥 Prefab（8 个部件 + 68 个 MeshRenderer/MeshCollider） |
| `Assets/Resources/Materials/Langqiao/` | 66 个 URP/Lit PBR 材质 + 1 个兜底材质，由 `LangqiaoPalette.cs` 自动生成 |
| `Assets/Editor/BridgeProjectSetup.cs` | 编辑器批处理：初始化资产、生成场景、构建 Windows 版本 |
| `Assets/Editor/LangqiaoModelImporter.cs` | 将高精度 FBX 按部件 × 材质合并、生成材质与 Prefab（菜单 `Bridge/Import High Detail Langqiao`） |
| `Assets/Editor/LangqiaoPalette.cs` | 高精度模型的 66 种材质色板与金属度/粗糙度/自发光参数 |
| `Assets/Editor/URPDetailVariantStripper.cs` | 保留 URP/Lit 所需变体（主光阴影、额外点光、软阴影、雾、自发光），避免构建时编译 6 万+ 变体 |
| `Assets/Shaders/BridgeVizLit.shader` | 轻量自定义光照 Shader，用于展台、地面、山体与占位模型 |
| `Assets/Resources/Fonts/` | 思源宋体 / Noto Sans SC 字体与 TMP 动态字体资产 |
| `Assets/Resources/Materials/` | 13 个场景/占位模型材质 + 43 个地形/植被/花木材质 + `Langqiao/` 高精度模型材质 |

## 高精度模型重新导入

若修改了 `sculta_bridge/langqiao.sculta` 或替换了 FBX，按以下顺序更新：

```powershell
# 1. 复制新的 FBX（保持 8 个根节点：foundation/arch_lower/arch_upper/beams/deck/columns/roof/railing）
Copy-Item "C:\Users\iieao\Desktop\毕设\sculta_bridge\langqiao.fbx" "D:\BridgeViz\Assets\Models\Langqiao\langqiao.fbx" -Force

# 2. 在 Unity 批处理中重新生成材质、合并网格与 Prefab
& "D:\iieao\Documents\2022.3.62f3c1\Editor\Unity.exe" -batchmode -quit `
  -projectPath "D:\BridgeViz" `
  -executeMethod BridgeViz.EditorTools.LangqiaoModelImporter.ImportAndBuildPrefab `
  -logFile "D:\BridgeViz\Logs\import_langqiao.log"

# 3. 重新构建 Windows 版
& "D:\iieao\Documents\2022.3.62f3c1\Editor\Unity.exe" -batchmode -quit `
  -projectPath "D:\BridgeViz" `
  -executeMethod BridgeViz.EditorTools.BridgeProjectSetup.BuildWindows `
  -logFile "D:\BridgeViz\Logs\build.log"
```

> 说明：`LangqiaoModelImporter` 会在 `Assets/Models/Langqiao/Generated/` 生成 68 个合并网格，并覆盖 `Assets/Resources/Materials/Langqiao/` 下的 66 个材质与 `LangqiaoHighDetail.prefab`。若暂时不导入模型，`SceneFactory` 会自动回退到原有程序化占位廊桥，程序仍可运行。

## 场景道具套件重新生成

`scene_props_gen.py` 可在 Blender 无界面模式一键重建全部 11 件道具，并导出 FBX 到 `Assets/Resources/Models/SceneProps.fbx`、保存可编辑工程 `scene_props.blend`：

```powershell
& "D:\blender\blender.exe" -b -P "C:\Users\iieao\Desktop\毕设\sculta_bridge\scene_props_gen.py"
```

> 说明：脚本按道具名（`Lantern` / `StoneLantern` / `PineTree` / `BambooClump` / `ReedClump` / `Boat` / `Plaque` / `LatticePanel` / `ColumnBase` / `HallColumn` / `LogPile`）生成独立根对象后再合并为一个多材质网格。Unity 导入后子对象自带 −90° 左右的 X 轴校正，`SceneFactory.SpawnProp` 用外层 holder 承担摆放位置/旋转/缩放，因此切勿覆盖模板子对象的 `localRotation`，否则道具会横躺。

## 自然地形与植被套装重新生成

`landscape_gen.py` 用确定性随机种子在 Blender 中重建两岸地形、驳岸、踏步小径、远山、草甸、野花、灌木、阔叶树、松树、垂柳、芦苇与睡莲，并导出 FBX 到 `Assets/Resources/Models/LandscapeSet.fbx`：

```powershell
& "D:\blender\blender.exe" -b -P "C:\Users\iieao\Desktop\毕设\sculta_bridge\landscape_gen.py"
```

> 说明：FBX 导入 Unity 时 X 轴会左右镜像（脚本内 `u` 为横向，Unity 世界 x = −u）；镜头位于左前方（Unity 世界 x≈−12），因此生成脚本中 **u>0 且 v∈[−17,−2] 的近景区域**不要放大树，否则会挡住首页主视觉。`SceneFactory.SpawnLandscapeSet` 按子对象名与 `M_*` 材质名从 `Resources/Materials` 重映射材质。

## 数据口径与待办

- 全国汇总：2,193 座廊桥、15 个省区；福建 547、湖南 516、浙江 296，其他 12 省区合计 834；修缮工程 177 项、投资 1.9 亿元；基础信息采集与图像收录 2,193、详细测绘 767、精细化测绘 247、全景影像留存 198。
- 8 条单桥档案均为公开资料整理的**演示样本**，正式提交前需逐条核验来源并扩充至 80—120 条。
- 高精度廊桥模型已接入（107,984 三角面、8 个部件、66 种材质）；模型为依据闽浙木拱廊桥典型形制建立的示意重建，并非具体某座桥的测绘复刻，论文与答辩中需如实说明。替换高精度模型时，将新的 `langqiao.fbx` 覆盖到 `Assets/Models/Langqiao/langqiao.fbx`（保持 8 个根节点命名），再执行 `BridgeViz.EditorTools.LangqiaoModelImporter.ImportAndBuildPrefab`。
- 数据地图底图待接入自然资源部标准地图并标注审图号；三维展厅目前采用“柱阵 + 省域数据柱 + 演示样本时间轴墙”的表达，不展示未经授权的行政区划底图。
- 待补充：说明书正文、答辩 PPT 与演示视频、问卷与测试真实数据、线上作品集页面。

## 许可与致谢

字体：思源宋体（SIL OFL）、Noto Sans SC（SIL OFL）。项目中保存的是 **GB2312 常用字子集**（约 11.8 MB，原版四款字体约 63 MB）；若需显示生僻字，请用系统完整字体替换 `Assets/Resources/Fonts/` 下同名 `.otf` 后重新构建。本项目为教学与毕业设计用途。
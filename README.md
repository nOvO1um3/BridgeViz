# 跨越山水的木构记忆 —— 中国廊桥文化遗产数据可视化与信息交互系统

本科毕业设计原型 · Unity 2022.3 LTS（2022.3.62f3c1）· URP · 单场景 `Assets/Scenes/Main.unity`

> 数据可视化 × 信息可视化 × 三维交互：把全国廊桥宏观数据、桥型与营造知识、木拱结构拆解和营造工序放进同一个可探索的 Unity 应用。

## 当前完成度（原型 v0.3）

- **七个模块，每模块 3 个子页面**：总览 / 数据地图 / 廊桥图鉴 / 结构实验室 / 代表档案 / 数据故事 / 营造工坊，右上角子 Tab 切换，顶部导航与“退出”按钮常驻。
- **总览（3 子页）**：总览首页（三维廊桥主视觉 + 三项核心指标）、数据速览（6 个指标卡 + 省域构成分段条 + 指标口径说明）、阅读路径（3 条推荐路线 + 全部模块入口卡）。
- **数据地图（3 子页）**：省域排行（柱阵对比 + 省份快速筛选 + 详情卡）、全国廊桥数据总表（地区、廊桥数量、占比、演示样本数、覆盖率与说明）、口径与地图（数据来源、处理流程与标准地图使用说明）。当前为省域柱阵，尚未接入标准地图底图。
- **廊桥图鉴（3 子页）**：桥型图鉴（四张可点击桥型卡 + 详情面板）、年代演变（唐—近现代时间线 + 样本分布条形图 + 年代解读）、营造流程（五步工序 + 对应构件 + 跳转按钮）。
- **结构实验室（3 子页）**：构件拆解（八个构件：桥台基础、下拱三节苗、上拱五节苗、横梁穿插木、桥面桥板、廊屋立柱、屋顶、栏杆护栏；支持按钮/模型点选、爆炸拆解、复位、自动旋转与构件说明）、受力原理（4 张说明卡 + 观察任务）、操作指南（6 张操作说明卡）。
- **代表档案（3 子页）**：单桥档案（8 条演示样本名录 + 长度/跨度/年代卡 + 说明）、双桥对比（A/B 两桥独立切换、自动避开重复并高亮差异字段）、样本核验（8 条样本核验表 + 核验流程 + 扩充计划）。
- **数据故事（3 子页）**：核心结论（三条结论 + 100% 堆叠条 + 推导）、保护行动（五条进度条 + 三项指标 + 关键转变）、数据口径（来源卡 + 处理四步 + 口径提醒）。
- **营造工坊（3 子页）**：搭建挑战（按真实工序：下拱 → 上拱 → 横梁 → 桥面 → 立柱 → 屋顶；带计时、错误计数、完成反馈与选项面板自动收起）、工序手册（六步手册）、挑战记录（本机保存最佳成绩，可清除）。
- **高精度廊桥模型（v0.3 接入）**：由 Sculta-Pipe 生成的闽浙木拱廊桥模型（三节苗 + 五节苗编木拱、重檐廊屋、1090 根筒瓦垄、灯笼与匾额等，107,984 三角面），经 `LangqiaoModelImporter` 按“部件 × 材质”合并为 **8 个部件根节点 + 68 个材质组**，保留 66 种 PBR 配色，Draw Call 从 2,446 降至 68/座；点击构件、爆炸拆解、复位与营造工坊六步搭建全部作用于新模型。景观模式隐藏展示底座，将桥台嵌入两岸；实验室与工坊保留深色展台。
- **字体与视觉**：思源宋体 + Noto Sans SC，深青绿 / 木色 / 暖金配色；运行时 UI 与 3D 场景均由脚本生成。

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
| `Assets/Scripts/Core/BridgeApp.cs` | 七个模块 × 三个子页面的全部运行逻辑：导航、子页切换、筛选、档案对比、实验室、工坊计时与挑战记录 |
| `Assets/Scripts/Core/SceneFactory.cs` | 运行时搭建山水、实验室、工坊三套三维场景；优先加载高精度 Prefab，缺失时回退到程序化占位模型 |
| `Assets/Scripts/Core/WorkshopChallenge.cs` | 营造工坊步骤判定与反馈 |
| `Assets/Scripts/Interaction/*.cs` | 构件点击、爆炸拆解、相机轨道旋转与缩放 |
| `Assets/Models/Langqiao/langqiao.fbx` | Blender 导出的高精度廊桥 FBX 源模型（8 个部件根节点，2446 个原始构件） |
| `Assets/Models/Langqiao/Generated/` | 合并后的 68 个“部件 × 材质”网格资产 |
| `Assets/Resources/Models/LangqiaoHighDetail.prefab` | 运行时加载的合并高精度廊桥 Prefab（8 个部件 + 68 个 MeshRenderer/MeshCollider） |
| `Assets/Resources/Materials/Langqiao/` | 66 个 URP/Lit PBR 材质 + 1 个兜底材质，由 `LangqiaoPalette.cs` 自动生成 |
| `Assets/Editor/BridgeProjectSetup.cs` | 编辑器批处理：初始化资产、生成场景、构建 Windows 版本 |
| `Assets/Editor/LangqiaoModelImporter.cs` | 将高精度 FBX 按部件 × 材质合并、生成材质与 Prefab（菜单 `Bridge/Import High Detail Langqiao`） |
| `Assets/Editor/LangqiaoPalette.cs` | 高精度模型的 66 种材质色板与金属度/粗糙度/自发光参数 |
| `Assets/Editor/URPDetailVariantStripper.cs` | 保留 URP/Lit 所需变体（主光阴影、额外点光、软阴影、雾、自发光），避免构建时编译 6 万+ 变体 |
| `Assets/Shaders/BridgeVizLit.shader` | 轻量自定义光照 Shader，用于展台、地面、山体与占位模型 |
| `Assets/Resources/Fonts/` | 思源宋体 / Noto Sans SC 字体与 TMP 动态字体资产 |
| `Assets/Resources/Materials/` | 13 个场景/占位模型材质资产 + `Langqiao/` 高精度模型材质 |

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

## 数据口径与待办

- 全国汇总：2,193 座廊桥、15 个省区；福建 547、湖南 516、浙江 296，其他 12 省区合计 834；修缮工程 177 项、投资 1.9 亿元；基础信息采集与图像收录 2,193、详细测绘 767、精细化测绘 247、全景影像留存 198。
- 8 条单桥档案均为公开资料整理的**演示样本**，正式提交前需逐条核验来源并扩充至 80—120 条。
- 高精度廊桥模型已接入（107,984 三角面、8 个部件、66 种材质）；模型为依据闽浙木拱廊桥典型形制建立的示意重建，并非具体某座桥的测绘复刻，论文与答辩中需如实说明。替换高精度模型时，将新的 `langqiao.fbx` 覆盖到 `Assets/Models/Langqiao/langqiao.fbx`（保持 8 个根节点命名），再执行 `BridgeViz.EditorTools.LangqiaoModelImporter.ImportAndBuildPrefab`。
- 数据地图底图待接入自然资源部标准地图并标注审图号。
- 待补充：独立多场景拆分、音效、自动化测试、论文配图与演示视频、线上作品集页面。

## 许可与致谢

字体：思源宋体（SIL OFL）、Noto Sans SC（SIL OFL）。项目中保存的是 **GB2312 常用字子集**（约 11.8 MB，原版四款字体约 63 MB）；若需显示生僻字，请用系统完整字体替换 `Assets/Resources/Fonts/` 下同名 `.otf` 后重新构建。本项目为教学与毕业设计用途。
# 跨越山水的木构记忆 —— 中国廊桥文化遗产数据可视化与信息交互系统

本科毕业设计原型 · Unity 2022.3 LTS（2022.3.62f3c1）· URP · 单场景 `Assets/Scenes/Main.unity`

> 数据可视化 × 信息可视化 × 三维交互：把全国廊桥宏观数据、桥型与营造知识、木拱结构拆解和营造工序放进同一个可探索的 Unity 应用。

## 当前完成度（原型 v0.1）

- **六个模块**：总览 / 数据地图 / 廊桥图鉴 / 结构实验室 / 代表档案 / 数据故事。
- **数据地图**：福建、湖南、浙江三省柱阵对比 + 省域排行 + 省份快速筛选 + 详情卡（当前为省域柱阵，尚未接入标准地图底图）。
- **廊桥图鉴**：四大桥型卡片、唐—近现代年代时间轴、五步营造技艺流程。
- **结构实验室**：八个构件（桥台基础、下拱三节苗、上拱五节苗、横梁穿插木、桥面桥板、廊屋立柱、屋顶、栏杆护栏），支持按钮/模型点选、爆炸拆解、复位、自动旋转与构件说明。
- **代表档案**：8 条演示样本，支持单桥详情与相邻双桥对比。
- **营造工坊**：按真实工序依次搭建（下拱 → 上拱 → 横梁 → 桥面 → 立柱 → 屋顶），带错误提示与完成反馈。
- **数据故事**：三条结论、保护行动进度条、数据口径与局限说明。
- **字体与视觉**：思源宋体 + Noto Sans SC，深青绿 / 木色 / 暖金配色；运行时 UI 与 3D 场景均由脚本生成。

## 运行

1. **直接运行构建**：`Build/Windows/BridgeViz.exe`（Windows x64，约 152 MB；该目录被 `.gitignore` 忽略，需本地构建生成）。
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
| `Assets/Scripts/Core/BridgeApp.cs` | 六个页面与导航、筛选、档案对比、实验室、工坊的全部运行逻辑 |
| `Assets/Scripts/Core/SceneFactory.cs` | 运行时搭建山水、实验室、工坊三套三维场景与 8 个廊桥构件组 |
| `Assets/Scripts/Core/WorkshopChallenge.cs` | 营造工坊步骤判定与反馈 |
| `Assets/Scripts/Interaction/*.cs` | 构件点击、爆炸拆解、相机轨道旋转与缩放 |
| `Assets/Editor/BridgeProjectSetup.cs` | 编辑器批处理：初始化资产、生成场景、构建 Windows 版本 |
| `Assets/Shaders/BridgeVizLit.shader` | 轻量自定义光照 Shader（单变体，避免 URP/Lit 变体裁剪与构建膨胀） |
| `Assets/Resources/Fonts/` | 思源宋体 / Noto Sans SC 字体与 TMP 动态字体资产 |
| `Assets/Resources/Materials/` | 13 个运行时材质资产 |

## 数据口径与待办

- 全国汇总：2,193 座廊桥、15 个省区；福建 547、湖南 516、浙江 296，其他 12 省区合计 834；修缮工程 177 项、投资 1.9 亿元；基础信息采集与图像收录 2,193、详细测绘 767、精细化测绘 247、全景影像留存 198。
- 8 条单桥档案均为公开资料整理的**演示样本**，正式提交前需逐条核验来源并扩充至 80—120 条。
- 三维廊桥目前为程序化低模占位模型，后续替换为 Blender / C4D / 3ds Max 导出的 FBX（需保留 8 个部件节点）。
- 数据地图底图待接入自然资源部标准地图并标注审图号。
- 待补充：独立多场景拆分、音效、自动化测试、论文配图与演示视频、线上作品集页面。

## 许可与致谢

字体：思源宋体（SIL OFL）、Noto Sans SC（SIL OFL）。项目中保存的是 **GB2312 常用字子集**（约 11.8 MB，原版四款字体约 63 MB）；若需显示生僻字，请用系统完整字体替换 `Assets/Resources/Fonts/` 下同名 `.otf` 后重新构建。本项目为教学与毕业设计用途。
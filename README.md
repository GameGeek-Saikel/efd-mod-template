<h1 align="center">《逃离鸭科夫》模组模板</h1>

<p align="center">
  <img src="docs/assets/banner.zh-CN.svg" alt="《逃离鸭科夫》模组模板" width="100%"/>
</p>

<p align="center">
  <strong>简体中文</strong>
  &nbsp;·&nbsp;
  <a href="./README.en-US.md">English</a>
</p>

《逃离鸭科夫》的 Unity 模组骨架。游戏依靠目录、同名 DLL 与 `info.ini` 的对应关系加载模组；本模板把这些名字统一到 `ModId`，并在构建期校验。

## 模板提供

- **单一标识来源**：`ModId` 同时决定程序集名、部署目录名与 `info.ini` 的 `name`。入口命名空间与 `ModId` 不一致时，`VerifyModId` 在编译前报错。
- **依赖解析与依赖提示界面**：处理必选与可选依赖。必选依赖未就绪时，模板停用自身，并显示沿用原版 Mods 页面样式的全屏提示，玩家可在其中启用已安装的依赖或打开缺失依赖的页面。详见[依赖系统与依赖提示界面](docs/zh-CN/dependencies.md)。
- **Harmony 补丁宿主**：只在 `0Harmony` 已加载时应用 patch，并在模组停用时撤销本模组的 patch。
- **CLIFF 本地化**：`zh-CN` 为源语言，附 9 种译文。`loc/**/*.cliff` 只是构建期交换格式，构建时转为 RESX 与卫星程序集；运行期通过生成的强类型资源访问器读取文本，模组中不携带 CliffFormat 程序集。详见 [CLIFF 本地化](docs/zh-CN/localization.md)。
- **构建、部署与校验**：构建时同步 CLIFF 文档、生成 `info.ini` 并部署到游戏 `Mods` 目录；Release 构建默认运行本地化校验。详见[构建、部署与校验](docs/zh-CN/build.md)。

## 环境要求

| 项 | 要求 |
|---|---|
| .NET SDK | `11.0.100` 或更高的 11.0.x，版本由 `global.json` 约束。校验工具的目标框架是 `net11.0`。 |
| 游戏 | 已安装《逃离鸭科夫》。构建读取游戏目录下的托管程序集，Windows 与 Linux 位于 `Duckov_Data/Managed`，macOS 位于 `Duckov.app/Contents/Resources/Data/Managed`。 |
| HarmonyLib | 运行期必选依赖，提供 `0Harmony.dll`（创意工坊 ID `3589088839`）。未安装或未启用时，模板显示依赖提示界面并跳过 patch。 |

## 快速开始

1. **指定游戏根目录。** 任选一种方式：

   - 在项目根目录创建 `local.props`（已被 `.gitignore` 忽略）：

     ```xml
     <Project>
       <PropertyGroup>
         <DuckovPath>E:\Steam\steamapps\common\Escape from Duckov</DuckovPath>
       </PropertyGroup>
     </Project>
     ```

   - 设置环境变量 `DUCKOV_PATH`。
   - 构建时传入 `-p:DuckovPath="<游戏根目录>"`。

   解析优先级与各平台默认路径见[构建、部署与校验](docs/zh-CN/build.md)。

2. **构建并部署。**

   ```powershell
   dotnet build -c Debug
   ```

   构建会先同步 `loc/` 下的 CLIFF 文档并生成 RESX 与卫星程序集，再把模组程序集、9 个语言的 `resources.dll` 卫星程序集、`info.ini` 和 `preview.png` 复制到游戏的 `Mods/EfdModTemplate` 目录。CliffFormat 只在构建期使用，不会复制进模组目录。首次构建还会还原 NuGet 包与 `cliff-format` 工具。

3. **在游戏中启用模组。** 启动游戏，在主菜单打开模组菜单，启用 `EfdModTemplate` 与 `HarmonyLib`。日志中出现带 `[EfdModTemplate]` 前缀的加载信息即表示完成初始化。未安装或未启用 `HarmonyLib` 时，启用本模组后会先看到依赖提示界面。

4. **运行 Release 校验。**

   ```powershell
   dotnet build -c Release
   ```

   Release 构建默认执行本地化校验，全部通过时输出 `Localization verification passed.`。加上 `-p:DeployMod=false` 可以只校验而不写入游戏目录。

准备编写自己的模组时，先按[派生新模组](docs/zh-CN/deriving-a-mod.md)修改标识符，再从[架构总览](docs/zh-CN/architecture.md)了解各模块的职责。

## 文档

| 文档 | 内容 |
|---|---|
| [架构总览](docs/zh-CN/architecture.md) | 模块边界、运行时流程、游戏加载契约与扩展点 |
| [依赖系统与依赖提示界面](docs/zh-CN/dependencies.md) | 依赖声明、状态判定、Steam 元数据与卡片交互 |
| [CLIFF 本地化](docs/zh-CN/localization.md) | 源文声明、clan 注册、语言扩展、RESX 与运行期加载 |
| [构建、部署与校验](docs/zh-CN/build.md) | 路径解析、MSBuild 目标、输出文件、校验工具与排障 |
| [派生新模组](docs/zh-CN/deriving-a-mod.md) | 改名清单、检查步骤与注意事项 |

英文文档见 [docs/en-US/index.md](docs/en-US/index.md)。

## 目录结构

| 路径 | 内容 |
|---|---|
| `EfdModTemplate.csproj` | 构建、部署与校验的 MSBuild 配置 |
| `src/ModBehaviour.cs` | 入口，编排本地化初始化、依赖解析、依赖提示与 patch |
| `src/Dependencies/` | 依赖定义、解析、状态、Steam 元数据与依赖提示界面 |
| `src/Localization/` | CLIFF 声明、RESX 访问器、卫星程序集加载与游戏语言映射 |
| `src/Patching/` | Harmony patch 宿主 |
| `src/ModDependency.cs`、`src/ModLocalization.cs` | 依赖与 clan 的注册入口 |
| `loc/<culture>/<clan>.cliff` | 各语言 CLIFF 源文档，构建时转为 RESX 与卫星程序集 |
| `eng/VerifyLocalization/` | 构建后本地化校验工具 |
| `assets/` | 预览图等模组资产，构建时复制进 `Mods` 目录 |
| `docs/` | 架构文档与横幅资源 |

## 故障排查

| 现象 | 处理 |
|---|---|
| 构建提示找不到游戏托管程序集 | 用 `local.props`、`DUCKOV_PATH` 或 `-p:DuckovPath="<路径>"` 指定正确的游戏根目录。 |
| 修改 `ModId` 后游戏无法加载模组 | 入口类命名空间必须等于新的 `ModId`。按[派生新模组](docs/zh-CN/deriving-a-mod.md)逐项修改。 |
| 启动后出现依赖提示界面 | 在界面中启用已安装的依赖，或安装 HarmonyLib 后重启游戏。见[依赖系统与依赖提示界面](docs/zh-CN/dependencies.md)。 |
| 想确认本地化文件没有遗漏或过期 | 运行 `dotnet build -c Release`，查看校验工具的输出。见[构建、部署与校验](docs/zh-CN/build.md)。 |

## 许可证

- 仓库主体（README、文档，以及 `src/`、`eng/`、`loc/`、`assets/`）：**MIT License**，见 [`LICENSE`](LICENSE)。
- 《逃离鸭科夫》及其托管程序集归其开发团队所有。本仓库既不包含也不分发游戏内容，构建时只引用本地安装。

Copyright (c) 2026 Saikel-Orado-Liu aka GameGeek-Saikel
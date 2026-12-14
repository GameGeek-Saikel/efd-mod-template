# 构建、部署与校验

[English](../en-US/build.md) · 简体中文 · [文档索引](./index.md)

项目用单个 MSBuild 项目把 C# 源码、CLIFF 文档和模组资产打包到游戏的 `Mods` 目录。本页说明路径解析、构建目标、输出文件、`info.ini` 与本地化校验工具。

## 前置条件

- **.NET SDK**：`global.json` 要求 `11.0.100`，并允许前滚到更高的 11.0.x 功能带。校验工具的目标框架是 `net11.0`；低于 11 的 SDK 无法构建它。
- **游戏**：已安装《逃离鸭科夫》。构建从游戏目录读取托管程序集引用，并检查 `TeamSoda.Duckov.Core.dll` 是否存在。
- **网络或本地缓存**：首次还原需要获取 NuGet 包（`Lib.Harmony` 2.4.1、CliffFormat 1.2.0）和 .NET 工具（`cliffformat.cli` 1.2.0）。

## 路径解析

游戏根目录 `DuckovPath` 按以下优先级解析：

1. 命令行属性，例如 `-p:DuckovPath="D:\Games\Escape from Duckov"`。
2. 项目根目录的 `local.props`。项目在求值开始时导入该文件，它已被 `.gitignore` 忽略。
3. 环境变量 `DUCKOV_PATH`。
4. 按操作系统选择的 Steam 默认安装路径。

`local.props` 示例：

```xml
<Project>
  <PropertyGroup>
    <DuckovPath>E:\Steam\steamapps\common\Escape from Duckov</DuckovPath>
  </PropertyGroup>
</Project>
```

`ManagedDir`、`ModsRoot` 和 `ModDir` 由 `DuckovPath` 与操作系统计算：

| 平台 | `DuckovPath` 默认值 | `ManagedDir` | `ModsRoot` |
|---|---|---|---|
| Windows | `C:\Program Files (x86)\Steam\steamapps\common\Escape from Duckov` | `$(DuckovPath)\Duckov_Data\Managed` | `$(DuckovPath)\Duckov_Data\Mods` |
| macOS | `$(HOME)/Library/Application Support/Steam/steamapps/common/Escape from Duckov` | `$(DuckovPath)/Duckov.app/Contents/Resources/Data/Managed` | `$(DuckovPath)/Duckov.app/Contents/Mods` |
| Linux | `$(HOME)/.steam/steam/steamapps/common/Escape from Duckov` | `$(DuckovPath)/Duckov_Data/Managed` | `$(DuckovPath)/Duckov_Data/Mods` |

部署目录 `ModDir` 为 `$(ModsRoot)/$(ModId)`。`VerifyGameInstall` 在解析游戏程序集引用之前检查 `$(ManagedDir)/TeamSoda.Duckov.Core.dll`：文件不存在时构建直接失败，并提示可用的三种路径配置方式。

## 构建命令

```powershell
# 本地迭代：同步 CLIFF、编译、部署，默认跳过本地化校验
dotnet build -c Debug

# 发布前检查：同步 CLIFF、编译、部署，并运行本地化校验
dotnet build -c Release
```

两个配置都会执行 `SyncCliff`，并在 `DeployMod` 启用时复制部署文件。Debug 配置额外复制 PDB，Release 配置不复制 PDB；本地化校验在 Release 下默认开启，在 Debug 下默认关闭。

常用属性：

| 属性 | 默认值 | 作用 |
|---|---|---|
| `-p:DuckovPath="<路径>"` | 平台默认路径 | 指定游戏根目录。 |
| `-p:DeployMod=false` | 启用 | 跳过 `DeployMod`，不向游戏目录写入文件。 |
| `-p:VerifyLocalization=true` 或 `false` | Release：`true`；Debug：关闭 | 覆盖构建后校验开关。 |
| `-p:SkipCliffSync=true` | 关闭 | 跳过 `dotnet tool restore` 与 `cliff-format sync`，但仍会按磁盘上的 `loc/**/*.cliff` 刷新编译项。仅在 `loc/` 已与源码同步时使用。 |
| `-p:ModDisplayName=...`、`-p:ModDescription=...`、`-p:ModTags=...` | 见下表 | 覆盖写入 `info.ini` 的显示信息。 |

只做一次不部署的发布检查：

```powershell
dotnet build -c Release -p:DeployMod=false
```

构建成功后，日志中会出现 `Deployed <ModId> -> <ModDir>`（未禁用部署时）和 `Localization verification passed.`（启用校验并全部通过时）。

## 构建流程

| 阶段 | 目标或配置 | 行为 |
|---|---|---|
| 项目求值 | `EfdModTemplate.csproj` | 导入 `local.props`，计算 `DuckovPath`、`ManagedDir`、`ModsRoot`、`ModDir`，设置 `netstandard2.1`、`x64` 与程序集引用。游戏程序集以 `Private=False` 引用，不复制到输出目录。 |
| 入口校验 | `VerifyModId`（`BeforeTargets="CoreCompile"`） | 读取 `src/ModBehaviour.cs`，要求源码中出现 `namespace $(ModId)`，否则在编译前报错。 |
| 安装校验 | `VerifyGameInstall`（`BeforeTargets="ResolveAssemblyReferences"`） | 检查 `$(ManagedDir)/TeamSoda.Duckov.Core.dll`。 |
| 生成信息 | `GenerateModInfo`（`BeforeTargets="Build"`） | 每次构建重写 `obj/<Configuration>/info.ini`。 |
| 同步本地化 | `SyncCliff`（`BeforeTargets="AssignTargetPaths;CliffI18nAddAdditionalFiles"`，设计时构建除外） | 运行 `dotnet tool restore` 与 `dotnet tool run cliff-format sync "src/Localization" --root "loc" --target-language ...`，然后重新收集 `CliffTranslation` 与 `EmbeddedResource` 项。 |
| 编译 | .NET SDK | 编译为 `EfdModTemplate.dll`，把 `loc/**/*.cliff` 作为嵌入资源编入，并生成 `CliffKeys`。 |
| 部署 | `DeployMod`（`AfterTargets="Build"`，`DeployMod=false` 时跳过） | 复制程序集、`info.ini`、三个 CliffFormat 程序集、预览图与 Debug PDB，并清理旧部署残留。 |
| 校验 | `VerifyLocalization`（`AfterTargets="Build"`，启用时运行） | 执行 `eng/VerifyLocalization` 控制台工具，详见下文。 |

生成与嵌入的 CLIFF 相关属性位于 `EfdModTemplate.csproj`：`CliffI18nAccessorStyle=keys`、`CliffI18nNamespace=$(RootNamespace).Localization`、`CliffI18nClassName=CliffKeys`、`CliffI18nAccessibility=internal`、`CliffI18nDefaultTranslationPath=loc/**/*.cliff`。`CliffFormat.Authoring` 与 `CliffFormat.I18n.Generators` 以 `PrivateAssets=all` 引用；`Lib.Harmony` 只提供编译期引用的 `0Harmony.dll`（`Private=False`）。

## 项目属性与 info.ini

| 属性 | 默认值 | 作用 |
|---|---|---|
| `ModId` | `EfdModTemplate` | 派生 `AssemblyName`、`RootNamespace`、`ModDir` 与 `info.ini` 的 `name`。必须等于 `src/ModBehaviour.cs` 的命名空间。 |
| `ModDisplayName` | `模组模板` | `info.ini` 的 `displayName`。 |
| `ModDescription` | `调试用模组骨架。` | `info.ini` 的 `description`。 |
| `Version` | `0.1.0` | `info.ini` 的 `version`。 |
| `ModTags` | `Utility` | `info.ini` 的 `tags`。 |
| `PreviewImage` | `assets/preview.png` | 文件存在时复制为 `<ModDir>/preview.png`。 |
| `CliffVersion` | `1.2.0` | 主项目引用的 CliffFormat 包版本。与 [`dotnet-tools.json`](../../dotnet-tools.json) 及 [`eng/VerifyLocalization/VerifyLocalization.csproj`](../../eng/VerifyLocalization/VerifyLocalization.csproj) 中的 `1.2.0` 保持一致。 |

`info.ini` 由构建生成到 `obj/<Configuration>/info.ini`，每次构建都会覆盖。修改显示信息时编辑项目属性或替换 `assets/preview.png`，不要手工编辑 `obj/` 下的文件。默认生成的 `info.ini` 为：

```ini
name=EfdModTemplate
displayName=模组模板
description=调试用模组骨架。
version=0.1.0
tags=Utility
```

## 输出文件

部署后的目录结构：

```text
<ModsRoot>/<ModId>/
  <ModId>.dll
  info.ini
  CliffFormat.dll
  CliffFormat.I18n.dll
  CliffFormat.Authoring.dll
  preview.png
  <ModId>.pdb          仅 Debug 构建复制
```

`DeployMod` 还会执行以下清理：

- 删除 `$(ModDir)/*/$(TargetName).resources.dll`，清除旧版 RESX 本地化部署留下的卫星程序集。
- 删除 `$(ModDir)/0Harmony.dll` 与 `$(ModDir)/LICENSE-Harmony.txt`，避免旧部署自带的 Harmony 与 HarmonyLib 模组冲突。
- 在非 Debug 配置中删除 `$(ModDir)/$(TargetName).pdb`。

`0Harmony.dll` 由 HarmonyLib 模组提供，不由本模板部署。`CliffFormat.dll`、`CliffFormat.I18n.dll` 和 `CliffFormat.Authoring.dll` 则必须与模组程序集放在一起：前两个支撑运行期解析与访问器，`CliffFormat.Authoring.dll` 支撑编译进程序集的 CLIFF 声明特性，校验工具也要求三者同时存在于程序集旁边。

## 本地化校验工具

[`eng/VerifyLocalization`](../../eng/VerifyLocalization/) 是一个独立的 `net11.0` 控制台程序，不在主项目的编译项中，也不部署到游戏目录。`VerifyLocalization` 目标用以下参数运行它：

```text
dotnet run --project eng/VerifyLocalization/VerifyLocalization.csproj -c Release -- --assembly <TargetPath> --localization <项目>/loc --source-culture zh-CN
```

也可以在构建后手动运行：

```powershell
dotnet run --project eng/VerifyLocalization/VerifyLocalization.csproj -c Release -- --assembly bin/Release/EfdModTemplate.dll --localization loc --source-culture zh-CN
```

| 参数 | 默认值 | 说明 |
|---|---|---|
| `--assembly` | 必填 | 待校验的模组程序集路径。 |
| `--localization` | `loc` | CLIFF 文档根目录。 |
| `--source-culture` | `zh-CN` | 源语言标签。 |

工具依次执行以下检查：

1. 枚举本地化目录下所有 `.cliff` 文件并解析；没有文件或任一文件解析失败时，校验不通过。
2. 检查每个文件的文件头：`target-language` 等于所在语言目录，`clan` 等于文件名，`source-language` 等于 `--source-culture`。
3. 调用 `Cliff.ValidateTranslationSet` 检查翻译集，`CheckWidth=false`，即不把 `max-width` 作为错误。
4. 加载程序集，并检查三个 CliffFormat 程序集是否与它位于同一目录。
5. 把程序集中的内嵌 `.cliff` 资源与磁盘文件逐一比对；缺失、内容过期或多余的内嵌资源都会报错。
6. 用所有内嵌资源建立运行期目录，然后对每个源语言 clan 的每个键，在每种语言下渲染一次：语言文档缺失、条目缺失或渲染结果为空都会报错；对非源语言，统计渲染结果与源文不同的条目数。工具还会报告运行期目录中的错误级诊断。
7. 按语言统计键数与译文数量（源语言列显示 `-`），全部通过时输出 `Localization verification passed.`。

退出码为 `0` 表示通过，`1` 表示校验失败，`2` 表示参数无效、输入缺失或程序集无法加载。

校验工具和主项目引用的 CliffFormat 版本需要保持一致。升级 CLIFF 工具链时，同时修改 `EfdModTemplate.csproj` 的 `CliffVersion`、`dotnet-tools.json` 的 `cliffformat.cli` 版本和 `eng/VerifyLocalization/VerifyLocalization.csproj` 的 `CliffFormat.I18n` 版本。

## 故障排查

| 现象 | 原因 | 处理 |
|---|---|---|
| `找不到游戏托管程序集：...` | `DuckovPath` 未配置或指到了错误目录 | 用命令行、`local.props` 或 `DUCKOV_PATH` 指定游戏根目录，并确认 `ManagedDir/TeamSoda.Duckov.Core.dll` 存在。 |
| `src/ModBehaviour.cs 的 namespace 必须等于 ModId ...` | 改了 `ModId`，但没有同步入口类的命名空间 | 把 `src/ModBehaviour.cs` 的 `namespace` 改为新的 `ModId`，见[派生新模组](./deriving-a-mod.md)。 |
| 构建在 `SyncCliff` 或工具还原阶段失败 | `cliffformat.cli` 未还原、缺少网络或版本不一致 | 运行 `dotnet tool restore`；检查 `dotnet-tools.json` 与 `CliffVersion`；不要在源码声明变化后使用 `-p:SkipCliffSync=true`。 |
| Release 构建提示 `Missing embedded CLIFF resource`、`Embedded CLIFF resource is stale` 或 `Missing runtime library next to assembly` | `loc/` 未同步或输出目录缺少 CliffFormat 程序集 | 重新运行不带 `SkipCliffSync` 的构建，确认三个 CliffFormat 程序集位于程序集同一目录后再次校验。 |
| 游戏里看不到模组或无法激活 | 目录名、DLL 名、`info.ini` 的 `name` 或入口类全名不一致 | 对照[架构总览](./architecture.md)的游戏加载契约，并查看带 `[EfdModTemplate]` 前缀的日志。 |
| 启用模板后弹出依赖提示界面 | 必选依赖未安装或未启用，最常见的是 HarmonyLib | 在界面中启用已安装的依赖，或按提示打开页面安装后重启游戏，见[依赖系统与依赖提示界面](./dependencies.md)。 |

## 相关文档

- [架构总览](./architecture.md)
- [依赖系统与依赖提示界面](./dependencies.md)
- [CLIFF 本地化](./localization.md)
- [派生新模组](./deriving-a-mod.md)

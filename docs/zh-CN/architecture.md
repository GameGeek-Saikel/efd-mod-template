# 架构总览

[English](../en-US/architecture.md) · 简体中文 · [文档索引](./index.md)

本模板是一个面向《逃离鸭科夫》的 Unity 模组骨架。构建期由 MSBuild 校验模组标识、生成 `info.ini`、同步 CLIFF 文档并生成 RESX 与卫星程序集，再把模组部署到游戏的 `Mods` 目录；运行期由 `ModBehaviour` 串联本地化初始化、依赖解析、依赖提示界面与 Harmony patch。

## 设计约束

- 程序集按 `netstandard2.1` 和 `x64` 编译，以匹配游戏的 64 位 Unity Mono 运行时。
- 游戏按目录名、DLL 文件名、`info.ini` 的 `name` 与入口类全名加载模组。模板把前三个名字统一到 `ModId`，并让入口类命名空间与 `ModId` 一致；编译前会检查这一命名空间。
- `0Harmony.dll` 不随模组分发。它由 HarmonyLib 模组提供，运行期由依赖解析确认是否已加载。
- CliffFormat 只在构建期用于把 CLIFF 转为 RESX 与生成访问器，不随模组部署；运行期本地化只使用主程序集、卫星程序集与 .NET ResourceManager。

## 模块边界

| 模块 | 位置 | 职责 |
|---|---|---|
| 入口 | [`src/ModBehaviour.cs`](../../src/ModBehaviour.cs) | 继承 `Duckov.Modding.ModBehaviour`，负责启动、初始化与停用时的编排。 |
| 依赖注册表 | [`src/ModDependency.cs`](../../src/ModDependency.cs) | 声明依赖清单；`Resolve()` 把解析工作交给 `DependencyResolver`。 |
| 依赖子系统 | [`src/Dependencies/`](../../src/Dependencies/) | 依赖定义、状态判定、Steam 元数据查询、链接打开与依赖提示界面。详见[依赖系统与依赖提示界面](./dependencies.md)。 |
| 本地化注册表 | [`src/ModLocalization.cs`](../../src/ModLocalization.cs) | 登记本模组使用的 CLIFF clan，并把初始化交给 `LocalizationRuntime`。 |
| 本地化子系统 | [`src/Localization/`](../../src/Localization/) | CLIFF 声明、RESX 强类型访问器、语言映射、卫星程序集加载。详见 [CLIFF 本地化](./localization.md)。 |
| 补丁宿主 | [`src/Patching/HarmonyPatchHost.cs`](../../src/Patching/HarmonyPatchHost.cs) | 在 `0Harmony` 已加载时应用或撤销本程序集的全部 Harmony patch。 |
| 本地化文档 | [`loc/`](../../loc/) | 各语言的 `.cliff` 构建期源文档；构建时转为 RESX，源语言编入主程序集，其他语言生成卫星程序集。 |
| 构建后校验 | [`eng/VerifyLocalization/`](../../eng/VerifyLocalization/) | 独立的 .NET 11 控制台工具，不参与模组程序集编译。 |
| 构建流程 | [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) | 路径解析、标识校验、`info.ini` 生成、CLIFF 同步、部署与校验目标。详见[构建、部署与校验](./build.md)。 |

## 运行时流程

1. 游戏在主菜单扫描阶段读取 `Mods/<ModId>` 下的 `info.ini`，并在玩家启用模组时创建入口类型。
2. 激活过程中，游戏调用 `OnAfterSetup`。模板在这里执行 `ModLocalization.Initialize()`，检查已注册 clan 的中性资源、加载当前语言的卫星程序集并订阅语言切换事件，然后写一条带 `[EfdModTemplate]` 前缀的加载日志。必须在使用任何 clan 访问器之前完成这次初始化。
3. Unity 调用 `Start` 时，模板执行 `ModDependency.Resolve()`，检查每个依赖的程序集是否已经加载。
4. 如果有必选依赖未就绪，模板调用 `DependencyWindow.Show(resolution, info)` 显示全屏提示，再调用 `ModManager.Instance?.DeactivateMod(info)` 停用自身并返回。本次会话不会应用 patch。
5. 如果必选依赖全部就绪，模板调用 `HarmonyPatchHost.Apply(resolution)`。宿主确认 `0Harmony` 已加载后，对主程序集执行 `PatchAll`；异常会被捕获并记录，不会继续向外抛出。
6. 模组停用时，游戏调用 `OnBeforeDeactivate`。模板在这里调用 `HarmonyPatchHost.Remove()`，用同一个 Harmony ID 执行 `UnpatchAll`。
7. 游戏切换语言时，`LocalizationManager.OnSetLanguage` 触发 `LocalizationRuntime` 加载新语言的卫星程序集并更新 `CliffResources.Culture`。之后通过 clan 访问器读取的文本立即使用新语言。

依赖提示界面在必选依赖缺失时打开。玩家启用未启用的依赖后，窗口会重新判定必选依赖；全部就绪时，窗口重新启用本模组并提示重启。界面细节与点击行为见[依赖系统与依赖提示界面](./dependencies.md)。

## 游戏加载契约

以下三条规则来自游戏代码。任何一条不满足时，编译可能仍然成功，但模组会在游戏内加载失败。

| 规则 | 游戏侧位置 | 模板中的保障 |
|---|---|---|
| `info.ini` 的 `name` 等于 DLL 文件名 | `ModInfo.dllPath` 返回 `Path.Combine(path, name + ".dll")` | `AssemblyName` 与 `info.ini` 的 `name` 都由 `ModId` 派生。 |
| 入口类全名为 `<name>.ModBehaviour` | `ModManager.ActivateMod` 调用 `GetType(name + ".ModBehaviour")` | [`src/ModBehaviour.cs`](../../src/ModBehaviour.cs) 的命名空间必须等于 `ModId`；`VerifyModId` 在 `CoreCompile` 前检查源码中是否出现 `namespace $(ModId)`。 |
| 部署目录为 `Application.dataPath/Mods/<name>` | `ModManager.DefaultModFolderPath` | `ModDir` 由 `ModsRoot` 与 `ModId` 计算。 |

`VerifyGameInstall` 还会在解析游戏程序集引用之前检查 `$(ManagedDir)/TeamSoda.Duckov.Core.dll`。找不到托管程序集时，构建直接给出可执行的路径配置提示，而不是输出一连串 `CS0246`。

## 扩展点

| 要做的事 | 修改位置 | 参考 |
|---|---|---|
| 声明必选或可选依赖 | [`src/ModDependency.cs`](../../src/ModDependency.cs) 的 `Definitions` | [依赖系统与依赖提示界面](./dependencies.md) |
| 增加提示语或模组内容文本 | [`src/Localization/`](../../src/Localization/) 下的 clan，并在 [`src/ModLocalization.cs`](../../src/ModLocalization.cs) 注册 | [CLIFF 本地化](./localization.md) |
| 添加 Harmony patch | 在主程序集的任意 `.cs` 文件中添加带 `[HarmonyPatch]` 的类 | `HarmonyPatchHost.Apply` 对主程序集调用 `PatchAll`，`Remove` 用同一 Harmony ID 撤销这些 patch。 |
| 更换模组标识符与显示信息 | `EfdModTemplate.csproj`、命名空间、CLIFF 命名空间、校验工具 | [派生新模组](./deriving-a-mod.md) |
| 调整构建、部署或校验流程 | [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) 中的 MSBuild 目标与属性 | [构建、部署与校验](./build.md) |

## 相关文档

- [依赖系统与依赖提示界面](./dependencies.md)
- [CLIFF 本地化](./localization.md)
- [构建、部署与校验](./build.md)
- [派生新模组](./deriving-a-mod.md)
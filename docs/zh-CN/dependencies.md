# 依赖系统与依赖提示界面

[English](../en-US/dependencies.md) · 简体中文 · [文档索引](./index.md)

《逃离鸭科夫》的模组可以依赖其他模组提供的程序集。模板在 [`src/ModDependency.cs`](../../src/ModDependency.cs) 中集中声明依赖，启动时检查这些程序集是否已加载。必选依赖未就绪时，模组停用自身并显示全屏依赖提示界面，让玩家直接启用已安装的依赖，或打开缺失依赖的页面。

## 声明依赖

依赖清单是 `src/ModDependency.cs` 中的 `Definitions` 数组。每一项都是一个 `ModDependencyDefinition`：

```csharp
private static readonly ModDependencyDefinition[] Definitions =
[
    new(HarmonyPatchHost.AssemblyName, "HarmonyLib", 3589088839UL, required: true),
    new("JmcModLib", "JmcModLib", 3613297900UL, required: false),
    new("ExternalMod", "ExternalMod", 0UL, required: false, webUrl: "https://www.nexusmods.com/...")
];
```

模板自带三项示例：必选的 `HarmonyLib`、可选的 `JmcModLib`，以及不在创意工坊、用 `webUrl` 指向 Nexus Mods 的 `ExternalLinkExample`。换成你自己的依赖即可。

| 参数 | 说明 |
|---|---|
| `assemblyName` | 必填，不能为空白。解析器用它在当前 `AppDomain` 的已加载程序集中按简单程序集名查找，例如 `0Harmony`。`HarmonyPatchHost.AssemblyName` 即此值。 |
| `displayName` | 本地模组信息与 Steam 元数据都不可用时显示的名称。为空时回退到 `assemblyName`。 |
| `workshopId` | 提供该依赖的模组的 Steam 创意工坊 published file ID。不在创意工坊时填 `0`。 |
| `required` | 为 `true` 时，依赖未就绪会停用本模组；为 `false` 时只记录警告。 |
| `webUrl` | 可选。没有创意工坊 ID 时点击卡片打开的外部网页，只接受 HTTP 或 HTTPS 绝对地址。链接校验发生在打开时，无效链接只记录警告。 |

解析器在 `ModManager.modInfos` 中查找对应模组时，先比较 `publishedFileId` 与 `workshopId`，再比较模组的 `name` 与 `assemblyName`。本地安装且没有创意工坊 ID 的依赖，其模组的 `name`（`info.ini` 的 `name`）要与 `assemblyName` 相同，解析器才能把它识别为已安装但未启用。

## 状态判定与加载结果

每次解析时，`DependencyResolver` 按以下顺序判定每个依赖：

1. 在当前 `AppDomain` 的已加载程序集中按简单名称精确匹配 `assemblyName`，区分大小写。找到时状态为 `Loaded`。
2. 未找到时，在 `ModManager.modInfos` 中查找对应模组。找到且 `ModManager.IsModActive` 返回 `false` 时，状态为 `Disabled`。
3. 其余情况状态为 `Missing`。这包括完全找不到对应模组，也包括找到了模组、模组已启用，但没有已加载的程序集。

| 状态 | 判定条件 | 界面标签 |
|---|---|---|
| `Loaded` | 匹配的程序集已加载 | 已启用（`Notices.Dependencies.StatusLoaded`） |
| `Disabled` | 程序集未加载，找到对应模组，且该模组未启用 | 未启用（`Notices.Dependencies.StatusDisabled`） |
| `Missing` | 程序集未加载，且未找到模组或模组已启用但程序集不可用 | 未安装（`Notices.Dependencies.StatusMissing`） |

解析结果交给 [`ModBehaviour.Start`](../../src/ModBehaviour.cs) 处理：

- **必选依赖全部为 `Loaded`**：`RequiredSatisfied` 为 `true`，模板继续调用 `HarmonyPatchHost.Apply(resolution)`，由宿主确认 `0Harmony` 已加载后应用 patch。
- **有必选依赖不是 `Loaded`**：解析器记录 `Debug.LogError` 并累加缺失数量，模板显示依赖提示界面、停用自身，并且不应用任何 patch。
- **有可选依赖不是 `Loaded`**：解析器记录 `Debug.LogWarning`，不阻止加载，也不影响 patch 宿主使用其他已加载的依赖。

`DependencyResolution.States` 按声明顺序保存每个依赖的状态，`TryGetAssembly` 按程序集名返回已加载的程序集。

## 依赖提示界面

### 打开与布局

`ModBehaviour.Start` 在必选依赖未就绪时调用 `DependencyWindow.Show(resolution, info)`。窗口同时只保留一个实例，已打开时重复调用会被忽略。

界面完全由 [`DependencyWindow.cs`](../../src/Dependencies/DependencyWindow.cs) 在运行期用 Unity UI 和 TextMeshPro 搭建，不依赖预制体、场景或额外资产：

- 画布采用 `ScreenSpaceOverlay`，排序值为 `30000`，以 1920×1080 为参考分辨率缩放。
- 窗口打开期间会停用场景中的其他 Canvas，并每 0.2 秒扫描一次新出现的 Canvas；关闭时恢复。
- 字体取自场景中的 TextMeshPro 文本，找不到时使用 `TMP_Settings.defaultFontAsset`。场景没有 `EventSystem` 时会创建一个临时实例。
- 必选与可选依赖都有声明时，两块面板左右并排，每块宽 780；没有声明可选依赖时，只显示居中的必选面板，宽 900。
- 每块面板由带强调条的标题、说明文字和独立滚动的列表组成。列表带圆角遮罩，上下描边随内容溢出量淡入或淡出。
- 每张卡片显示预览图、名称、程序集名、描述和状态标签。没有预览图时显示名称首字母占位。

布局、字号与颜色常量集中在 `DependencyWindow.cs` 顶部，升级游戏版本后可按原版 Mods 页面重新校准。

### 名称、描述与预览图

卡片信息按以下顺序补全：

1. 初始化时，从 `ModManager.modInfos` 找到的本地模组信息覆盖 `displayName`、`description` 和 `preview`（仅在值非空时）。
2. 随后对全部非零创意工坊 ID 发起一次 Steam UGC 批量查询。查询成功后，非空的标题和描述覆盖卡片文本；卡片没有预览图时，用 `UnityWebRequestTexture` 下载创意工坊预览图。Steam 未初始化时跳过查询并保留已有信息；查询超过 10 秒或失败时保留已有信息并记录警告。
3. 描述仍为空时显示 `Notices.Dependencies.NoDescription`。`ModManager.OnScan` 触发且出现新的本地预览图时，卡片会刷新。

界面顶部摘要显示未就绪的必选依赖数量（`Notices.Dependencies.Summary`）；数量归零后改为显示 `ReadySummary`。

### 点击卡片

| 卡片状态 | 点击行为 |
|---|---|
| `Disabled` | 调用 `ModManager.Instance.ActivateMod` 启用该依赖，再到 `AppDomain` 中查找它的程序集。成功后把状态改为 `Loaded`，刷新卡片和摘要；必选依赖全部就绪时，再调用 `ActivateMod` 重新启用本模组。如果 `ActivateMod` 返回 `null` 或找不到程序集，记录警告并改为打开依赖页面。 |
| `Missing` | 打开依赖页面。 |
| `Loaded` | 打开依赖页面。 |

打开依赖页面时，`DependencyWindow` 按以下规则选择目标：

1. `workshopId` 非零时，调用 `SteamWorkshopLauncher.Open(workshopId)`。Steam 已初始化时通过覆层打开 `steam://url/CommunityFilePage/<id>`；Steam 未初始化或调用抛出异常时，改用系统默认浏览器打开 `https://steamcommunity.com/sharedfiles/filedetails/?id=<id>`。
2. `workshopId` 为 `0` 且设置了 `webUrl` 时，调用 `SteamWorkshopLauncher.OpenWeb(webUrl)`，通过 `Application.OpenURL` 打开。链接必须是 HTTP 或 HTTPS 绝对地址，否则只记录警告。
3. 两者都不可用时，只记录警告。

点击返回按钮会关闭窗口。此时如果没有未就绪的必选依赖，窗口会先重新启用本模组；如果仍有必选依赖未就绪，本模组保持停用。重新启用的效果是让本模组在模组菜单中恢复为已启用，并在下次启动时正常加载；模板不会在当前会话重新应用自己的 patch，因此窗口提示玩家重启游戏。窗口销毁时会取消订阅 `ModManager.OnScan`、停止协程、恢复被隐藏的 Canvas，并销毁运行期生成的精灵与纹理。

### 修改界面文本

依赖提示界面的标题、摘要、分组标题、状态标签、提示与占位描述都来自 `notices` clan 的 `Notices.Dependencies`，定义在 [`src/Localization/Notices.cs`](../../src/Localization/Notices.cs)。修改文案时编辑这里的 CLIFF 声明，不要改 `DependencyWindow.cs`。日志消息是 C# 硬编码字符串，不参与本地化。

## 注意事项

- `assemblyName` 填程序集的简单名称，不带 `.dll` 后缀。例如 HarmonyLib 模组提供的是 `0Harmony`，不是 `HarmonyLib`。
- 不在创意工坊的本地依赖，如果 `ModInfo.name` 与 `assemblyName` 不同，解析器会把它判为 `Missing`，而不是 `Disabled`。让两者一致，或为它配置创意工坊 ID。
- 缺少创意工坊元数据不影响依赖判定。Steam 不可用时，卡片使用本地模组信息或依赖声明中的名称。

## 相关文档

- [架构总览](./architecture.md)
- [CLIFF 本地化](./localization.md)
- [构建、部署与校验](./build.md)
- [派生新模组](./deriving-a-mod.md)

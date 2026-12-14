# 派生新模组

[English](../en-US/deriving-a-mod.md) · 简体中文 · [文档索引](./index.md)

把模板复制为自己的模组时，先完成本页的改名与清理，再开始添加功能。游戏要求目录名、DLL 文件名、`info.ini` 的 `name` 和入口类全名互相对齐，漏改标识符通常不会在编译期暴露，而会让模组在游戏内加载失败。

下文以新标识符 `MyCoolMod` 为例。

## 必须修改的标识符

| 位置 | 模板中的值 | 修改要求 |
|---|---|---|
| [`EfdModTemplate.csproj`](../../EfdModTemplate.csproj) 的 `ModId` | `EfdModTemplate` | 改为新标识符，例如 `MyCoolMod`。`AssemblyName`、`RootNamespace`、`ModDir` 与 `info.ini` 的 `name` 都由它派生。不要包含空格、路径分隔符或文件系统非法字符，并满足 C# 命名空间标识符规则（字母、数字、下划线，可用点分段）。 |
| [`src/ModBehaviour.cs`](../../src/ModBehaviour.cs) 的 `namespace` | `namespace EfdModTemplate;` | 必须等于新的 `ModId`。游戏按 `<name>.ModBehaviour` 查找入口类。 |
| 其余 `namespace` 与 `using` | `EfdModTemplate`、`EfdModTemplate.Dependencies`、`EfdModTemplate.Localization`、`EfdModTemplate.Patching` | 改成以新根命名空间开头的名称，并同步所有 `using`。涉及 `src/ModDependency.cs`、`src/ModLocalization.cs`、`src/Dependencies/`、`src/Localization/` 与 `src/Patching/`。 |
| [`src/Patching/HarmonyPatchHost.cs`](../../src/Patching/HarmonyPatchHost.cs) 的 `HarmonyId` | `EfdModTemplate.patches` | 改为全局唯一的 Harmony 标识，例如 `MyCoolMod.patches`。它用于应用本模组的 patch，并在停用时只撤销本模组的 patch。 |
| [`src/Localization/Notices.cs`](../../src/Localization/Notices.cs) 的 `[CliffCatalog]` 命名空间 | `efd-mod-template` | 建议改为新模组唯一的 CLIFF namespace，使用小写连字符风格，例如 `my-cool-mod`。必须与下一行的 `CliffNamespace` 完全相同。 |
| [`src/Localization/LocalizationRuntime.cs`](../../src/Localization/LocalizationRuntime.cs) 的 `CliffNamespace` | `efd-mod-template` | 必须等于 `[CliffCatalog]` 的第一个参数。运行期用它查找 clan；两处不一致时构建与校验可能通过，但访问器会退回源文。 |
| `[CliffCatalog]` 的 `Title`、`Info`、`Standard` | 模板的“模组提示”等 | 按新模组改写。这些字段会写入 `.cliff` 文件头，供翻译与维护者阅读。 |
| [`eng/VerifyLocalization/VerifyLocalization.csproj`](../../eng/VerifyLocalization/VerifyLocalization.csproj) 的 `AssemblyName` 与 `RootNamespace` | `EfdModTemplate.VerifyLocalization` | 同步为 `MyCoolMod.VerifyLocalization` 等新名称，避免校验工具仍使用模板标识。 |
| [`eng/VerifyLocalization/Program.cs`](../../eng/VerifyLocalization/Program.cs) 的命名空间与用法串 | `EfdModTemplate.VerifyLocalization` | 命名空间随上表更新；`PrintUsage` 中的用法串改为新工具名。 |

`ModId` 变化后，`CliffFormat.I18n.Generators` 生成的 `CliffKeys` 会跟随 `RootNamespace` 移到 `MyCoolMod.Localization`。C# 源码中的命名空间是字面量，不会自动跟随项目属性，因此仍需手工修改上表列出的文件。

## 改名步骤

1. 按上表修改 `ModId`、入口类与其他源文件的命名空间、`using`、`HarmonyId`、CLIFF namespace 和校验工具标识。
2. 更新模组显示信息：在 `EfdModTemplate.csproj` 中设置 `ModDisplayName`、`ModDescription`、`ModTags`、`Version` 和 `PreviewImage`，并替换 `assets/preview.png`。
3. 把 [`src/ModDependency.cs`](../../src/ModDependency.cs) 中的 `JmcModLib` 与 `ExternalLinkExample` 示例替换为真实依赖。仍需要 Harmony patch 时保留 `HarmonyLib` 声明。声明方法见[依赖系统与依赖提示界面](./dependencies.md)。
4. 按需调整 `src/Localization/Notices.cs` 中的文案。依赖提示界面的通用提示通常可以直接沿用。
5. 运行 Debug 构建，让 `SyncCliff` 调用 `cliff-format sync`，把新的 CLIFF namespace、标题和条目写入 `loc/**/*.cliff`：

   ```powershell
   dotnet build -c Debug
   ```

6. 检查 `git diff`，确认 `loc/**/*.cliff` 的文件头与 `[CliffCatalog]` 一致。`source`、元数据和 `reference` 由工具维护；如果改名导致某些译文被重置，重新填写对应的 `target`。
7. 运行 Release 构建并确认校验通过：

   ```powershell
   dotnet build -c Release
   ```

   构建日志应出现 `Deployed MyCoolMod -> ...` 与 `Localization verification passed.`。
8. 启动游戏，在模组菜单启用新模组，并检查日志中是否出现新模组的加载信息与 patch 应用信息。

## 可选清理

以下项目不影响游戏加载，但改名后建议一并处理：

- **显示与预览**：更新 `assets/preview.png` 与 `ModDisplayName`，它们会显示在游戏的模组菜单与依赖提示界面中。
- **日志前缀**：源码中的日志前缀 `[EfdModTemplate]` 可以改为 `[MyCoolMod]`，便于在日志中筛选本模组的输出。
- **运行期对象名**：`DependencyWindow.cs` 中的 `EfdModTemplate.DependencyWindow`、`EfdModTemplate.EventSystem`、精灵与纹理名可以改为新前缀，便于在 Unity 层级与调试器中识别。这些名称不参与模组匹配。
- **工程文件与解决方案**：可以把 `EfdModTemplate.csproj`、`EfdModTemplate.slnx` 及 `eng/VerifyLocalization/VerifyLocalization.csproj` 重命名为新标识符，并同步 `EfdModTemplate.slnx` 中的项目路径。`.idea/` 与 `*.DotSettings.user` 是本地 IDE 文件，已被版本控制忽略，可按需重命名或删除。
- **README 与 `docs/`**：把模板文档改写为你的模组说明，保留你仍需要的架构说明，并修正文档中的路径与标识符。

## 注意事项

- 旧部署目录 `<ModsRoot>/<旧 ModId>` 不会被自动删除。构建只会清理当前 `ModDir` 内的过期文件。确认不再需要旧目录后，手动删除它。
- 修改 `info.ini` 的 `name` 会重置游戏内该模组的排序与启用状态，因为游戏以 `name` 为键保存这两项信息。
- `VerifyModId` 只检查 `src/ModBehaviour.cs` 中是否出现 `namespace <ModId>`，不能发现其他文件漏改的命名空间。其余命名空间遗漏通常由编译器发现；运行期的 CLIFF namespace 不一致则可能静默退回源文，需要按上表人工核对。
- 改名完成后，用编辑器或 ripgrep 搜索旧标识符，确认只剩模板说明中刻意保留的引用：

  ```powershell
  rg "EfdModTemplate|efd-mod-template" -g "!loc/**" -g "!docs/**" -g "!README*"
  ```

## 相关文档

- [架构总览](./architecture.md)
- [依赖系统与依赖提示界面](./dependencies.md)
- [CLIFF 本地化](./localization.md)
- [构建、部署与校验](./build.md)

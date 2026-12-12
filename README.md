<h1 align="center">《逃离鸭科夫》模组模板</h1>

<p align="center">
  <img src="docs/assets/banner.zh-CN.svg" alt="《逃离鸭科夫》模组模板" width="100%"/>
</p>

<p align="center">
  <strong>简体中文</strong>
  &nbsp;·&nbsp;
  <a href="./README.en-US.md">English</a>
</p>

《逃离鸭科夫》的 Unity 模组骨架。游戏按目录、同名 DLL 和 `info.ini` 三者的对齐关系加载模组，
这个模板把三者收敛成单一的 `ModId`，并在构建期校验。

模板提供：

- `ModBehaviour` 入口，以及带必选与可选依赖解析的 Harmony patch 宿主。
- CLIFF → RESX 的本地化流水线，`zh-CN` 为源语言，另出 9 条译文卫星程序集。
- 构建后自动部署到游戏 `Mods` 目录的 MSBuild 流程。

程序集按 netstandard2.1 / x64 编译，与游戏的 Mono 运行时匹配。

从 [`src/ModBehaviour.cs`](src/ModBehaviour.cs) 开始；本地化源在 [`src/i18n/Notices.cs`](src/i18n/Notices.cs)，
构建期校验在 [`eng/VerifyLocalization/Program.cs`](eng/VerifyLocalization/Program.cs)。

---

## 环境要求

| 项 | 要求 |
|---|---|
| .NET SDK | 11。版本由 `global.json` 钉住；低于 11 的 SDK 编译不了 `eng/` 下的校验工具 |
| 游戏 | 已安装《逃离鸭科夫》。构建时读取 `<游戏根目录>/Duckov_Data/Managed` 下的托管程序集 |
| HarmonyLib | 运行期依赖，提供 `0Harmony.dll`。玩家未安装时，本模板停用自身并给出提示 |

## 快速开始

构建前先指定游戏根目录，任选一种：

- 环境变量 `DUCKOV_PATH`。
- 项目根目录的 `local.props`，不纳入版本控制：

  ```xml
  <Project>
    <PropertyGroup>
      <DuckovPath>E:\Steam\steamapps\common\Escape from Duckov</DuckovPath>
    </PropertyGroup>
  </Project>
  ```

- 命令行：`dotnet build -p:DuckovPath="<游戏根目录>"`。

然后构建：

```powershell
dotnet build -c Debug
```

构建会把程序集、卫星程序集、`info.ini` 和 `preview.png` 复制到
`<游戏根目录>/Duckov_Data/Mods/EfdModTemplate`，并清理残留的旧卫星程序集。
`-p:DeployMod=false` 跳过部署。

Release 构建默认执行本地化校验，`-p:VerifyLocalization=false` 关闭。

## 目录结构

| 路径 | 内容 |
|---|---|
| `src/` | 运行时源码 |
| `src/i18n/Notices.cs` | `notices` clan 的 CLIFF 声明，模组自身提示语的唯一来源 |
| `loc/<culture>/<clan>.cliff` | CLIFF 文档，由 `cliff-format sync` 维护 |
| `eng/VerifyLocalization/` | 构建后校验中性资源与卫星程序集 |
| `assets/` | 模组资产，构建时复制进 `Mods` 目录 |

## 游戏侧的加载规则

下面三条来自游戏代码。任何一条不满足都不会编译报错，只会让模组在游戏内静默失败。

| 规则 | 游戏侧出处 | 本模板的处理 |
|---|---|---|
| `info.ini` 的 `name` 等于 DLL 文件名 | `ModInfo.dllPath` 返回 `Path.Combine(path, name + ".dll")` | `AssemblyName` 与 `name` 同源于 `ModId` |
| 入口类全名为 `<name>.ModBehaviour` | `ModManager.ActivateMod` 调用 `GetType(name + ".ModBehaviour")` | `VerifyModId` 在编译前拦截 |
| 部署目录为 `Application.dataPath/Mods/<name>` | `ModManager.DefaultModFolderPath` | `ModDir` 由 `ModId` 派生 |

`VerifyGameInstall` 在找不到游戏托管程序集时直接报错，替代一串 `CS0246`。

## 派生新模组

按顺序修改，改完构建一次，让 `cliff-format sync` 重写 `loc/`。

1. `EfdModTemplate.csproj` 的 `ModId`。
2. `src/ModBehaviour.cs` 的 `namespace`，必须等于新的 `ModId`。
3. 其余 `namespace EfdModTemplate;`：`src/ModDependency.cs`、`src/ModLocalization.cs`、`src/i18n/Notices.cs`，
   以及 `ModLocalization.cs` 的 `using EfdModTemplate.Localization;`。
4. `src/ModDependency.cs` 的 `HarmonyId`，保持全局唯一。
5. `src/i18n/Notices.cs` 中 `[CliffCatalog]` 的命名空间、`Title` 和 `Info`。
6. `eng/VerifyLocalization` 的 `AssemblyName`、`RootNamespace`，以及 `Program.cs` 的命名空间和用法串。
7. 工程文件、解决方案与 `.idea` 目录重命名。

旧的 `Duckov_Data/Mods/<旧名字>` 不会自动删除。改 `name` 会重置该模组的排序和启用状态，
因为启用列表与优先级都以 `name` 为键。

## 本地化

游戏原文语言是中文，因此 `zh-CN` 是源语言，`en-US` 与其余 8 种语言都是译文。

`src/i18n/Notices.cs` 是 `notices` clan 的唯一来源，键、源文、type、emotion、context、max-width
都写在这里。构建前 `SyncCliff` 目标运行 `cliff-format sync`，把它们写进 `loc/**/*.cliff`；
译者只改 `target`、`status` 和 `reviewer`。

`notices` clan 只放模组自身的加载信息、警告与通知，不放模组内容的字符串。物品名、武器描述这类内容
按主题另建 clan：在 `src/i18n/` 下加一个 `[CliffCatalog]` 声明类，一个 clan 对应 `loc/` 下的一个
`.cliff` 文件，键为 `<namespace>.<clan>.<group>.<id>`。

新增语言时，在 `EfdModTemplate.csproj` 的 `_CliffTargetLanguage` 加标签，同时在
`ModLocalization.Cultures` 加 `SystemLanguage` 映射。构建会为每个 clan 创建 `loc/<tag>/<clan>.cliff`。
源语言不在这份列表里，它的文档是 `loc/<源语言>/<clan>.cliff`。

Unity 的 Mono 不会按名称探测模组目录下的卫星程序集，`ModLocalization` 在切换语言前会按路径显式加载一次。
派生时保留这段逻辑，否则只有中性资源和第一种切换到的语言会生效。

CLIFF 是行式、上下文优先的本地化格式。语法与字段定义见 [cliff-format/cliff](https://github.com/cliff-format/cliff)。

## 许可证

- 仓库主体（README、文档，以及 `src/`、`eng/`、`loc/`、`assets/`）：**MIT License**，见 [`LICENSE`](LICENSE)。
- 游戏《逃离鸭科夫》及其托管程序集归其开发团队所有。本仓库既不包含也不分发游戏内容，构建时只引用本地安装。

Copyright (c) 2026 Saikel-Orado-Liu aka GameGeek-Saikel

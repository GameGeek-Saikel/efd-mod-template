using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EfdModTemplate;

/// <summary>
///     解析模组依赖并在依赖齐全时管理 Harmony patch；支持必选与可选依赖。
/// </summary>
internal static class ModDependency
{
    private const string HarmonyAssembly = "0Harmony";
    private const string HarmonyId = "EfdModTemplate.patches";

    // 必选依赖缺失会停用模组，可选依赖缺失只记录警告。
    private static readonly (string AssemblyName, string DisplayName, bool Required)[] Dependencies =
    [
        (HarmonyAssembly, "HarmonyLib", true)
        // ("JmcModLib", "JmcModLib", false),
    ];

    private static readonly Dictionary<string, Assembly> Resolved = [];

    private static bool _patchesApplied;

    /// <summary>
    ///     解析全部依赖，必选依赖缺失时提示玩家。
    /// </summary>
    /// <returns>依赖齐全时为 true。</returns>
    internal static bool Resolve()
    {
        var missing = new List<string>();

        foreach ((string assemblyName, string displayName, bool required) in Dependencies)
        {
            Assembly assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(candidate => candidate.GetName().Name == assemblyName);

            if (assembly != null)
            {
                Resolved[assemblyName] = assembly;
                continue;
            }

            if (required)
            {
                missing.Add(displayName);
                continue;
            }

            Debug.LogWarning($"[EfdModTemplate] 可选依赖 {displayName} 未加载，相关功能不可用。");
        }

        if (missing.Count == 0)
        {
            return true;
        }

        string names = string.Join("、", missing);
        string list = string.Join("\n", missing.Select(name => $"- {name}"));
        Debug.LogError($"[EfdModTemplate] 缺少必选依赖 {names}，本模组已停用。安装并启用后重新勾选本模组。");
        ShowNotice(ModLocalization.MissingDependency(list));
        return false;
    }

    /// <summary>
    ///     应用本模组的 patch；Harmony 未就绪时不执行。
    /// </summary>
    internal static void ApplyPatches()
    {
        if (_patchesApplied || !Resolved.TryGetValue(HarmonyAssembly, out Assembly harmony))
        {
            return;
        }

        try
        {
            int count = Apply();
            _patchesApplied = true;
            Debug.Log($"[EfdModTemplate] 依赖就绪，已应用 {count} 个 patch（Harmony {harmony.GetName().Version}）");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    /// <summary>
    ///     撤销本模组的 patch。
    /// </summary>
    internal static void RemovePatches()
    {
        if (!_patchesApplied)
        {
            return;
        }

        try
        {
            Remove();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return;
        }

        _patchesApplied = false;
        Debug.Log("[EfdModTemplate] 已撤销全部 patch");
    }

    /// <summary>
    ///     在屏幕中央显示一条提示，3 秒后自动消失。
    /// </summary>
    private static void ShowNotice(string message)
    {
        try
        {
            var root = new GameObject("EfdModTemplate.Notice");
            Object.DontDestroyOnLoad(root);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);

            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(760f, 96f);

            Sprite sprite = FindRoundedSprite();
            Image background = panel.GetComponent<Image>();
            background.sprite = sprite;
            background.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            background.color = new Color(0.04f, 0.05f, 0.07f, 0.96f);
            background.raycastTarget = false;

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(panel.transform, false);

            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = FindFont();
            text.text = message;
            text.color = new Color32(0xFF, 0x6B, 0x7A, 0xFF);
            text.fontSize = 22f;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            text.outlineWidth = 0.15f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            text.raycastTarget = false;

            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(20f, 8f);
            textRect.offsetMax = new Vector2(-20f, -8f);

            // 依赖数量不定，按实际排版高度调整面板，避免文字被裁切。
            text.ForceMeshUpdate();
            panelRect.sizeDelta = new Vector2(760f, Mathf.Max(96f, text.preferredHeight + 32f));

            Object.Destroy(root, 3f);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    // 复用当前界面正在使用的 TMP 字体。
    private static TMP_FontAsset FindFont()
    {
        TextMeshProUGUI sample = Object.FindObjectOfType<TextMeshProUGUI>();
        if (sample != null && sample.font != null)
        {
            return sample.font;
        }

        return TMP_Settings.defaultFontAsset;
    }

    // 复用当前界面使用的九宫格圆角底图。
    private static Sprite FindRoundedSprite()
    {
        foreach (Image image in Object.FindObjectsOfType<Image>())
        {
            if (image.sprite != null && image.type == Image.Type.Sliced)
            {
                return image.sprite;
            }
        }

        return null;
    }

    // 以下方法体引用 Harmony 类型，只有确认 0Harmony 已加载后才会被调用并 JIT。
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Apply()
    {
        var harmony = new Harmony(HarmonyId);
        harmony.PatchAll(typeof(ModDependency).Assembly);
        return harmony.GetPatchedMethods().Count();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Remove()
    {
        new Harmony(HarmonyId).UnpatchAll(HarmonyId);
    }
}

using System;
using System.Globalization;
using Steamworks;
using UnityEngine;

namespace EfdModTemplate.Dependencies;

/// <summary>
///     在 Steam 覆层、系统浏览器或外部模组网页中打开依赖的来源页面。
/// </summary>
internal static class SteamWorkshopLauncher
{
    private const string CommunityFilePageUrl = "steam://url/CommunityFilePage/";
    private const string WebFilePageUrl = "https://steamcommunity.com/sharedfiles/filedetails/?id=";

    /// <summary>
    ///     打开指定创意工坊条目。Steam 不可用时回退到系统浏览器。
    /// </summary>
    /// <param name="publishedFileId">创意工坊的 published file ID；为 0 时直接返回。</param>
    internal static void Open(ulong publishedFileId)
    {
        if (publishedFileId == 0)
        {
            return;
        }

        string id = publishedFileId.ToString(CultureInfo.InvariantCulture);
        try
        {
            if (SteamManager.Initialized)
            {
                SteamFriends.ActivateGameOverlayToWebPage(CommunityFilePageUrl + id);
                return;
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }

        Debug.LogWarning($"[EfdModTemplate] Steam 不可用，改用浏览器打开创意工坊页面 {id}。");
        Application.OpenURL(WebFilePageUrl + id);
    }

    /// <summary>
    ///     使用系统默认浏览器打开外部模组网页。
    /// </summary>
    /// <param name="url">模组网页链接，必须是 HTTP 或 HTTPS 绝对地址。</param>
    internal static void OpenWeb(string url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            !Uri.TryCreate(url, UriKind.Absolute, out Uri uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            Debug.LogWarning($"[EfdModTemplate] 依赖网页链接无效：{url}");
            return;
        }

        Application.OpenURL(uri.AbsoluteUri);
    }
}

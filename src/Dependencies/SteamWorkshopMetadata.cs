using System;
using System.Collections;
using Steamworks;
using UnityEngine;

namespace EfdModTemplate.Dependencies;

/// <summary>
///     从 Steam 创意工坊查询到的条目信息。
/// </summary>
internal readonly struct WorkshopMetadata
{
    internal WorkshopMetadata(string title, string description, string previewUrl)
    {
        Title = title;
        Description = description;
        PreviewUrl = previewUrl;
    }

    /// <summary>
    ///     创意工坊条目的标题。
    /// </summary>
    internal string Title { get; }

    /// <summary>
    ///     创意工坊条目的描述。
    /// </summary>
    internal string Description { get; }

    /// <summary>
    ///     创意工坊条目预览图的地址。
    /// </summary>
    internal string PreviewUrl { get; }
}

/// <summary>
///     批量查询创意工坊条目的标题、描述和预览图地址。
/// </summary>
internal static class SteamWorkshopMetadata
{
    private const uint PreviewUrlBufferSize = 2048;
    private const float QueryTimeoutSeconds = 10f;

    /// <summary>
    ///     发起查询并逐项回调。Steam 未初始化时直接结束；查询失败或超时记录日志后结束。
    /// </summary>
    /// <param name="publishedFileIds">要查询的创意工坊 ID。</param>
    /// <param name="onItem">每查询到一个条目时调用。</param>
    /// <param name="onComplete">查询结束或提前失败时调用，可为 <see langword="null" />。</param>
    internal static IEnumerator Query(
        ulong[] publishedFileIds,
        Action<ulong, WorkshopMetadata> onItem,
        Action onComplete)
    {
        if (publishedFileIds.Length == 0 || !SteamManager.Initialized)
        {
            onComplete?.Invoke();
            yield break;
        }

        var fileIds = new PublishedFileId_t[publishedFileIds.Length];
        for (int index = 0; index < publishedFileIds.Length; index++)
        {
            fileIds[index] = (PublishedFileId_t)publishedFileIds[index];
        }

        UGCQueryHandle_t handle = SteamUGC.CreateQueryUGCDetailsRequest(fileIds, (uint)fileIds.Length);
        if (handle == UGCQueryHandle_t.Invalid)
        {
            Debug.LogWarning("[EfdModTemplate] 无法创建 Steam 创意工坊查询请求。");
            onComplete?.Invoke();
            yield break;
        }

        SteamUGCQueryCompleted_t completed = default;
        bool finished = false;
        bool ioFailure = false;
        using (var callResult = CallResult<SteamUGCQueryCompleted_t>.Create((result, failure) =>
               {
                   completed = result;
                   ioFailure = failure;
                   finished = true;
               }))
        {
            callResult.Set(SteamUGC.SendQueryUGCRequest(handle));
            float deadline = Time.realtimeSinceStartup + QueryTimeoutSeconds;
            while (!finished && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (!finished)
            {
                Debug.LogWarning("[EfdModTemplate] Steam 创意工坊查询超时。");
                SteamUGC.ReleaseQueryUGCRequest(handle);
                onComplete?.Invoke();
                yield break;
            }
        }

        if (ioFailure || completed.m_eResult != EResult.k_EResultOK)
        {
            Debug.LogWarning($"[EfdModTemplate] Steam 创意工坊查询失败：{completed.m_eResult}。");
            SteamUGC.ReleaseQueryUGCRequest(handle);
            onComplete?.Invoke();
            yield break;
        }

        uint count = Math.Min(completed.m_unNumResultsReturned, (uint)fileIds.Length);
        for (uint index = 0; index < count; index++)
        {
            if (!SteamUGC.GetQueryUGCResult(handle, index, out SteamUGCDetails_t details))
            {
                continue;
            }

            SteamUGC.GetQueryUGCPreviewURL(handle, index, out string previewUrl, PreviewUrlBufferSize);
            onItem?.Invoke(
                details.m_nPublishedFileId.m_PublishedFileId,
                new WorkshopMetadata(details.m_rgchTitle, details.m_rgchDescription, previewUrl));
        }

        SteamUGC.ReleaseQueryUGCRequest(handle);
        onComplete?.Invoke();
    }
}

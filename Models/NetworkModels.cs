using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 版本信息 - 用于网络模式下的版本检测
    /// </summary>
    public class VersionInfo
    {
        /// <summary>版本号</summary>
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;
        /// <summary>最后更新时间</summary>
        [JsonPropertyName("last_updated")]
        public DateTime? LastUpdated { get; set; }
        /// <summary>服务器 IP 地址</summary>
        [JsonPropertyName("server_ip")]
        public string ServerIp { get; set; } = string.Empty;
        /// <summary>共享文件夹名称</summary>
        [JsonPropertyName("share_name")]
        public string ShareName { get; set; } = string.Empty;
        /// <summary>软件库路径</summary>
        [JsonPropertyName("library_path")]
        public string LibraryPath { get; set; } = string.Empty;
    }

    /// <summary>
    /// 更新信息 - 从 Gitee 获取的应用更新信息
    /// </summary>
    public class UpdateInfo
    {
        /// <summary>版本号</summary>
        [JsonPropertyName("version")]
        public string Version { get; set; } = "";
        /// <summary>更新说明</summary>
        [JsonPropertyName("release_notes")]
        public string ReleaseNotes { get; set; } = "";
        /// <summary>下载地址</summary>
        [JsonPropertyName("download_url")]
        public string DownloadUrl { get; set; } = "";
        /// <summary>发布日期</summary>
        [JsonPropertyName("release_date")]
        public DateTime? ReleaseDate { get; set; }
        /// <summary>发布名称</summary>
        [JsonPropertyName("release_name")]
        public string ReleaseName { get; set; } = "";
        /// <summary>SHA256 校验和（用于验证文件完整性）</summary>
        [JsonPropertyName("sha256")]
        public string? Sha256 { get; set; }
    }

    /// <summary>
    /// 下载进度事件参数 - 用于报告下载进度
    /// </summary>
    public class DownloadProgressEventArgs : EventArgs
    {
        /// <summary>已接收的字节数</summary>
        public long BytesReceived { get; set; }
        /// <summary>总字节数</summary>
        public long TotalBytes { get; set; }
        /// <summary>进度百分比（0-100）</summary>
        public double ProgressPercentage { get; set; }
    }

    /// <summary>
    /// Gitee 发布响应 - Gitee API 返回的发布数据（内部使用）
    /// </summary>
    internal class GiteeRelease
    {
        /// <summary>标签名称（版本号）</summary>
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }

        /// <summary>发布名称</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>发布说明（正文）</summary>
        [JsonPropertyName("body")]
        public string? Body { get; set; }

        /// <summary>发布页面 HTML 地址</summary>
        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        /// <summary>发布时间</summary>
        [JsonPropertyName("published_at")]
        public DateTime? PublishedAt { get; set; }

        /// <summary>资源文件列表</summary>
        [JsonPropertyName("assets")]
        public List<GiteeAsset>? Assets { get; set; }
    }

    /// <summary>
    /// Gitee 资源文件 - 发布附带的文件（内部使用）
    /// </summary>
    internal class GiteeAsset
    {
        /// <summary>文件名</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>浏览器下载地址</summary>
        [JsonPropertyName("browser_download_url")]
        public string? BrowserDownloadUrl { get; set; }

        /// <summary>文件大小（字节）</summary>
        [JsonPropertyName("size")]
        public long Size { get; set; }
    }
}

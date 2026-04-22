using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    public class VersionInfo
    {
        public string Version { get; set; } = string.Empty;
        public DateTime? LastUpdated { get; set; }
        public string ServerIp { get; set; } = string.Empty;
        public string ShareName { get; set; } = string.Empty;
        public string LibraryPath { get; set; } = string.Empty;
    }

    public class UpdateInfo
    {
        public string Version { get; set; } = "";
        public string ReleaseNotes { get; set; } = "";
        public string DownloadUrl { get; set; } = "";
        public DateTime? ReleaseDate { get; set; }
        public string ReleaseName { get; set; } = "";
    }

    public class DownloadProgressEventArgs : EventArgs
    {
        public long BytesReceived { get; set; }
        public long TotalBytes { get; set; }
        public double ProgressPercentage { get; set; }
    }

    internal class GiteeRelease
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("published_at")]
        public DateTime? PublishedAt { get; set; }

        [JsonPropertyName("assets")]
        public List<GiteeAsset>? Assets { get; set; }
    }

    internal class GiteeAsset
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("browser_download_url")]
        public string? BrowserDownloadUrl { get; set; }

        [JsonPropertyName("size")]
        public long Size { get; set; }
    }
}

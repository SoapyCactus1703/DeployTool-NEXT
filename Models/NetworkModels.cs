using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using YamlDotNet.Serialization;

namespace SmartDeployTool.Models
{
    public class VersionInfo
    {
        [YamlMember(Alias = "version")]
        public string Version { get; set; } = string.Empty;

        [YamlMember(Alias = "last_updated")]
        public DateTime? LastUpdated { get; set; }

        [YamlMember(Alias = "server_ip")]
        public string ServerIp { get; set; } = string.Empty;

        [YamlMember(Alias = "share_name")]
        public string ShareName { get; set; } = string.Empty;

        [YamlMember(Alias = "library_path")]
        public string LibraryPath { get; set; } = string.Empty;
    }

    public class UpdateInfo
    {
        [YamlMember(Alias = "version")]
        public string Version { get; set; } = "";

        [YamlMember(Alias = "release_notes")]
        public string ReleaseNotes { get; set; } = "";

        [YamlMember(Alias = "download_url")]
        public string DownloadUrl { get; set; } = "";

        [YamlMember(Alias = "release_date")]
        public DateTime? ReleaseDate { get; set; }

        [YamlMember(Alias = "release_name")]
        public string ReleaseName { get; set; } = "";

        [YamlMember(Alias = "sha256")]
        public string? Sha256 { get; set; }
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

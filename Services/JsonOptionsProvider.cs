using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace SmartDeployTool.Services
{
    public static class JsonOptionsProvider
    {
        public static readonly JsonSerializerOptions SnakeCase = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        public static readonly JsonSerializerOptions Relaxed = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public static string ReadJsonFile(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            var content = reader.ReadToEnd();
            if (content.Length > 0 && content[0] == '\uFEFF')
            {
                content = content.Substring(1);
            }
            return content;
        }

        public static T? LoadJsonFile<T>(string path, JsonSerializerOptions? options = null)
        {
            if (!File.Exists(path)) return default;

            try
            {
                var json = ReadJsonFile(path);
                return JsonSerializer.Deserialize<T>(json, options ?? Relaxed);
            }
            catch (JsonException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[JsonOptions] 反序列化失败 {path}: {ex.Message}");
                return default;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[JsonOptions] 读取文件失败 {path}: {ex.Message}");
                return default;
            }
        }
    }
}

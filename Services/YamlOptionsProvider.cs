using System;
using System.IO;
using System.Text;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace SmartDeployTool.Services
{
    public static class YamlOptionsProvider
    {
        public static readonly IDeserializer Deserializer = new DeserializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        public static readonly ISerializer Serializer = new SerializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitDefaults)
            .Build();

        public static string ReadYamlFile(string path)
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

        public static T? LoadYamlFile<T>(string path)
        {
            if (!File.Exists(path)) return default;

            try
            {
                var yaml = ReadYamlFile(path);
                return Deserializer.Deserialize<T>(yaml);
            }
            catch (YamlDotNet.Core.YamlException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[YamlOptions] 反序列化失败 {path}: {ex.Message}");
                return default;
            }
            catch (IOException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[YamlOptions] 读取文件失败 {path}: {ex.Message}");
                return default;
            }
        }

        public static string Serialize<T>(T obj) => Serializer.Serialize(obj);
    }
}

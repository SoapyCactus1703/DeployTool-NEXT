using System.Text.Json.Serialization;

namespace SmartDeployTool.Models
{
    public class AppConfiguration
    {
        public NetworkConfig Network { get; set; } = new();
        public WpsActivationConfig WpsActivation { get; set; } = new();
        public UpdateConfig? Update { get; set; }
    }

    public class NetworkConfig
    {
        public string ServerIp { get; set; } = "172.16.10.85";
        public string ShareName { get; set; } = "G";
        public string LocalCachePath { get; set; } = "D:\\SmartDeployCache";
    }

    public class WpsActivationConfig
    {
        public string ActivationKey { get; set; } = string.Empty;
    }

    public class UpdateConfig
    {
        [JsonPropertyName("gitee_repo")]
        public string GiteeRepo { get; set; } = "soapycactus1703SoapyCactus1703/DeployTool";
    }
}

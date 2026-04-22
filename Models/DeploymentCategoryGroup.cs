using System.Collections.ObjectModel;

namespace SmartDeployTool.Models
{
    public class DeploymentCategoryGroup
    {
        public string Name { get; set; } = string.Empty;
        public ObservableCollection<DeploymentPlanInfo> Plans { get; set; } = new();
    }
}

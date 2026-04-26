using System.Collections.ObjectModel;
using System.Linq;
using SmartDeployTool.Models;

namespace SmartDeployTool.ViewModels
{
    public class DeploymentDetailViewModel : ViewModelBase
    {
        public string PlanName { get; }
        public string Summary { get; }
        public ObservableCollection<SoftwareDisplayItem> SoftwareItems { get; }

        public DeploymentDetailViewModel(string planName, List<SoftwareDisplayItem> items)
        {
            PlanName = planName;
            SoftwareItems = new ObservableCollection<SoftwareDisplayItem>(items);
            Summary = $"共 {items.Count} 个软件";
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using SmartDeployTool.Constants;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public interface IDeploymentPlanBuilder
    {
        DeploymentPlan BuildFromSingleItem(SingleItemConfig item, List<SelectableOption> selectedOptions);
        DeploymentPlan BuildFromCustomDeployment(
            CustomDeploymentConfig config,
            List<SelectableSoftware> selectedCommonSoftware,
            List<SelectableSoftware> selectedMsApps,
            List<SelectableSoftware> selectedScripts,
            IntelDriverSupport driverSupport,
            bool installDriver,
            Dictionary<string, int> comboBoxSelections,
            bool migrateUsers = false);
    }

    public class DeploymentPlanBuilder : IDeploymentPlanBuilder
    {
        public DeploymentPlan BuildFromSingleItem(SingleItemConfig item, List<SelectableOption> selectedOptions)
        {
            var plan = new DeploymentPlan
            {
                Name = item.Name,
                Description = item.Description,
                Version = AppConstants.Defaults.Version,
                Category = AppConstants.Defaults.SingleItemCategory,
                Type = "",
                Software = new List<SoftwareItem>()
            };

            if (item.Optional != null && selectedOptions.Count > 0)
            {
                int order = 1;
                var selectedWithFile = selectedOptions.Where(o => o.IsSelected && !string.IsNullOrEmpty(o.File)).ToList();

                if (selectedWithFile.Count > 0)
                {
                    foreach (var opt in selectedWithFile)
                    {
                        plan.Software.Add(new SoftwareItem
                        {
                            Category = opt.Category,
                            File = opt.File,
                            Name = opt.Name,
                            Order = order++
                        });
                    }
                }
            }
            else if (!string.IsNullOrEmpty(item.File))
            {
                plan.Software = new List<SoftwareItem>
                {
                    new SoftwareItem
                    {
                        Category = item.Category,
                        File = item.File,
                        Name = item.Name,
                        Order = 1
                    }
                };
            }

            return plan;
        }

        public DeploymentPlan BuildFromCustomDeployment(
            CustomDeploymentConfig config,
            List<SelectableSoftware> selectedCommonSoftware,
            List<SelectableSoftware> selectedMsApps,
            List<SelectableSoftware> selectedScripts,
            IntelDriverSupport driverSupport,
            bool installDriver,
            Dictionary<string, int> comboBoxSelections,
            bool migrateUsers = false)
        {
            var plan = new DeploymentPlan
            {
                Name = AppConstants.CustomDeployment.DisplayName,
                Description = AppConstants.CustomDeployment.Description,
                Version = AppConstants.Defaults.Version,
                Type = AppConstants.CustomDeployment.Category,
                Software = new List<SoftwareItem>(),
                MsApps = new MsAppsConfig { Enabled = false, Apps = new List<MsAppItem>() }
            };

            if (migrateUsers)
            {
                plan.MigrateUsers = new MigrateUsersConfig
                {
                    Enabled = true,
                    Prompt = AppConstants.CustomDeployment.MigratePrompt,
                    Order = 0
                };
            }

            var allItems = new List<(SoftwareItem Item, int OriginalOrder)>();

            foreach (var app in selectedMsApps)
            {
                plan.MsApps.Enabled = true;
                plan.MsApps.Apps.Add(new MsAppItem
                {
                    Name = app.Name,
                    Directory = app.File,
                    Order = app.Order
                });
            }

            foreach (var sw in selectedCommonSoftware)
            {
                allItems.Add((new SoftwareItem
                {
                    Name = sw.Name,
                    Category = sw.Category,
                    File = sw.File,
                    Order = sw.Order
                }, sw.Order));
            }

            CollectOptionalComponent(allItems, config.OptionalComponents?.Browser?.Options, comboBoxSelections.GetValueOrDefault(AppConstants.ComponentKeys.Browser, -1));
            CollectOptionalComponent(allItems, config.OptionalComponents?.Wps?.Options, comboBoxSelections.GetValueOrDefault(AppConstants.ComponentKeys.Wps, -1));
            CollectOptionalComponent(allItems, config.OptionalComponents?.InputMethod?.Options, comboBoxSelections.GetValueOrDefault(AppConstants.ComponentKeys.InputMethod, -1));
            CollectOptionalComponent(allItems, config.OptionalComponents?.Security?.Options, comboBoxSelections.GetValueOrDefault(AppConstants.ComponentKeys.Security, -1));
            CollectOptionalComponent(allItems, config.OptionalComponents?.Activation?.Options, comboBoxSelections.GetValueOrDefault(AppConstants.ComponentKeys.Activation, -1));

            if (installDriver && driverSupport.CanInstall)
            {
                var file = driverSupport.RecommendedDriver == AppConstants.Drivers.Intel6to12GenKey
                    ? AppConstants.Drivers.Intel6to12Gen
                    : AppConstants.Drivers.Intel3to5Gen;
                allItems.Add((new SoftwareItem
                {
                    Name = AppConstants.Drivers.IntelDriverName,
                    Category = AppConstants.Defaults.DriverCategory,
                    File = file,
                }, AppConstants.CustomDeployment.DriverOrder));
            }

            foreach (var script in selectedScripts)
            {
                allItems.Add((new SoftwareItem
                {
                    Name = script.Name,
                    Category = script.Category,
                    File = script.File,
                }, script.Order));
            }

            int order = 1;
            foreach (var item in allItems.OrderBy(x => x.OriginalOrder))
            {
                item.Item.Order = order++;
                plan.Software.Add(item.Item);
            }

            return plan;
        }

        private static void CollectOptionalComponent(List<(SoftwareItem Item, int OriginalOrder)> items, List<OptionalComponentOption>? options, int selectedIndex)
        {
            if (options == null || selectedIndex < 0 || selectedIndex >= options.Count)
                return;

            var option = options[selectedIndex];
            if (string.IsNullOrEmpty(option.File))
                return;

            items.Add((new SoftwareItem
            {
                Name = option.Name,
                Category = option.Category ?? AppConstants.Defaults.DefaultSoftwareCategory,
                File = option.File,
            }, option.Order));
        }
    }
}

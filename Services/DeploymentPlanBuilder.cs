using System.Collections.Generic;
using System.Linq;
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
                Version = "1.0",
                Category = "单项功能",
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
                Name = "自定义部署",
                Description = "用户自定义选择的软件部署",
                Version = "1.0",
                Type = "自定义",
                Software = new List<SoftwareItem>(),
                MsApps = new MsAppsConfig { Enabled = false, Apps = new List<MsAppItem>() }
            };

            if (migrateUsers)
            {
                plan.MigrateUsers = new MigrateUsersConfig
                {
                    Enabled = true,
                    Prompt = "迁移用户文件夹至D盘",
                    Order = 0
                };
            }

            int order = 1;

            foreach (var app in selectedMsApps.OrderBy(s => s.Order))
            {
                plan.MsApps.Enabled = true;
                plan.MsApps.Apps.Add(new MsAppItem
                {
                    Name = app.Name,
                    Directory = app.File,
                    Order = order++
                });
            }

            foreach (var sw in selectedCommonSoftware.OrderBy(s => s.Order))
            {
                plan.Software.Add(new SoftwareItem
                {
                    Name = sw.Name,
                    Category = sw.Category,
                    File = sw.File,
                    Order = order++
                });
            }

            AddOptionalComponentToPlan(plan, ref order, config.OptionalComponents?.Browser?.Options, comboBoxSelections.GetValueOrDefault("browser", -1));
            AddOptionalComponentToPlan(plan, ref order, config.OptionalComponents?.Wps?.Options, comboBoxSelections.GetValueOrDefault("wps", -1));
            AddOptionalComponentToPlan(plan, ref order, config.OptionalComponents?.InputMethod?.Options, comboBoxSelections.GetValueOrDefault("input_method", -1));
            AddOptionalComponentToPlan(plan, ref order, config.OptionalComponents?.Security?.Options, comboBoxSelections.GetValueOrDefault("security", -1));
            AddOptionalComponentToPlan(plan, ref order, config.OptionalComponents?.Activation?.Options, comboBoxSelections.GetValueOrDefault("activation", -1));

            if (installDriver && driverSupport.CanInstall)
            {
                var file = driverSupport.RecommendedDriver == "6-12"
                    ? "Intel_Graphics_6-12gen"
                    : "Intel_Graphics_3-5gen";
                plan.Software.Add(new SoftwareItem
                {
                    Name = "Intel显卡驱动",
                    Category = "Drivers",
                    File = file,
                    Order = order++
                });
            }

            foreach (var script in selectedScripts.OrderBy(s => s.Order))
            {
                plan.Software.Add(new SoftwareItem
                {
                    Name = script.Name,
                    Category = script.Category,
                    File = script.File,
                    Order = order++
                });
            }

            return plan;
        }

        private static void AddOptionalComponentToPlan(DeploymentPlan plan, ref int order, List<OptionalComponentOption>? options, int selectedIndex)
        {
            if (options == null || selectedIndex < 0 || selectedIndex >= options.Count)
                return;

            var option = options[selectedIndex];
            if (string.IsNullOrEmpty(option.File))
                return;

            plan.Software.Add(new SoftwareItem
            {
                Name = option.Name,
                Category = option.Category ?? "Apk",
                File = option.File,
                Order = order++
            });
        }
    }
}

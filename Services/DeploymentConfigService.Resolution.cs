using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public partial class DeploymentConfigService
    {
        private void ResolvePlanRefs(DeploymentPlan plan)
        {
            if (plan.MsApps?.Apps != null)
            {
                foreach (var app in plan.MsApps.Apps)
                {
                    if (!string.IsNullOrEmpty(app.Ref) && _registry.TryGetValue(app.Ref, out var regItem))
                    {
                        app.Name = regItem.Name;
                        app.Directory = regItem.Directory ?? app.Directory;
                    }
                }
            }

            if (plan.Software != null)
            {
                foreach (var sw in plan.Software)
                {
                    if (!string.IsNullOrEmpty(sw.Ref) && _registry.TryGetValue(sw.Ref, out var regItem))
                    {
                        sw.Name = regItem.Name;
                        sw.Category = regItem.Category;
                        sw.File = regItem.File;
                    }
                }
            }

            if (plan.Optional != null)
            {
                ResolveOptionalItemRefs(plan.Optional.Browser);
                ResolveOptionalItemRefs(plan.Optional.Wps);
                ResolveOptionalItemRefs(plan.Optional.InputMethod);
                ResolveOptionalItemRefs(plan.Optional.Driver);
            }

            if (plan.FinalSteps != null)
            {
                ResolveStepItemRefs(plan.FinalSteps.Activation);
                ResolveStepItemRefs(plan.FinalSteps.Dotnet);
                ResolveStepItemRefs(plan.FinalSteps.ContextMenuOptimize);
                ResolveStepItemRefs(plan.FinalSteps.TimeSync);
                ResolveStepItemRefs(plan.FinalSteps.Security);
            }
        }

        private void ResolveOptionalItemRefs(OptionalItem? item)
        {
            if (item?.Options == null) return;
            foreach (var opt in item.Options)
            {
                ResolveOptionalOptionRef(opt);
            }
        }

        private void ResolveOptionalOptionRef(OptionalOption opt)
        {
            if (string.IsNullOrEmpty(opt.Ref)) return;
            if (_registry.TryGetValue(opt.Ref, out var regItem))
            {
                opt.Name = regItem.Name;
                opt.Category = regItem.Category;
                opt.File = regItem.File;
                opt.RequiresActivation = regItem.RequiresActivation;
            }
        }

        private void ResolveStepItemRefs(StepItem? step)
        {
            if (step == null) return;

            if (!string.IsNullOrEmpty(step.Ref) && _registry.TryGetValue(step.Ref, out var regItem))
            {
                step.Name = regItem.Name;
                step.Category = regItem.Category;
                step.File = regItem.File;
            }

            if (step.Options != null)
            {
                foreach (var opt in step.Options)
                {
                    ResolveOptionalOptionRef(opt);
                }
            }
        }

        private void ResolveCustomDeployRefs(CustomDeploymentConfig config)
        {
            ResolvePlanItemRefs(config.CommonSoftware);
            ResolvePlanItemRefs(config.MsApps);
            ResolvePlanItemRefs(config.Scripts);

            if (config.OptionalComponents != null)
            {
                ResolveComponentGroupRefs(config.OptionalComponents.Browser);
                ResolveComponentGroupRefs(config.OptionalComponents.Wps);
                ResolveComponentGroupRefs(config.OptionalComponents.InputMethod);
                ResolveComponentGroupRefs(config.OptionalComponents.Security);
                ResolveComponentGroupRefs(config.OptionalComponents.Activation);
            }
        }

        private void ResolvePlanItemRefs(List<PlanItemRef>? items)
        {
            if (items == null) return;
            foreach (var item in items)
            {
                if (!string.IsNullOrEmpty(item.Ref) && _registry.TryGetValue(item.Ref, out var regItem))
                {
                    item.Name = regItem.Name;
                    item.Category = regItem.Category;
                    item.File = !string.IsNullOrEmpty(regItem.File) ? regItem.File : regItem.Directory ?? regItem.File;
                    item.InstallerType = regItem.InstallerType;
                }
            }
        }

        private void ResolveComponentGroupRefs(OptionalComponentGroup? group)
        {
            if (group?.Options == null) return;
            foreach (var opt in group.Options)
            {
                if (!string.IsNullOrEmpty(opt.Ref) && _registry.TryGetValue(opt.Ref, out var regItem))
                {
                    opt.Name = regItem.Name;
                    opt.Category = regItem.Category;
                    opt.File = regItem.File;
                    opt.RequiresActivation = regItem.RequiresActivation;
                }
            }
        }
    }
}

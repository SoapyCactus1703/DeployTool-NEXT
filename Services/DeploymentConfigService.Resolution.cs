using System;
using System.Collections.Generic;
using System.Runtime.Versioning;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    [SupportedOSPlatform("windows")]
    public partial class DeploymentConfigService
    {
        private void ResolveRef(string? refKey, Action<RegistryItem> apply)
        {
            if (string.IsNullOrEmpty(refKey)) return;
            if (_registry.TryGetValue(refKey, out var regItem))
            {
                apply(regItem);
            }
        }

        private void ResolvePlanRefs(DeploymentPlan plan)
        {
            if (plan.MsApps?.Apps != null)
            {
                foreach (var app in plan.MsApps.Apps)
                {
                    ResolveRef(app.Ref, reg =>
                    {
                        app.Name = reg.Name;
                        app.Directory = reg.Directory ?? app.Directory;
                    });
                }
            }

            if (plan.Software != null)
            {
                foreach (var sw in plan.Software)
                {
                    ResolveRef(sw.Ref, reg =>
                    {
                        sw.Name = reg.Name;
                        sw.Category = reg.Category;
                        sw.File = reg.File;
                    });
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
                ResolveOptionRef(opt);
            }
        }

        private void ResolveOptionRef(OptionalOption opt)
        {
            ResolveRef(opt.Ref, reg =>
            {
                opt.Name = reg.Name;
                opt.Category = reg.Category;
                opt.File = reg.File;
                opt.RequiresActivation = reg.RequiresActivation;
            });
        }

        private void ResolveStepItemRefs(StepItem? step)
        {
            if (step == null) return;

            ResolveRef(step.Ref, reg =>
            {
                step.Name = reg.Name;
                step.Category = reg.Category;
                step.File = reg.File;
            });

            if (step.Options != null)
            {
                foreach (var opt in step.Options)
                {
                    ResolveOptionRef(opt);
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
                ResolveRef(item.Ref, reg =>
                {
                    item.Name = reg.Name;
                    item.Category = reg.Category;
                    item.File = !string.IsNullOrEmpty(reg.File) ? reg.File : reg.Directory ?? reg.File;
                    item.InstallerType = reg.InstallerType;
                });
            }
        }

        private void ResolveComponentGroupRefs(OptionalComponentGroup? group)
        {
            if (group?.Options == null) return;
            foreach (var opt in group.Options)
            {
                ResolveRef(opt.Ref, reg =>
                {
                    opt.Name = reg.Name;
                    opt.Category = reg.Category;
                    opt.File = reg.File;
                    opt.RequiresActivation = reg.RequiresActivation;
                });
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using SmartDeployTool.Models;

namespace SmartDeployTool.Services
{
    public class ConfigValidationResult
    {
        public bool IsValid { get; set; }
        public List<ConfigValidationError> Errors { get; set; } = new();
        public List<ConfigValidationError> Warnings { get; set; } = new();

        public bool HasErrors => Errors.Count > 0;
        public bool HasWarnings => Warnings.Count > 0;

        public string GetSummary()
        {
            var lines = new List<string>();
            if (Errors.Count > 0)
            {
                lines.Add($"错误 ({Errors.Count}):");
                lines.AddRange(Errors.Select(e => $"  [{e.Context}] {e.Message}"));
            }
            if (Warnings.Count > 0)
            {
                lines.Add($"警告 ({Warnings.Count}):");
                lines.AddRange(Warnings.Select(w => $"  [{w.Context}] {w.Message}"));
            }
            return lines.Count > 0 ? string.Join(Environment.NewLine, lines) : "配置验证通过";
        }
    }

    public class ConfigValidationError
    {
        public string Context { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Field { get; set; }
    }

    public interface IConfigValidationService
    {
        ConfigValidationResult ValidateDeploymentPlan(DeploymentPlan plan);
        ConfigValidationResult ValidateSingleItem(SingleItemConfig item);
        ConfigValidationResult ValidateCustomDeploymentConfig(CustomDeploymentConfig config);
    }

    public class ConfigValidationService : IConfigValidationService
    {
        public ConfigValidationResult ValidateDeploymentPlan(DeploymentPlan plan)
        {
            var result = new ConfigValidationResult();

            if (string.IsNullOrWhiteSpace(plan.Name))
                result.Errors.Add(new ConfigValidationError { Context = "DeploymentPlan", Message = "方案名称不能为空", Field = nameof(plan.Name) });

            if (plan.Software == null || plan.Software.Count == 0)
            {
                if (plan.MsApps?.Enabled != true && plan.MsApps?.Apps?.Count > 0 != true)
                    result.Warnings.Add(new ConfigValidationError { Context = "DeploymentPlan", Message = "方案中没有配置任何软件", Field = nameof(plan.Software) });
            }
            else
            {
                for (int i = 0; i < plan.Software.Count; i++)
                {
                    var sw = plan.Software[i];
                    if (string.IsNullOrWhiteSpace(sw.Name))
                        result.Errors.Add(new ConfigValidationError { Context = $"Software[{i}]", Message = "软件名称不能为空", Field = nameof(sw.Name) });
                    if (string.IsNullOrWhiteSpace(sw.File))
                        result.Errors.Add(new ConfigValidationError { Context = $"Software[{i}]", Message = $"软件 '{sw.Name}' 缺少文件名", Field = nameof(sw.File) });
                    if (string.IsNullOrWhiteSpace(sw.Category))
                        result.Warnings.Add(new ConfigValidationError { Context = $"Software[{i}]", Message = $"软件 '{sw.Name}' 缺少分类", Field = nameof(sw.Category) });
                }

                var duplicateOrders = plan.Software
                    .GroupBy(s => s.Order)
                    .Where(g => g.Count() > 1)
                    .ToList();
                foreach (var dup in duplicateOrders)
                {
                    var names = string.Join(", ", dup.Select(s => s.Name));
                    result.Warnings.Add(new ConfigValidationError { Context = "DeploymentPlan", Message = $"存在重复的执行顺序 {dup.Key}: {names}", Field = nameof(SoftwareItem.Order) });
                }
            }

            if (plan.Optional != null)
            {
                ValidateOptionalItem(result, plan.Optional.Browser, "Browser");
                ValidateOptionalItem(result, plan.Optional.Wps, "WPS");
                ValidateOptionalItem(result, plan.Optional.InputMethod, "InputMethod");
                ValidateOptionalDriverItem(result, plan.Optional.Driver, "Driver");
            }

            if (plan.FinalSteps != null)
            {
                if (plan.FinalSteps.Activation != null)
                    ValidateCategorizedItem(result, plan.FinalSteps.Activation, "FinalSteps.Activation");
                if (plan.FinalSteps.Dotnet != null)
                    ValidateCategorizedItem(result, plan.FinalSteps.Dotnet, "FinalSteps.Dotnet");
                if (plan.FinalSteps.Security != null)
                    ValidateOptionalItem(result, plan.FinalSteps.Security, "FinalSteps.Security");
            }

            if (plan.MsApps?.Enabled == true && plan.MsApps.Apps != null)
            {
                for (int i = 0; i < plan.MsApps.Apps.Count; i++)
                {
                    var app = plan.MsApps.Apps[i];
                    if (string.IsNullOrWhiteSpace(app.Name))
                        result.Errors.Add(new ConfigValidationError { Context = $"MsApps[{i}]", Message = "应用名称不能为空", Field = nameof(app.Name) });
                    if (string.IsNullOrWhiteSpace(app.Directory))
                        result.Errors.Add(new ConfigValidationError { Context = $"MsApps[{i}]", Message = $"应用 '{app.Name}' 缺少目录名", Field = nameof(app.Directory) });
                }
            }

            result.IsValid = !result.HasErrors;
            return result;
        }

        public ConfigValidationResult ValidateSingleItem(SingleItemConfig item)
        {
            var result = new ConfigValidationResult();

            if (string.IsNullOrWhiteSpace(item.Id))
                result.Errors.Add(new ConfigValidationError { Context = "SingleItem", Message = "功能ID不能为空", Field = nameof(item.Id) });
            if (string.IsNullOrWhiteSpace(item.Name))
                result.Errors.Add(new ConfigValidationError { Context = "SingleItem", Message = "功能名称不能为空", Field = nameof(item.Name) });

            if (item.Optional == null && string.IsNullOrWhiteSpace(item.File))
                result.Warnings.Add(new ConfigValidationError { Context = "SingleItem", Message = $"单项功能 '{item.Name}' 既没有可选配置也没有安装文件", Field = nameof(item.File) });

            if (item.Optional != null)
            {
                ValidateOptionalItem(result, item.Optional, $"SingleItem[{item.Name}].Optional");
            }

            result.IsValid = !result.HasErrors;
            return result;
        }

        public ConfigValidationResult ValidateCustomDeploymentConfig(CustomDeploymentConfig config)
        {
            var result = new ConfigValidationResult();

            if (string.IsNullOrWhiteSpace(config.Version))
                result.Warnings.Add(new ConfigValidationError { Context = "CustomDeployment", Message = "缺少版本号", Field = nameof(config.Version) });

            ValidateSoftwareList(result, config.CommonSoftware, "CommonSoftware");
            ValidateSoftwareList(result, config.MsApps, "MsApps");
            ValidateSoftwareList(result, config.Scripts, "Scripts");

            if (config.OptionalComponents != null)
            {
                ValidateOptionalComponentGroup(result, config.OptionalComponents.Browser, "Browser");
                ValidateOptionalComponentGroup(result, config.OptionalComponents.Wps, "WPS");
                ValidateOptionalComponentGroup(result, config.OptionalComponents.InputMethod, "InputMethod");
                ValidateOptionalComponentGroup(result, config.OptionalComponents.Security, "Security");
                ValidateOptionalComponentGroup(result, config.OptionalComponents.Activation, "Activation");
            }

            result.IsValid = !result.HasErrors;
            return result;
        }

        private void ValidateOptionalItem(ConfigValidationResult result, OptionalItemBase? item, string context)
        {
            if (item == null) return;

            if (item.Options == null || item.Options.Count == 0)
            {
                result.Warnings.Add(new ConfigValidationError { Context = context, Message = "可选项没有配置选项列表", Field = "Options" });
                return;
            }

            for (int i = 0; i < item.Options.Count; i++)
            {
                var opt = item.Options[i];
                if (string.IsNullOrWhiteSpace(opt.Name))
                    result.Errors.Add(new ConfigValidationError { Context = $"{context}.Options[{i}]", Message = "选项名称不能为空", Field = nameof(opt.Name) });
                if (string.IsNullOrWhiteSpace(opt.File))
                    result.Warnings.Add(new ConfigValidationError { Context = $"{context}.Options[{i}]", Message = $"选项 '{opt.Name}' 缺少文件名", Field = nameof(opt.File) });
            }
        }

        private void ValidateOptionalDriverItem(ConfigValidationResult result, DriverOptionalItem? item, string context)
        {
            ValidateOptionalItem(result, item, context);
        }

        private void ValidateCategorizedItem(ConfigValidationResult result, CategorizedDeployItemBase item, string context)
        {
            if (string.IsNullOrWhiteSpace(item.File))
                result.Errors.Add(new ConfigValidationError { Context = context, Message = $"缺少文件名", Field = nameof(item.File) });
            if (string.IsNullOrWhiteSpace(item.Category))
                result.Warnings.Add(new ConfigValidationError { Context = context, Message = "缺少分类", Field = nameof(item.Category) });
        }

        private void ValidateSoftwareList(ConfigValidationResult result, List<SelectableSoftwareConfig>? softwareList, string context)
        {
            if (softwareList == null) return;

            for (int i = 0; i < softwareList.Count; i++)
            {
                var sw = softwareList[i];
                if (string.IsNullOrWhiteSpace(sw.Name))
                    result.Errors.Add(new ConfigValidationError { Context = $"{context}[{i}]", Message = "软件名称不能为空", Field = nameof(sw.Name) });
                if (string.IsNullOrWhiteSpace(sw.File))
                    result.Warnings.Add(new ConfigValidationError { Context = $"{context}[{i}]", Message = $"软件 '{sw.Name}' 缺少文件名", Field = nameof(sw.File) });
            }
        }

        private void ValidateOptionalComponentGroup(ConfigValidationResult result, OptionalComponentGroup? group, string context)
        {
            if (group == null) return;

            if (group.Options == null || group.Options.Count == 0)
            {
                result.Warnings.Add(new ConfigValidationError { Context = context, Message = "组件组没有配置选项", Field = "Options" });
                return;
            }

            for (int i = 0; i < group.Options.Count; i++)
            {
                var opt = group.Options[i];
                if (string.IsNullOrWhiteSpace(opt.Name))
                    result.Errors.Add(new ConfigValidationError { Context = $"{context}.Options[{i}]", Message = "选项名称不能为空", Field = nameof(opt.Name) });
                if (string.IsNullOrWhiteSpace(opt.File))
                    result.Warnings.Add(new ConfigValidationError { Context = $"{context}.Options[{i}]", Message = $"选项 '{opt.Name}' 缺少文件名", Field = nameof(opt.File) });
            }
        }
    }
}

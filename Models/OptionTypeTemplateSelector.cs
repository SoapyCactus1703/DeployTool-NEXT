using System.Windows;
using System.Windows.Controls;
using SmartDeployTool.Models;

namespace SmartDeployTool.Models
{
    public class OptionTypeTemplateSelector : DataTemplateSelector
    {
        public DataTemplate? ComboBoxTemplate { get; set; }
        public DataTemplate? ToggleSwitchTemplate { get; set; }
        public DataTemplate? DriverComboBoxTemplate { get; set; }

        public override DataTemplate? SelectTemplate(object item, DependencyObject container)
        {
            if (item is OptionGroupViewModel option)
            {
                return option.Type switch
                {
                    OptionType.ComboBox => ComboBoxTemplate,
                    OptionType.ToggleSwitch => ToggleSwitchTemplate,
                    OptionType.DriverComboBox => DriverComboBoxTemplate,
                    _ => ComboBoxTemplate
                };
            }
            return base.SelectTemplate(item, container);
        }
    }
}

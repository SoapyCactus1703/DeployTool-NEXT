using System;

namespace SmartDeployTool.Services
{
    public interface IWpsActivationService
    {
        void SwitchToEnglishInputMethod();
        void ShowVirtualKeyboard();
        bool IsTouchDevice();
        void OpenActivationUrl(string url);
    }
}

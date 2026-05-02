using System;
using SmartDeployTool.Helpers;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class WpsActivationViewModel : ViewModelBase
    {
        private byte[] _encryptedKeyBytes;
        private readonly ILogService _logService;
        private readonly IWpsActivationService _activationService;

        private string _activationKey = string.Empty;
        private bool _isPasswordVerified;
        private string _errorMessage = string.Empty;
        private bool _isErrorVisible;
        private bool _isKeyVisible;
        private bool _isButtonPanelVisible = true;
        private bool _isPasswordPanelVisible = true;
        private string _windowTitle = "WPS 激活码验证";

        public string ActivationKey
        {
            get => _activationKey;
            set => SetProperty(ref _activationKey, value);
        }

        public bool IsPasswordVerified
        {
            get => _isPasswordVerified;
            set => SetProperty(ref _isPasswordVerified, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public bool IsErrorVisible
        {
            get => _isErrorVisible;
            set => SetProperty(ref _isErrorVisible, value);
        }

        public bool IsKeyVisible
        {
            get => _isKeyVisible;
            set => SetProperty(ref _isKeyVisible, value);
        }

        public bool IsButtonPanelVisible
        {
            get => _isButtonPanelVisible;
            set => SetProperty(ref _isButtonPanelVisible, value);
        }

        public bool IsPasswordPanelVisible
        {
            get => _isPasswordPanelVisible;
            set => SetProperty(ref _isPasswordPanelVisible, value);
        }

        public string WindowTitle
        {
            get => _windowTitle;
            set => SetProperty(ref _windowTitle, value);
        }

        public event Action<bool>? CloseRequested;

        public WpsActivationViewModel(byte[] encryptedKeyBytes, ILogService logService, IWpsActivationService activationService)
        {
            _encryptedKeyBytes = encryptedKeyBytes;
            _logService = logService;
            _activationService = activationService;
        }

        public bool VerifyPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                ErrorMessage = "请输入密码";
                IsErrorVisible = true;
                return false;
            }

            try
            {
                var encryptedKeyStr = System.Text.Encoding.UTF8.GetString(_encryptedKeyBytes);
                var decryptedBytes = AesEncryption.DecryptToBytes(encryptedKeyStr, password);
                
                try
                {
                    ActivationKey = System.Text.Encoding.UTF8.GetString(decryptedBytes);
                }
                finally
                {
                    Array.Clear(decryptedBytes, 0, decryptedBytes.Length);
                }
                
                IsPasswordVerified = true;
                IsPasswordPanelVisible = false;
                IsKeyVisible = true;
                IsButtonPanelVisible = false;
                IsErrorVisible = false;
                WindowTitle = "✓ WPS 激活码";
                return true;
            }
            catch (Exception ex)
            {
                ErrorMessage = $"密码错误或解密失败：{ex.Message}";
                IsErrorVisible = true;
                _logService?.LogWarning($"WPS激活码解密失败: {ex.Message}");
                return false;
            }
        }

        public void OnPasswordBoxGotFocus()
        {
            _activationService.SwitchToEnglishInputMethod();
            if (_activationService.IsTouchDevice())
            {
                _activationService.ShowVirtualKeyboard();
            }
        }

        public void RequestClose(bool dialogResult = false)
        {
            ClearSensitiveData();
            CloseRequested?.Invoke(dialogResult);
        }

        private void ClearSensitiveData()
        {
            if (_encryptedKeyBytes != null)
            {
                Array.Clear(_encryptedKeyBytes, 0, _encryptedKeyBytes.Length);
                _encryptedKeyBytes = Array.Empty<byte>();
            }
            
            if (!string.IsNullOrEmpty(_activationKey))
            {
                var keyChars = _activationKey.ToCharArray();
                Array.Clear(keyChars, 0, keyChars.Length);
                _activationKey = string.Empty;
            }
        }

        public override void Dispose()
        {
            ClearSensitiveData();
            base.Dispose();
        }
    }
}

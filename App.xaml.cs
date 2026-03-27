using System.Windows;
using D3DSdkDemo.Services;

namespace D3DSdkDemo
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 初始化 SDK
            if (!CoreSdkManager.Instance.InitializeAll())
            {
                MessageBox.Show(
                    $"SDK 初始化失败: {CoreSdkManager.Instance.GetLastError()}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(1);
                return;
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            CoreSdkManager.Instance.Dispose();
            base.OnExit(e);
        }
    }
}
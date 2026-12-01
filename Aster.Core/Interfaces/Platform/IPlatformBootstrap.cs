using System;
using Aster.Core.ViewModels;
using Aster.Core.Views;

namespace Aster.Core.Interfaces.Platform;

public interface IPlatformBootstrap
{
    MainWindowViewModel GetViewModel(
        string initialDir,
        MainWindow mainWindow,
        Action<AppThemeMode> setThemeMode
    );

    IDefaultSettingsProvider GetDefaultSettingsProvider();
}

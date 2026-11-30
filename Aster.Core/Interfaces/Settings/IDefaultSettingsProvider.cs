namespace Aster.Core.Interfaces.Settings;

public interface IDefaultSettingsProvider
{
    void PopulateDefaults(SettingsRecord settingsRecord);
}

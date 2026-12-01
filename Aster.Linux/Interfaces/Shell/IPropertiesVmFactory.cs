using System.IO;
using Aster.Core.ViewModels;

namespace Aster.Linux.Interfaces.Shell;

public interface IPropertiesVmFactory
{
    IDisplayable GetPropertiesVm(
        FileSystemEntryViewModel entry,
        FileSystemInfo info,
        string permissions,
        string owner
    );
}

using System.Collections.Generic;

namespace Aster.Core.Interfaces.FileInformation;

public interface ILocalFileInfoProvider : IFileInfoProvider
{
    DriveEntryInfo[] GetDrives();

    IEnumerable<string> GetSpecialFolders();
}
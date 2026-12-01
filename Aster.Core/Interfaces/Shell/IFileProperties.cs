using Aster.Core.Models;
using Aster.Core.ViewModels;

namespace Aster.Core.Interfaces.Shell;

public interface IFileProperties
{
    IResult ShowFileProperties(FileSystemEntryViewModel entry);

    bool SupportsOpenAs(IFileSystemEntry entry);

    IResult ShowOpenAsDialog(IFileSystemEntry entry);
}

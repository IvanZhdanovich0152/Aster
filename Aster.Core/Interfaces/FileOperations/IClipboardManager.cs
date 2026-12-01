using System.Threading;
using System.Threading.Tasks;
using Aster.Core.Models;
using Aster.Core.Services.Dialogs;

namespace Aster.Core.Interfaces.FileOperations;

public interface IClipboardManager
{
    Task<IResult> CutAsync(IFileSystemEntry[] selectedFiles, Location currentLocation);

    Task<IResult> CopyAsync(IFileSystemEntry[] selectedFiles, Location currentLocation);

    Task<ValueResult<IUndoableFileOperation?>> PasteAsync(
        Location destination,
        ProgressReporter reporter,
        CancellationToken ct
    );

    Task<IResult> CopyPathToFileAsync(string filePath);
}

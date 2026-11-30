using System.Threading;
using System.Threading.Tasks;
using Aster.Core.Models;
using Aster.Core.Services.Dialogs;

namespace Aster.Core.Interfaces.FileOperations;

public interface IFileIoHandler
{
    IResult NewFileAt(string dirPath, string fileName);

    IResult NewDirAt(string dirPath, string dirName);

    IResult RenameFileAt(string filePath, string newName);

    IResult RenameDirAt(string dirPath, string newName);

    IResult MoveFileTo(string filePath, string destinationDir);

    IResult MoveDirTo(string dirPath, string destinationDir);

    IResult CopyFileTo(string filePath, string destinationDir);

    IResult CopyDirTo(string dirPath, string destinationDir);

    IResult DuplicateFile(string filePath, string copyName);

    IResult DuplicateDir(string dirPath, string copyName);

    IResult DeleteFile(string filePath);

    IResult DeleteDir(string dirPath);

    Task<IResult> WriteFileStreamAsync(
        FileTransferStream fileStream,
        string dirPath,
        ProgressReporter reporter,
        CancellationToken ct
    );

    Task<IResult> WriteDirStreamAsync(
        DirTransferStream dirStream,
        string dirPath,
        ProgressReporter reporter,
        CancellationToken ct
    );
}

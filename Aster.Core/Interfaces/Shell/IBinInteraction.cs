using System;

namespace Aster.Core.Interfaces.Shell;

public interface IBinInteraction : IDisposable
{
    IResult MoveFileToTrash(string filePath);

    IResult MoveDirToTrash(string dirPath);

    IResult RestoreFile(string originalFilePath);

    IResult RestoreDir(string originalDirPath);
}

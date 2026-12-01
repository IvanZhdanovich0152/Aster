using System;
using Aster.Core.Interfaces.FileInformation;

namespace Aster.Core.Interfaces.FileSystem;

public interface IFileSystem : IDisposable
{
    public IFileInfoProvider FileInfoProvider { get; }

    public IIconProvider IconProvider { get; }

    public IArchiveManager ArchiveManager { get; }
    
    public IFileIoHandler FileIoHandler { get; }

    public IBinInteraction BinInteraction { get; }
    
    public IFileProperties FileProperties { get; }

    public IShellHandler ShellHandler { get; }
    
    public bool IsReady();

    public bool IsLocal();
    
    public bool IsSame(IFileSystem? fileSystem) => ReferenceEquals(this, fileSystem);
    
    public string GetLabel();
}

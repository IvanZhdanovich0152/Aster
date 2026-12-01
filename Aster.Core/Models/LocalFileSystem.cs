namespace Aster.Core.Models;

public sealed class LocalFileSystem : IFileSystem
{
    private const string Label = "local";

    IFileInfoProvider IFileSystem.FileInfoProvider => LocalFileInfoProvider;
    IShellHandler IFileSystem.ShellHandler => LocalShellHandler;
    
    public required ILocalFileInfoProvider LocalFileInfoProvider { get; init; }
    
    public required ILocalShellHandler LocalShellHandler { get; init; }

    public required IIconProvider IconProvider { get; init; }

    public required IArchiveManager ArchiveManager { get; init; }

    public required IFileIoHandler FileIoHandler { get; init; }

    public required IBinInteraction BinInteraction { get; init; }

    public required IFileProperties FileProperties { get; init; }
    
    public bool IsReady() => true;

    public bool IsLocal() => true;

    public string GetLabel() => Label;

    public void Dispose()
    {
        IconProvider.Dispose();
        BinInteraction.Dispose();
    }
}

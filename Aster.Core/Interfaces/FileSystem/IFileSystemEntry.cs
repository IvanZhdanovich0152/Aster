namespace Aster.Core.Interfaces.FileSystem;

public interface IFileSystemEntry
{
    public string PathToEntry { get; }

    public string Name { get; }
    
    public string Extension { get; }

    public string NameWoExtension { get; }
}
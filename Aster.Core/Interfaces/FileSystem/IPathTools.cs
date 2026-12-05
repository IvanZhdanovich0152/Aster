namespace Aster.Core.Interfaces.FileSystem;

public interface IPathTools
{
    char DirSeparator { get; }

    public string NormalizePath(string path);

    public string Combine(string pathBase, string pathSuffix);
    
    public string GetParentDir(string path);

    public string GetFileName(string path);

    public string GetExtension(string path);

    public bool NamesAreEqual(string? nameA, string? nameB);

    bool PathsAreEqual(string? pathA, string? pathB);
}

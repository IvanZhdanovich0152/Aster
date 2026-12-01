using System.Collections.Generic;

namespace Aster.Core.Models.FileInformation;

public readonly struct ExistsInfo
{
    public bool AsPath => AsFile || AsDir;

    public bool AsFile { get; }

    public bool AsDir { get; }

    private ExistsInfo(bool asFile, bool asDir)
    {
        AsFile = asFile;
        AsDir = asDir;
    }

    public static ExistsInfo ExistsAsFile() => new(true, false);

    public static ExistsInfo ExistsAsDirectory() => new(false, true);

    public static ExistsInfo DoesNotExist() => new(false, false);
}

public sealed class DirectoryContents
{
    public required IReadOnlyList<DirectoryEntryInfo> Dirs { get; init; }

    public required IReadOnlyList<FileEntryInfo> Files { get; init; }
}

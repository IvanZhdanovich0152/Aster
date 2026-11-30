using System.Collections.Generic;

namespace Aster.Core.Models.FileOperations;

public sealed record ArchivePreviewEntry(string Name, int Depth, bool IsDirectory, long Size);

public sealed record ArchivePreview(
    IReadOnlyList<ArchivePreviewEntry> Entries,
    int EntryCount,
    long TotalUnpackedSize,
    bool IsTruncated
);

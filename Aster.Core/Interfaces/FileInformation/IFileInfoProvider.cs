using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Aster.Core.Interfaces.FileInformation;

public interface IFileInfoProvider
{
    IPathTools PathTools { get; }

    bool IsLinkedToDirectory(string linkPath, [NotNullWhen(true)] out string? directory);

    ValueResult<DirectoryContents> GetPathEntries(string path, bool includeHidden, bool includeOs);

    Task<ValueResult<DirectoryContents>> GetPathEntriesAsync(
        string path,
        bool includeHidden,
        bool includeOs,
        CancellationToken ct
    );

    ValueResult<Stream> GetFileStream(string path);

    DateTime? GetFileLastWriteUtc(string filePath);

    Task<DateTime?> GetFileLastWriteUtcAsync(string filePath);

    DateTime? GetDirLastWriteUtc(string dirPath);

    Task<DateTime?> GetDirLastWriteUtcAsync(string dirPath);

    bool IsHidden(string path, bool isDirectory);

    string GetRoot();

    ExistsInfo Exists(string path);

    Task<ExistsInfo> ExistsAsync(string path);
}

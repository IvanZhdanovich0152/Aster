using System.Collections.Generic;
using Avalonia.Media.Imaging;

namespace Aster.Core.Models.Dialogs;

public enum PreviewContentKind
{
    Text,
    Archive,
    Image,
    Unsupported,
}

public sealed record FilePreviewData(
    string Name,
    string Metadata,
    PreviewContentKind Kind,
    string Summary,
    string? TextContent,
    IReadOnlyList<ArchivePreviewEntry> ArchiveEntries,
    bool IsTruncated
)
{
    public Bitmap? Image { get; init; }
}

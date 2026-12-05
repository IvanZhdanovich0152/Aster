using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Aster.Core.Extensions;
using Aster.Core.Models;
using Aster.Core.Models.FileInformation;
using Aster.Core.Services.Dialogs;
using Aster.Core.Views;

namespace Aster.Core.ViewModels;

public sealed partial class MainWindowViewModel
{
    private const int MaxPreviewCharacters = 1024 * 1024;
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".bmp",
        ".gif",
        ".jpeg",
        ".jpg",
        ".png",
        ".webp",
    };

    private sealed class LoadOperation
    {
        public bool IsSoft { get; }
        public Task LoadTask { get; }

        public bool IsCompleted => LoadTask.IsCompleted;

        private LoadOperation(bool isSoft, Task loadTask)
        {
            IsSoft = isSoft;
            LoadTask = loadTask;
        }

        public static LoadOperation Soft(Task task) => new(true, task);

        public static LoadOperation Hard(Task task) => new(false, task);

        public LoadOperation ChainHardOp(Func<Task> taskFunc) =>
            new(
                false,
                LoadTask
                    .ContinueWith(
                        _ => taskFunc(),
                        TaskScheduler.FromCurrentSynchronizationContext()
                    )
                    .Unwrap()
            );
    }

    private LoadOperation _loadOp = LoadOperation.Soft(Task.CompletedTask);

    private void SoftReload()
    {
        if (_loadOp.IsCompleted)
            _loadOp = LoadOperation.Soft(ExecuteReloadAsync(false));
    }

    private void HardReload()
    {
        if (_loadOp.IsCompleted)
            _loadOp = LoadOperation.Hard(ExecuteReloadAsync(true));
        else if (_loadOp.IsSoft)
            _loadOp = _loadOp.ChainHardOp(() => ExecuteReloadAsync(true));
    }

    private async Task WaitForHardReloadAsync()
    {
        HardReload();
        await _loadOp.LoadTask;
    }

    private async Task ExecuteReloadAsync(bool forceHardReload)
    {
        await _dialogService.BlockingDialogAsync(
            "Reloading",
            async () =>
            {
                await ReloadAsync(forceHardReload);
                return SimpleResult.Ok();
            }
        );
    }

    private async Task ReloadAsync(bool forceHardReload)
    {
        if (Searching)
            return;

        IResult result = await UpdateEntriesAsync(forceHardReload);
        ShowIfError(result);
        if (!result.IsOk)
            return;

        CurrentInfoMessage = FileEntries.Count > 0 ? null : EmptyDirMessage;
        _lastRefreshedUtc = DateTime.UtcNow;
    }

    private void ShowError(string? errorMessage)
    {
        if (!string.IsNullOrWhiteSpace(errorMessage))
            _dialogService.InfoDialog("Unexpected error", errorMessage);
    }

    private void ShowInfo(string? infoMessage)
    {
        if (!string.IsNullOrWhiteSpace(infoMessage))
            _dialogService.InfoDialog("Info dialog", infoMessage);
    }

    private void ShowIfError(IResult result)
    {
        if (!result.IsOk)
            foreach (string errorMessage in result.Errors)
                ShowError(errorMessage);
    }

    private async Task OpenEntryAsync(FileSystemEntryViewModel entry)
    {
        IFileSystem fs = CurrentLocation.FileSystem;

        if (entry.FileSystemEntry is DirectoryEntry)
            await SetNewLocationAsync(entry.PathToEntry);
        else if (fs.FileInfoProvider.IsLinkedToDirectory(entry.PathToEntry, out string? dir))
            await SetNewLocationAsync(dir);
        else if (fs.IsLocal())
            ShowIfError(_localFs.LocalShellHandler.OpenFile(entry.PathToEntry));
    }

    private async Task OpenSideBarEntryAsync(SideBarEntryViewModel entry)
    {
        if (entry.IsDirectory)
            await SetLocationAsync(_localFs.GetLocation(entry.PathToEntry));
        else if (
            _localFs.LocalFileInfoProvider.IsLinkedToDirectory(entry.PathToEntry, out string? dir)
        )
            await SetLocationAsync(_localFs.GetLocation(dir));
        else
            ShowIfError(_localFs.LocalShellHandler.OpenFile(entry.PathToEntry));
    }

    private async Task PreviewSelectedAsync()
    {
        if (SelectedFiles.Count != 1)
            return;

        FileSystemEntryViewModel entry = SelectedFiles[0];
        string metadata = $"{entry.Size} · {entry.LastModified}";
        FilePreviewData preview;

        if (entry.IsDirectory)
        {
            preview = new FilePreviewData(
                entry.Name,
                metadata,
                PreviewContentKind.Unsupported,
                "Preview is available for files only.",
                null,
                [],
                false
            );
        }
        else if (entry.IsArchived)
        {
            ArchivePreview archive = await _localFs.ArchiveManager.GetArchivePreviewAsync(
                entry.PathToEntry,
                CancellationToken.None
            );
            string unpackedSize = FileSystemEntryViewModel.GetSizeString(
                archive.TotalUnpackedSize
            );
            string summary =
                $"{archive.EntryCount} entries · "
                + $"{unpackedSize} unpacked · {entry.Size} packed";
            preview = new FilePreviewData(
                entry.Name,
                metadata,
                PreviewContentKind.Archive,
                summary,
                null,
                archive.Entries,
                archive.IsTruncated
            );
        }
        else if (ImageExtensions.Contains(Path.GetExtension(entry.PathToEntry)))
        {
            ValueResult<Stream> streamResult = _localFs.LocalFileInfoProvider.GetFileStream(
                entry.PathToEntry
            );
            if (!streamResult.IsOk)
            {
                ShowIfError(streamResult);
                return;
            }

            await using Stream stream = streamResult.Value;
            Bitmap bitmap = new(stream);
            preview = new FilePreviewData(
                entry.Name,
                metadata,
                PreviewContentKind.Image,
                $"{bitmap.PixelSize.Width} × {bitmap.PixelSize.Height}",
                null,
                [],
                false
            )
            {
                Image = bitmap,
            };
        }
        else
        {
            ValueResult<Stream> streamResult = _localFs.LocalFileInfoProvider.GetFileStream(
                entry.PathToEntry
            );
            if (!streamResult.IsOk)
            {
                ShowIfError(streamResult);
                return;
            }

            await using Stream stream = streamResult.Value;
            using StreamReader reader = new(
                stream,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true,
                bufferSize: 4096,
                leaveOpen: true
            );
            char[] buffer = new char[MaxPreviewCharacters + 1];
            int charactersRead = 0;
            while (charactersRead < buffer.Length)
            {
                int read = await reader.ReadAsync(
                    buffer.AsMemory(charactersRead, buffer.Length - charactersRead),
                    CancellationToken.None
                );
                if (read == 0)
                    break;
                charactersRead += read;
            }

            bool isTruncated = charactersRead > MaxPreviewCharacters;
            string content = new(
                buffer,
                0,
                Math.Min(charactersRead, MaxPreviewCharacters)
            );
            if (!LooksLikeText(content))
            {
                preview = new FilePreviewData(
                    entry.Name,
                    metadata,
                    PreviewContentKind.Unsupported,
                    "This file does not appear to contain readable text.",
                    null,
                    [],
                    false
                );
            }
            else
            {
                int lineCount = content.Split('\n').Length;
                int wordCount = content.Split(
                    (char[]?)null,
                    StringSplitOptions.RemoveEmptyEntries
                ).Length;
                string summary = $"{lineCount} lines · {wordCount} words";
                if (isTruncated)
                    summary += " · Showing the first 1 MiB";

                preview = new FilePreviewData(
                    entry.Name,
                    metadata,
                    PreviewContentKind.Text,
                    summary,
                    content,
                    [],
                    isTruncated
                );
            }
        }

        await _dialogService.PreviewDialogAsync(preview);
    }

    private static bool LooksLikeText(string content)
    {
        if (content.Contains('\0'))
            return false;

        int unusualCharacters = content.Count(character =>
            character == '\uFFFD'
            || (
                char.IsControl(character)
                && character is not ('\r' or '\n' or '\t' or '\f')
            )
        );
        return content.Length == 0 || unusualCharacters * 100 <= content.Length;
    }

    private void OpenAs(FileSystemEntryViewModel entry)
    {
        if (!entry.IsDirectory)
            ShowIfError(
                CurrentLocation.FileSystem.FileProperties.ShowOpenAsDialog(entry.FileSystemEntry)
            );
    }

    private Task OpenEntries()
    {
        IFileSystem fs = CurrentLocation.FileSystem;
        FileSystemEntryViewModel[] entries = SelectedFiles.ConvertToArray();

        if (!fs.IsLocal() || entries.Length == 0)
            return Task.CompletedTask;

        foreach (FileSystemEntryViewModel e in entries)
            if (e.IsDirectory || fs.FileInfoProvider.IsLinkedToDirectory(e.PathToEntry, out _))
                return Task.CompletedTask;

        foreach (FileSystemEntryViewModel entry in entries)
            ShowIfError(_localFs.LocalShellHandler.OpenFile(entry.PathToEntry));

        return Task.CompletedTask;
    }

    private void OpenInNotepad()
    {
        IFileSystem fs = CurrentLocation.FileSystem;
        if (!fs.IsLocal())
            return;

        foreach (FileSystemEntryViewModel e in SelectedFiles)
            if (!e.IsDirectory)
                ShowIfError(_localFs.LocalShellHandler.OpenInNotepad(e.PathToEntry));
    }

    private Task GoUpAsync()
    {
        Location current = CurrentLocation;
        IPathTools pathTools = current.PathTools();

        string parent = pathTools.GetParentDir(pathTools.NormalizePath(current.Path));

        if (!string.IsNullOrWhiteSpace(parent))
            return SetNewLocationAsync(parent);

        return Task.CompletedTask;
    }

    private void AddToQuickAccess(FileSystemEntryViewModel? entry)
    {
        Location current = CurrentLocation;
        if (!current.FileSystem.IsLocal())
        {
            ShowError("Cannot add remote directories to Quick Access.");
            return;
        }

        IFileSystemEntry fsEntry =
            entry?.FileSystemEntry ?? new DirectoryEntry(current.Path, LocalPathTools.Instance);

        QuickAccess.Add(new SideBarEntryViewModel(_localFs, fsEntry));
    }

    private async Task<IResult> UpdateEntriesAsync(bool forceHardReload)
    {
        Location current = CurrentLocation;

        if (!forceHardReload && !await CompareSetLastWriteTimeAsync(current))
            return SimpleResult.Ok();

        ValueResult<DirectoryContents> contentsR =
            await current.FileSystem.FileInfoProvider.GetPathEntriesAsync(
                CurrentLocation.Path,
                AsterSettings.ShowHiddenFiles,
                AsterSettings.ShowProtectedFiles,
                CancellationToken.None
            );
        if (!contentsR.IsOk)
            return contentsR;

        LoadDirEntries(CurrentLocation, contentsR.Value);
        return SimpleResult.Ok();
    }

    private void LoadDirEntries(Location location, DirectoryContents contents)
    {
        IFileSystem fs = location.FileSystem;

        FileSystemEntryViewModel[] dirs = contents.Dirs.ConvertToArray(entry => new FileSystemEntryViewModel(fs, entry)
        );
        FileSystemEntryViewModel[] files =
            contents.Files.ConvertToArray(entry => new FileSystemEntryViewModel(fs, entry)
            );

        AddEntries(dirs, files);
    }

    private void AddEntries(FileSystemEntryViewModel[] dirs, FileSystemEntryViewModel[] files)
    {
        SortBy sortBy = AsterSettings.SortingMode;
        bool sortReversed = AsterSettings.SortReversed;

        SortInPlace(files, sortBy);
        SortInPlace(dirs, sortBy);

        HashSet<string>? selectedPaths = null;
        if (SelectedFiles.Count > 0)
            selectedPaths = SelectedFiles.Select(entry => entry.Name).ToHashSet();

        FileEntries.Clear();
        if (!sortReversed || sortBy is SortBy.Type or SortBy.Size)
            for (int i = 0; i < dirs.Length; i++)
                FileEntries.Add(dirs[i]);
        else
            for (int i = dirs.Length - 1; i >= 0; i--)
                FileEntries.Add(dirs[i]);

        if (!sortReversed)
            for (int i = 0; i < files.Length; i++)
                FileEntries.Add(files[i]);
        else
            for (int i = files.Length - 1; i >= 0; i--)
                FileEntries.Add(files[i]);

        if (selectedPaths is null)
            return;

        foreach (FileSystemEntryViewModel entry in FileEntries)
            if (selectedPaths.Contains(entry.Name))
                SelectedFiles.Add(entry);
    }

    private static void SortInPlace(FileSystemEntryViewModel[] entries, SortBy sortBy)
    {
        Comparison<FileSystemEntryViewModel>[] comparisons =
        [
            (a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase),
            (a, b) => DateTime.Compare(a.LastModTime, b.LastModTime),
            (a, b) => string.Compare(a.Type, b.Type, StringComparison.OrdinalIgnoreCase),
            (a, b) => (a.SizeB ?? 0).CompareTo(b.SizeB ?? 0),
        ];
        Array.Sort(entries, Comparison);
        return;

        int Comparison(FileSystemEntryViewModel a, FileSystemEntryViewModel b)
        {
            Comparison<FileSystemEntryViewModel> preferred = comparisons[(int)sortBy];
            int compVal;
            if ((compVal = preferred(a, b)) != 0)
                return compVal;

            foreach (Comparison<FileSystemEntryViewModel> comp in comparisons)
                if ((compVal = comp(a, b)) != 0)
                    return compVal;

            return 0;
        }
    }
    private async Task<ValueResult<DirectoryContents>> GetEntriesAsync(Location location)
    {
        if (!await location.ExistsAsync())
            return ValueResult<DirectoryContents>.Error(
                $"Location {location.FileSystem.GetLabel()}:{location.Path} does not exist."
            );

        return await location.FileSystem.FileInfoProvider.GetPathEntriesAsync(
            location.Path,
            AsterSettings.ShowHiddenFiles,
            AsterSettings.ShowProtectedFiles,
            CancellationToken.None
        );
    }

    private async Task<IResult> SetLocationInternalAsync(Location location)
    {
        if (!location.FileSystem.IsReady())
        {
            return SimpleResult.Error($"'{location.FileSystem.GetLabel()}' has disconnected.");
        }

        string dirName = location.PathTools().GetFileName(location.Path);
        ValueResult<DirectoryContents> contentsR = await _dialogService.BlockingDialogAsync(
            $"Loading contents of \"{location.FileSystem.GetLabel()} : {dirName}\"",
            () => GetEntriesAsync(location)
        );
        if (!contentsR.IsOk)
            return contentsR;

        if (Searching)
            await CancelSearchAsync();

        LoadDirEntries(location, contentsR.Value);
        CurrentLocation = location;
        _lastRefreshedUtc = DateTime.UtcNow;
        CurrentInfoMessage = FileEntries.Count > 0 ? null : EmptyDirMessage;

        return SimpleResult.Ok();
    }

    private Task<IResult> SetLocationNoHistoryAsync(Location location)
    {
        Task<IResult> resultTask = _loadOp
            .LoadTask.ContinueWith(
                _ => SetLocationInternalAsync(location),
                TaskScheduler.FromCurrentSynchronizationContext()
            )
            .Unwrap();
        _loadOp = LoadOperation.Hard(resultTask);
        return resultTask;
    }

    private async Task SetLocationAsync(Location location)
    {
        IResult result = await SetLocationNoHistoryAsync(location);

        ShowIfError(result);
        if (result.IsOk && !location.IsSame(_locationHistory.Current))
            _locationHistory.AddNewNode(location);
    }

    private Task SetNewLocationAsync(string path)
    {
        Location location = CurrentLocation.FileSystem.GetLocation(path);
        return SetLocationAsync(location);
    }

    private async Task GoBackAsync()
    {
        if (Searching)
            await CancelSearchAsync();

        while (_locationHistory.GetPrevious() is Location prevLocation)
        {
            _locationHistory.MoveToPrevious();

            if (await prevLocation.ExistsAsync())
            {
                await SetLocationNoHistoryAsync(prevLocation);
                return;
            }

            _locationHistory.RemoveCurrent(true);
        }
    }

    private async Task GoBackToLocationAsync(LocationDisplay locationDisplay)
    {
        if (Searching)
            await CancelSearchAsync();

        Location location = locationDisplay.GetLocation();
        if (!LocationsBack.Any(l => l.Equals(locationDisplay)))
        {
            ShowError($"Could not find location: \"{location}\" in history.");
            return;
        }

        while (_locationHistory.GetPrevious() is Location nextLocation)
        {
            _locationHistory.MoveToPrevious();
            if (ReferenceEquals(location, nextLocation))
                break;
        }

        await SetLocationAsync(location);
    }

    private async Task GoForwardAsync()
    {
        if (Searching)
            await CancelSearchAsync();

        while (_locationHistory.GetNext() is Location nextLocation)
        {
            _locationHistory.MoveToNext();

            if (await nextLocation.ExistsAsync())
            {
                await SetLocationNoHistoryAsync(nextLocation);
                return;
            }

            _locationHistory.RemoveCurrent(true);
        }
    }

    private async Task GoForwardToLocationAsync(LocationDisplay locationDisplay)
    {
        if (Searching)
            await CancelSearchAsync();

        Location location = locationDisplay.GetLocation();
        if (!LocationsForward.Any(l => l.Equals(locationDisplay)))
        {
            ShowError($"Could not find location: \"{location}\" in history.");
            return;
        }

        while (_locationHistory.GetNext() is Location nextLocation)
        {
            _locationHistory.MoveToNext();
            if (ReferenceEquals(location, nextLocation))
                break;
        }

        await SetLocationAsync(location);
    }

    private void OpenTerminal()
    {
        Location current = CurrentLocation;

        if (
            current.FileSystem.IsLocal()
            && _localFs.LocalFileInfoProvider.Exists(current.Path).AsDir
        )
            ShowIfError(_localFs.LocalShellHandler.OpenTerminalAt(current.Path));
    }

    private async Task SearchAsync(string searchQuery)
    {
        IFileSystem fs = CurrentLocation.FileSystem;
        string currentDir = CurrentLocation.Path;

        CurrentQuery = searchQuery;
        if (Searching)
        {
            CurrentInfoMessage = null;
            await _searchManager.CancelSearchAsync();
        }

        Searching = true;
        FileEntries.Clear();

        int? foundEntries = await _searchManager.SearchAsync(fs, searchQuery, currentDir);
        if (foundEntries is 0)
            CurrentInfoMessage = EmptySearchMessage;
    }

    private async Task CancelSearchAsync()
    {
        Searching = false;
        CurrentQuery = string.Empty;
        await _searchManager.CancelSearchAsync();
    }

    private async Task CancelSearchAndGoBackAsync()
    {
        await CancelSearchAsync();

        if (_locationHistory.Current is Location location)
        {
            IResult result = await SetLocationNoHistoryAsync(location);
            if (!result.IsOk)
                await GoBackAsync();
        }
    }

    private async Task NewFileAsync()
    {
        Location current = CurrentLocation;
        IFileSystem fs = current.FileSystem;
        IPathTools pathTools = current.PathTools();

        string newFileName = null!;
        NewFileAt op = null!;
        IResult result = await _dialogService.BackgroundDialogAsync(
            "Creating a new file",
            async (r, ct) =>
            {
                newFileName = await FileNameGenerator.GetAvailableNameAsync(
                    fs.FileInfoProvider,
                    current.Path,
                    AsterSettings.NewFileName
                );
                op = new NewFileAt(pathTools, fs.FileIoHandler, current.Path, newFileName);
                return await op.InvokeAsync(r, ct);
            }
        );

        if (result.IsOk)
        {
            await WaitForHardReloadAsync();
            _undoRedoHistory.AddNewNode(op);
            if (FileEntries.FirstOrDefault(e => e.Name == newFileName) is { } entry)
                RequestInlineRename(entry);
        }

        ShowIfError(result);
    }

    private async Task NewDirAsync()
    {
        Location current = CurrentLocation;
        IFileSystem fs = current.FileSystem;
        IPathTools pathTools = current.PathTools();

        string newDirName = null!;
        NewDirAt op = null!;
        IResult result = await _dialogService.BackgroundDialogAsync(
            "Creating a new directory",
            async (r, ct) =>
            {
                newDirName = await FileNameGenerator.GetAvailableNameAsync(
                    fs.FileInfoProvider,
                    current.Path,
                    AsterSettings.NewDirectoryName
                );
                op = new NewDirAt(pathTools, fs.FileIoHandler, current.Path, newDirName);
                return await op.InvokeAsync(r, ct);
            }
        );

        if (result.IsOk)
        {
            await WaitForHardReloadAsync();
            _undoRedoHistory.AddNewNode(op);
            if (FileEntries.FirstOrDefault(e => e.Name == newDirName) is { } entry)
                RequestInlineRename(entry);
        }

        ShowIfError(result);
    }

    private void RequestInlineRename(FileSystemEntryViewModel entry)
    {
        SelectedFiles.Clear();
        SelectedFiles.Add(entry);
        entry.BeginRename();
        RenameEntryRequested?.Invoke(entry);
    }

    private async Task AddToArchiveAsync()
    {
        Location current = CurrentLocation;
        IFileSystem fs = current.FileSystem;
        string cd = current.Path;

        IFileSystemEntry[] selected = SelectedFiles.ConvertToArray(e => e.FileSystemEntry);
        if (
            !fs.IsLocal()
            || !(await fs.FileInfoProvider.ExistsAsync(cd)).AsDir
            || selected.Length == 0
        )
            return;

        string archName =
            selected.Length == 1 ? SelectedFiles[0].FileSystemEntry.NameWoExtension : ArchiveName;

        IResult result = await _dialogService.BackgroundDialogAsync<IResult>(
            "Archiving files",
            (r, ct) => fs.ArchiveManager.ArchiveEntriesAsync(selected, cd, archName, r, ct)
        );

        ShowIfError(result);
        HardReload();
    }

    private async Task ExtractArchiveAsync()
    {
        Location current = CurrentLocation;
        IFileSystem fs = current.FileSystem;
        string cd = current.Path;

        if (!fs.IsLocal() || !(await fs.FileInfoProvider.ExistsAsync(cd)).AsDir)
            return;

        IFileSystemEntry[] selected = SelectedFiles.ConvertToArray(e => e.FileSystemEntry);
        foreach (IFileSystemEntry entry in selected)
            if (!fs.ArchiveManager.IsArchived(entry.PathToEntry))
            {
                ShowError($"Entry \"{entry.Name}\" is not an archive.");
                return;
            }

        List<Task<IResult>> tasks = selected
            .Select(e =>
                _dialogService.BackgroundDialogAsync<IResult>(
                    "Extracting archive",
                    (r, ct) => fs.ArchiveManager.ExtractArchiveAsync(e.PathToEntry, cd, r, ct)
                )
            )
            .ToList();

        foreach (Task<IResult> task in tasks)
            ShowIfError(await task);

        HardReload();
    }

    private async Task CopyPathAsync(FileSystemEntryViewModel? entry) =>
        ShowIfError(
            await ClipboardManager.CopyPathToFileAsync(
                entry is null ? CurrentLocation.Path : entry.PathToEntry
            )
        );

    private async Task CutAsync()
    {
        if (SelectedFiles.Count <= 0)
            return;

        IResult result = await ClipboardManager.CutAsync(
            SelectedFiles.ConvertToArray(entry => entry.FileSystemEntry),
            CurrentLocation
        );
        ShowIfError(result);
    }

    private async Task CopyAsync()
    {
        if (SelectedFiles.Count <= 0)
            return;

        IResult result = await ClipboardManager.CopyAsync(
            SelectedFiles.ConvertToArray(entry => entry.FileSystemEntry),
            CurrentLocation
        );
        ShowIfError(result);
    }

    private async Task PasteAsync()
    {
        ValueResult<IUndoableFileOperation?> r = await _dialogService.BackgroundDialogAsync(
            "Pasting...",
            (r, ct) => ClipboardManager.PasteAsync(CurrentLocation, r, ct)
        );

        ShowIfError(r);
        if (r is { IsOk: true, Value: IUndoableFileOperation operation })
            _undoRedoHistory.AddNewNode(operation);

        HardReload();
    }

    private void CreateShortcut(FileSystemEntryViewModel entry)
    {
        IFileSystem fs = CurrentLocation.FileSystem;

        IResult result = entry.IsDirectory
            ? fs.ShellHandler.CreateDirectoryLink(entry.PathToEntry)
            : fs.ShellHandler.CreateFileLink(entry.PathToEntry);

        ShowIfError(result);
        HardReload();
    }

    private void ShowProperties(FileSystemEntryViewModel entry) =>
        ShowIfError(CurrentLocation.FileSystem.FileProperties.ShowFileProperties(entry));
    
    private Task RenameAsync(string newName)
    {
        newName = newName.Trim();

        if (SelectedFiles.Count == 1)
            return RenameOneAsync(newName);
        if (SelectedFiles.Count > 1)
            return RenameMultipleAsync(newName);

        return Task.CompletedTask;
    }
    
    private async Task RenameOneAsync(string newName)
    {
        Location current = CurrentLocation;
        IFileSystem fs = current.FileSystem;
        IPathTools pathTools = current.PathTools();

        FileSystemEntryViewModel? entry = SelectedFiles.FirstOrDefault();
        if (entry is null || string.Equals(newName, entry.Name, StringComparison.Ordinal))
            return;

        RenameOne op = new(pathTools, fs.FileIoHandler, entry.FileSystemEntry, newName);

        IResult result = await _dialogService.BackgroundDialogAsync(
            $"Renaming {entry.Name}",
            op.InvokeAsync
        );
        if (result.IsOk)
        {
            _undoRedoHistory.AddNewNode(op);
            await WaitForHardReloadAsync();

            FileSystemEntryViewModel? newEntry = FileEntries.FirstOrDefault(e =>
                pathTools.NamesAreEqual(e.Name, newName)
            );
            if (newEntry is not null)
                SelectedFiles.Add(newEntry);
        }

        ShowIfError(result);
    }

    private async Task RenameMultipleAsync(string namingPattern)
    {
        Location current = CurrentLocation;
        IFileSystem fs = current.FileSystem;
        IPathTools pathTools = current.PathTools();

        IFileSystemEntry[] entries = SelectedFiles.ConvertToArray(entry => entry.FileSystemEntry);
        int dirCount = entries.OfType<DirectoryEntry>().Count();
        if (dirCount != 0 && dirCount != entries.Length)
        {
            ShowError("Selected entries are not of the same type.");
            return;
        }

        string[] availableNames = FileNameGenerator.GetAvailableNames(
            fs.FileInfoProvider,
            entries,
            namingPattern
        );
        RenameMultiple op = new(pathTools, fs.FileIoHandler, entries, availableNames);
        IResult result = await _dialogService.BackgroundDialogAsync(
            "Renaming multiple files",
            op.InvokeAsync
        );
        if (result.IsOk)
        {
            _undoRedoHistory.AddNewNode(op);
        }

        ShowIfError(result);
        HardReload();
    }

    private async Task MoveToTrashAsync()
    {
        IFileSystem fs = CurrentLocation.FileSystem;

        IFileSystemEntry[] entries = SelectedFiles.ConvertToArray(entry => entry.FileSystemEntry);
        MoveFilesToTrash op = new(fs.BinInteraction, fs.FileIoHandler, entries);

        IResult result = await _dialogService.BackgroundDialogAsync(
            "Moving to Trash",
            op.InvokeAsync
        );
        if (result.IsOk)
            _undoRedoHistory.AddNewNode(op);

        ShowIfError(result);
        HardReload();
    }

    private async Task FlattenFolderAsync(FileSystemEntryViewModel entry)
    {
        IFileSystem fs = CurrentLocation.FileSystem;

        if (!entry.IsDirectory)
        {
            ShowError($"Cannot flatten a file: \"{entry.Name}\".");
            return;
        }

        FlattenFolder op = new(fs.FileIoHandler, fs.FileInfoProvider, entry.PathToEntry);
        IResult result = await _dialogService.BackgroundDialogAsync(
            $"Flattening \"{entry.Name}\"",
            op.InvokeAsync
        );
        if (result.IsOk)
            _undoRedoHistory.AddNewNode(op);

        ShowIfError(result);
        HardReload();
    }

    private async Task Delete()
    {
        IFileSystem fs = CurrentLocation.FileSystem;
        IFileSystemEntry[] entries = SelectedFiles.ConvertToArray(e => e.FileSystemEntry);

        DeleteFiles op = new(fs.FileIoHandler, entries);
        IResult result = await _dialogService.BackgroundDialogAsync(
            "Deleting files",
            op.InvokeAsync
        );

        ShowIfError(result);
        HardReload();
    }

    private Task SetSortBy(SortBy sortBy)
    {
        AsterSettings.SortReversed =
            AsterSettings.SortingMode == sortBy && !AsterSettings.SortReversed;

        AsterSettings.SortingMode = sortBy;
        HardReload();
        return Task.CompletedTask;
    }

    private async Task UndoAsync()
    {
        if (_undoRedoHistory.IsTail())
            _undoRedoHistory.MoveToPrevious();

        if (_undoRedoHistory.IsHead())
            return;

        IUndoableFileOperation op = _undoRedoHistory.Current ?? throw new UnreachableException();

        IResult result = await _dialogService.BackgroundDialogAsync(
            "Undoing Operation",
            op.UndoAsync
        );
        if (result.IsOk)
        {
            _undoRedoHistory.MoveToPrevious();
            HardReload();
        }
        else
        {
            if (AsterSettings.ShowUndoRedoErrorDialogs)
                ShowIfError(result);

            _undoRedoHistory.RemoveCurrent(true);
        }
    }

    private async Task RedoAsync()
    {
        _undoRedoHistory.MoveToNext();
        if (_undoRedoHistory.Current is null)
            return;

        IUndoableFileOperation op = _undoRedoHistory.Current;
        IResult result = await _dialogService.BackgroundDialogAsync(
            "Redoing Operation",
            op.InvokeAsync
        );
        if (result.IsOk)
            HardReload();
        else
        {
            if (AsterSettings.ShowUndoRedoErrorDialogs)
                ShowIfError(result);

            _undoRedoHistory.RemoveCurrent(true);
        }
    }

    private void SelectAll()
    {
        SelectedFiles.Clear();
        foreach (FileSystemEntryViewModel entry in FileEntries)
            SelectedFiles.Add(entry);
    }

    private void SelectNone() => SelectedFiles.Clear();

    private void InvertSelection()
    {
        HashSet<string> oldSelectionNames = SelectedFiles.Select(entry => entry.Name).ToHashSet();

        SelectedFiles.Clear();
        foreach (FileSystemEntryViewModel entry in FileEntries)
        {
            if (!oldSelectionNames.Contains(entry.Name))
                SelectedFiles.Add(entry);
        }
    }
}

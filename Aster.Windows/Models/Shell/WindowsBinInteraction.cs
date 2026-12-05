using System;
using System.Runtime.InteropServices;
using Aster.Core.Models;
using Microsoft.VisualBasic.FileIO;

namespace Aster.Windows.Models.Shell;

public class WindowsBinInteraction : IBinInteraction
{
    private const int BinFolderId = 10;
    private const string DeletedFromProperty = "System.Recycle.DeletedFrom";
    private const string RestoreVerb = "ESTORE";

    private readonly StaWorkerSync _workerSync = new("Bin worker thread");

    public IResult RestoreFile(string originalFilePath) =>
        _workerSync.Invoke(() => RestoreInternal(originalFilePath));

    public IResult RestoreDir(string originalDirPath) =>
        _workerSync.Invoke(() => RestoreInternal(originalDirPath));

    private static SimpleResult RestoreInternal(string originalPath)
    {
        Type? shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType == null)
            return SimpleResult.Error("Shell.Application COM object is not available.");

        dynamic? shell = Activator.CreateInstance(shellType);
        if (shell == null)
            return SimpleResult.Error("Failed to create Shell.Application instance.");

        dynamic? bin = null;
        SimpleResult result = SimpleResult.Error($"Entry: \"{originalPath}\" not found.");

        try
        {
            bin = shell.NameSpace(BinFolderId);
            if (bin == null)
                return SimpleResult.Error("Failed to access Recycle Bin.");

            foreach (dynamic item in bin.Items())
            {
                try
                {
                    if (
                        TryGetOriginalPath(item, out string? itemOriginalPath)
                        && LocalPathTools.PathsAreEqual(itemOriginalPath, originalPath)
                    )
                    {
                        DoVerb(item, RestoreVerb);
                        result = SimpleResult.Ok();
                        break;
                    }
                }
                finally
                {
                    Marshal.FinalReleaseComObject(item);
                }
            }
        }
        catch (Exception ex)
        {
            result = SimpleResult.Error(ex.Message);
        }
        finally
        {
            if (bin != null)
                Marshal.FinalReleaseComObject(bin);
            Marshal.FinalReleaseComObject(shell);
        }

        return result;
    }
    
    private static bool TryGetOriginalPath(dynamic item, out string? originalPath)
    {
        originalPath = null;
        try
        {
            dynamic comItem = item;
            string? deletedFrom = comItem.ExtendedProperty(DeletedFromProperty) as string;
            if (string.IsNullOrWhiteSpace(deletedFrom) || string.IsNullOrWhiteSpace(item.Name))
                return false;

            originalPath = LocalPathTools.NormalizePath(
                LocalPathTools.Combine(deletedFrom, item.Name)
            );
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void DoVerb(dynamic item, string verb)
    {
        foreach (dynamic verbObject in item.Verbs())
            if (verbObject.Name.Contains(verb, StringComparison.CurrentCultureIgnoreCase))
            {
                verbObject.DoIt();
                return;
            }
    }

    public IResult MoveFileToTrash(string filePath)
    {
        try
        {
            FileSystem.DeleteFile(
                filePath,
                UIOption.OnlyErrorDialogs,
                RecycleOption.SendToRecycleBin,
                UICancelOption.ThrowException
            );
            return SimpleResult.Ok();
        }
        catch (Exception ex)
        {
            return SimpleResult.Error(ex.Message);
        }
    }

    public IResult MoveDirToTrash(string dirPath)
    {
        try
        {
            FileSystem.DeleteDirectory(
                dirPath,
                UIOption.OnlyErrorDialogs,
                RecycleOption.SendToRecycleBin,
                UICancelOption.ThrowException
            );
            return SimpleResult.Ok();
        }
        catch (Exception ex)
        {
            return SimpleResult.Error(ex.Message);
        }
    }

    public void Dispose() => _workerSync.Dispose();
}

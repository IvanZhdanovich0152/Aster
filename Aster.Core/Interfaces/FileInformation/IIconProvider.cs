using System;
using System.Threading.Tasks;
using Aster.Core.Models;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Aster.Core.Interfaces.FileInformation;

public interface IIconProvider : IDisposable
{ 
    public Task<Bitmap> GetFileIconAsync(string filePath);

    public Task<Bitmap> GetDirectoryIconAsync(string dirPath);

    public Task<Bitmap> GetDriveIconAsync(DriveEntryInfo driveEntryInfo);
}


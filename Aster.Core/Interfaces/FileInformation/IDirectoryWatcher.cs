using System;
using System.Threading;
using System.Threading.Tasks;
using Aster.Core.Models;
using Aster.Core.Models.FileInformation;

namespace Aster.Core.Interfaces.FileInformation;

public interface IDirectoryWatcher
{
    event Func<FileSystemEvent, Task>? ChangeDetected;

    Task<IResult> StartAsync(
        TimeSpan pollingInterval,
        bool syncHidden,
        CancellationToken token
    );
}

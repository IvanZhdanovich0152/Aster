using System.Threading;
using System.Threading.Tasks;
using Aster.Core.Services.Dialogs;

namespace Aster.Core.Interfaces.FileOperations;

public interface IFileOperation
{
    Task<IResult> InvokeAsync(ProgressReporter reporter, CancellationToken ct);
}

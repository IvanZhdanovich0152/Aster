using System.Threading;
using System.Threading.Tasks;
using Aster.Core.Services.Dialogs;

namespace Aster.Core.Interfaces.FileOperations;

public interface IUndoableFileOperation : IFileOperation
{
    Task<IResult> UndoAsync(ProgressReporter reporter, CancellationToken ct);
}

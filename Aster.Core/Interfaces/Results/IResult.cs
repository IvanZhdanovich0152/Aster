using System.Collections.Generic;

namespace Aster.Core.Interfaces.Results;

public interface IResult
{
    bool IsOk { get; }

    IEnumerable<string> Errors { get; }
}

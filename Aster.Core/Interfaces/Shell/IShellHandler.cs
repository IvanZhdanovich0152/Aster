using System.Threading.Tasks;

namespace Aster.Core.Interfaces.Shell;

public interface IShellHandler
{
    IResult CreateFileLink(string filePath);

    IResult CreateDirectoryLink(string dirPath);

    ValueResult<string> ExecuteCommand(string programName, params string[] args);

    Task<ValueResult<string>> ExecuteCommandAsync(string programName, params string[] args);
}

public interface ILocalShellHandler : IShellHandler
{
    IResult OpenTerminalAt(string dirPath);

    IResult OpenFile(string filePath);

    IResult OpenInNotepad(string filePath);
}

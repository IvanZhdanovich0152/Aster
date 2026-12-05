namespace Aster.Linux.Interfaces.Shell;

public interface IShellCommandHandler : ILocalShellHandler
{
    ValueResult<string> ExecuteShellCommand(string shellCommand, params string[] args);
}

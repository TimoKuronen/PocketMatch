using System.Threading;
using Cysharp.Threading.Tasks;

namespace PocketMatch.Game.Commands
{
    public interface ICommand
    {
        UniTask ExecuteAsync(CancellationToken cancellationToken);
    }
}

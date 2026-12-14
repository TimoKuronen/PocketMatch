using System.Threading;
using Cysharp.Threading.Tasks;

public interface ICommand
{
    UniTask ExecuteAsync(CancellationToken cancellationToken);
}
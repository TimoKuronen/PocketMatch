
namespace PocketMatch.Game
{
    /// <summary>Carries the level picked in one scene into the play scene that loads next.</summary>
    public interface ILevelRequest
    {
        void Request(int zeroBasedIndex);

        /// <summary>Returns the requested level, if any, and forgets it.</summary>
        int? Consume();
    }
}

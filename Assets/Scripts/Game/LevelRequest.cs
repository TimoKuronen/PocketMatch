
namespace PocketMatch.Game
{
    public class LevelRequest : ILevelRequest
    {
        private int? requested;

        public void Request(int zeroBasedIndex)
        {
            requested = zeroBasedIndex;
        }

        public int? Consume()
        {
            var index = requested;
            requested = null;
            return index;
        }
    }
}

using System.Collections.Generic;

namespace PocketMatch.Game.Rules
{
    /// <summary>
    /// What is left to clear in one attempt at a level: which destroyed tiles count toward the goals, and when all
    /// goals are met. Holds its own counts, so the level asset is only read.
    /// </summary>
    public class LevelObjectives
    {
        private readonly List<TileMatch> colorGoals = new();

        public IReadOnlyList<TileMatch> ColorGoals => colorGoals;
        public int DestroyablesRemaining { get; private set; }

        public LevelObjectives(VictoryConditions conditions)
        {
            DestroyablesRemaining = conditions.DestroyableTileCount;

            if (conditions.RequiredColorMatchCount == null)
                return;

            foreach (var goal in conditions.RequiredColorMatchCount)
                colorGoals.Add(new TileMatch { TileColor = goal.TileColor, TileCount = goal.TileCount });
        }

        public bool AreMet
        {
            get
            {
                foreach (var goal in colorGoals)
                {
                    if (goal.TileCount > 0)
                        return false;
                }

                return DestroyablesRemaining <= 0;
            }
        }

        /// <summary>
        /// Counts one cleared tile. A destroyable counts only toward the destroyable goal; any other tile counts
        /// toward the color goal of its type, which never drops below zero.
        /// </summary>
        public void RegisterTileDestroyed(TileData tile)
        {
            if (tile.State == TileState.Destroyable)
            {
                DestroyablesRemaining--;
                return;
            }

            foreach (var goal in colorGoals)
            {
                if (tile.Type == goal.TileColor && goal.TileCount > 0)
                    goal.TileCount--;
            }
        }
    }
}

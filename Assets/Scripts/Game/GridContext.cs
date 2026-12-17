using System;
using System.Collections.Generic;
using UnityEngine;
using PocketMatch.Game.Commands;
using PocketMatch.Game.Effects;
using PocketMatch.Game.Rules;
using PocketMatch.Game.TilePowers;
using PocketMatch.UI.Views;

namespace PocketMatch.Game
{
    /// <summary>The live board as commands and tile powers see it.</summary>
    public class GridContext
    {
        private readonly Dictionary<Vector2Int, Vector3> cachedPositions = new();

        public TileData[,] Data { get; }
        public TileView[,] Views { get; }
        public int Width { get; }
        public int Height { get; }
        public TilePoolManager Pool { get; }
        public CommandInvoker CommandInvoker { get; }
        public IBoardTiming Timing { get; }
        public Func<Vector2Int, Vector2> ToUiPosition { get; }
        public IEffectService EffectService { get; }
        public PowerVfxSettings PowerVfxSettings { get; }
        public IBoardShaker Shaker { get; }

        public event Action<TileData> TileDestroyed;
        public event Action BatchDestroyed;
        public event Action<TileData> SpecialTileTriggered;

        public GridContext(
            TileData[,] data,
            TileView[,] views,
            TilePoolManager pool,
            CommandInvoker invoker,
            IBoardTiming timing,
            Func<Vector2Int, Vector2> toUiPosition,
            IEffectService effectService = null,
            PowerVfxSettings powerVfxSettings = null,
            IBoardShaker shaker = null)
        {
            Data = data;
            Views = views;
            Width = data.GetLength(0);
            Height = data.GetLength(1);
            Pool = pool;
            CommandInvoker = invoker;
            Timing = timing;
            ToUiPosition = toUiPosition;
            EffectService = effectService;
            PowerVfxSettings = powerVfxSettings;
            Shaker = shaker;
        }

        public bool IsInside(Vector2Int pos)
        {
            return GridHelperMethods.IsInBounds(Width, Height, pos);
        }

        public void RaiseTileDestroyed(TileData tile) => TileDestroyed?.Invoke(tile);

        public void RaiseBatchDestroyed() => BatchDestroyed?.Invoke();

        public void TriggerPower(TileData tile, TileType matchedWithTile, Vector3? cachedWorldPosition = null)
        {
            if (tile == null || tile.Power == TilePower.None)
                return;

            var behavior = TilePowerFactory.Get(tile.Power);

            if (cachedWorldPosition.HasValue && !cachedPositions.ContainsKey(tile.GridPosition))
                cachedPositions[tile.GridPosition] = cachedWorldPosition.Value;

            behavior?.Apply(tile.GridPosition, this, matchedWithTile);

            if (cachedWorldPosition.HasValue)
                cachedPositions.Remove(tile.GridPosition);

            SpecialTileTriggered?.Invoke(tile);
            tile.Power = TilePower.None;
        }

        public void TriggerTilePower(Vector2Int pos, TileType matchedWithTile)
        {
            if (!IsInside(pos))
                return;

            TriggerPower(Data[pos.x, pos.y], matchedWithTile);
        }

        public List<Vector2Int> ResolveDamageTargets(IEnumerable<Vector2Int> positions, int damage)
        {
            var toDestroy = new List<Vector2Int>();

            foreach (var pos in positions)
            {
                if (!IsInside(pos))
                    continue;

                var data = Data[pos.x, pos.y];

                if (data == null)
                    continue;

                if (data is IDamageableTile damageable)
                {
                    damageable.TakeDamage(damage);

                    if (damageable.IsDestroyed)
                        toDestroy.Add(pos);
                }
                else
                {
                    toDestroy.Add(pos);
                }
            }

            return toDestroy;
        }

        public void DamageTiles(IEnumerable<Vector2Int> positions, int damage, bool isFromPowerTile = false)
        {
            var toDestroy = ResolveDamageTargets(positions, damage);

            if (toDestroy.Count > 0)
                CommandInvoker.AddCommand(new DestroyCommand(toDestroy, this, isFromPowerTile));
        }

        public void EnqueueStaggeredDestroy(
            IReadOnlyList<Vector2Int> targets,
            Vector2Int origin,
            StaggerOrderUtility.LineAxis? lineAxis)
        {
            if (targets == null || targets.Count == 0)
                return;

            var uniqueTargets = new List<Vector2Int>();
            var seen = new HashSet<Vector2Int>();
            foreach (var pos in targets)
            {
                if (seen.Add(pos))
                    uniqueTargets.Add(pos);
            }

            List<List<Vector2Int>> waves = lineAxis.HasValue
                ? StaggerOrderUtility.BuildLineWaves(uniqueTargets, origin, lineAxis.Value)
                : StaggerOrderUtility.BuildRainbowWaves(uniqueTargets, origin);

            if (waves.Count == 0)
                return;

            CommandInvoker.AddCommand(new StaggeredDestroyCommand(waves, this, StaggerTimingFor(lineAxis.HasValue)));
        }

        public Vector3 GetWorldPosition(Vector2Int gridPos)
        {
            if (cachedPositions.TryGetValue(gridPos, out Vector3 cachedPos))
                return cachedPos;

            var view = Views[gridPos.x, gridPos.y];
            if (view != null && view.RectTransform != null)
            {
                var corners = new Vector3[4];
                view.RectTransform.GetWorldCorners(corners);

                return new Vector3(
                    (corners[0].x + corners[2].x) / 2f,
                    (corners[0].y + corners[2].y) / 2f,
                    0f);
            }

            Vector2 uiPos = ToUiPosition(gridPos);
            return new Vector3(uiPos.x, uiPos.y, 0f);
        }

        private StaggerTiming StaggerTimingFor(bool isLine)
        {
            var settings = PowerVfxSettings;
            if (settings == null)
                return new StaggerTiming(isLine ? 0.25f : 0.5f, isLine ? 0.2f : 0.4f, 0.85f, 1f);

            return new StaggerTiming(
                isLine ? settings.lineSpreadDuration : settings.spreadDuration,
                isLine ? settings.lineDestroyDuration : settings.destroyDuration,
                settings.scaleJitterMin,
                settings.scaleJitterMax);
        }
    }
}

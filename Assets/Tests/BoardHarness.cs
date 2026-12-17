using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using PocketMatch.Game.Commands;
using PocketMatch.Game.Rules;
using PocketMatch.Game;
using PocketMatch.UI.Views;

namespace PocketMatch.Tests
{
    /// <summary>Completes every wait at once, so board commands run synchronously.</summary>
    public class InstantBoardTiming : IBoardTiming
    {
        public UniTask DelayAsync(float seconds, CancellationToken cancellationToken) => Complete(cancellationToken);
        public UniTask NextFrameAsync(CancellationToken cancellationToken) => Complete(cancellationToken);
        public UniTask WaitForTilesAsync(TileView[,] views, CancellationToken cancellationToken) => Complete(cancellationToken);

        private static UniTask Complete(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return UniTask.CompletedTask;
        }
    }

    /// <summary>
    /// A real board (data, views, pool, command queue, resolver) built from rows listed from y = 0:
    /// R, B, G are normal tiles, # is blocked, 1 is a destroyable with one hit point, . is empty.
    /// Refilled tiles cycle through colors that the rows never use.
    /// </summary>
    public class BoardHarness : IDisposable
    {
        private static readonly TileType[] RefillTypes = { TileType.Yellow, TileType.Purple, TileType.Special };

        public readonly TileData[,] Data;
        public readonly TileView[,] Views;
        public readonly int Width;
        public readonly int Height;
        public readonly CommandInvoker Invoker;
        public readonly GridContext Context;
        public readonly MatchResolver Resolver;
        public readonly List<TileData> Destroyed = new();
        public readonly List<TileData> CreatedPowerTiles = new();

        private readonly GameObject root;
        private readonly TileIconCollection icons;
        private readonly CancellationTokenSource cancellation = new();
        private int refillCount;

        public BoardHarness(params string[] rows)
        {
            Width = rows[0].Length;
            Height = rows.Length;
            Data = new TileData[Width, Height];
            Views = new TileView[Width, Height];

            root = new GameObject("BoardHarness", typeof(RectTransform));
            icons = CreateIcons();
            var prefab = CreatePrefab();
            var pool = new TilePoolManager(prefab, prefab, prefab, root.transform, null);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    var data = CreateData(rows[y][x], new Vector2Int(x, y));
                    Data[x, y] = data;

                    if (data.State == TileState.Empty)
                        continue;

                    Views[x, y] = pool.GetForState(data.State);
                    Views[x, y].Init(data);
                }
            }

            Invoker = new CommandInvoker(cancellation.Token);
            Context = new GridContext(Data, Views, pool, Invoker, new InstantBoardTiming(), pos => new Vector2(pos.x, pos.y));
            Context.TileDestroyed += Destroyed.Add;
            Resolver = new MatchResolver(Context, new MatchFinder(Width, Height), NextRefillType);
            Resolver.PowerTileCreated += CreatedPowerTiles.Add;
        }

        public CancellationToken Token => cancellation.Token;

        public TileType NextRefillType() => RefillTypes[refillCount++ % RefillTypes.Length];

        public void Cancel() => cancellation.Cancel();

        public void Resolve(Vector2Int? movedTile = null)
        {
            Run(Resolver.ResolveAsync(movedTile, Token));
        }

        public static void Run(UniTask task)
        {
            Assert.AreNotEqual(UniTaskStatus.Pending, task.Status, "The board did not finish synchronously");
            task.GetAwaiter().GetResult();
        }

        public void Dispose()
        {
            DG.Tweening.DOTween.KillAll();
            cancellation.Dispose();
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(icons);
        }

        private static TileData CreateData(char symbol, Vector2Int pos)
        {
            return symbol switch
            {
                '#' => new TileData(TileType.Red, pos, TilePower.None, TileState.Blocked),
                '1' => new DestroyableTileData(pos, 1),
                '.' => GridHelperMethods.CreateEmptyTile(pos),
                'B' => new TileData(TileType.Blue, pos),
                'G' => new TileData(TileType.Green, pos),
                _ => new TileData(TileType.Red, pos)
            };
        }

        private TileView CreatePrefab()
        {
            var prefab = new GameObject("TilePrefab", typeof(RectTransform), typeof(Image), typeof(TileView));
            prefab.transform.SetParent(root.transform, false);

            var view = prefab.GetComponent<TileView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("image").objectReferenceValue = prefab.GetComponent<Image>();
            serialized.FindProperty("icons").objectReferenceValue = icons;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static TileIconCollection CreateIcons()
        {
            var entries = new List<MatchedTileIcon>();
            foreach (TileType type in Enum.GetValues(typeof(TileType)))
            {
                foreach (TileState state in Enum.GetValues(typeof(TileState)))
                    entries.Add(new MatchedTileIcon { TileType = type, TileState = state });
            }

            foreach (TilePower power in Enum.GetValues(typeof(TilePower)))
                entries.Add(new MatchedTileIcon { TilePower = power });

            var collection = ScriptableObject.CreateInstance<TileIconCollection>();
            collection.TileIcons = entries.ToArray();
            return collection;
        }
    }
}

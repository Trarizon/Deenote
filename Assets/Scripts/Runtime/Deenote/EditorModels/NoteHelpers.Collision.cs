using Deenote.Core;
using Deenote.Core.Helpers;
using Deenote.CoreB;
using Deenote.EditorModels.Comparisons;
using Deenote.Entities;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Deenote.EditorModels
{
    public static partial class NoteHelpers
    {
        private const float NoteTimeCollisionThreshold = 0.001f;
        private const float NotePositionCollisionThreshold = 0.01f;

        private static bool IsTimeCollided(float left, float right)
            => Mathf.Abs(right - left) <= NoteTimeCollisionThreshold;

        private static bool IsPositionCollided(float left, float right)
            => Mathf.Abs(right - left) <= NotePositionCollisionThreshold;

        internal static void InitializeCollision(ChartEditorModel chart)
        {
            var notes = chart.StageNotes;
            for (int i = 0; i < notes.Count; i++) {
                if (notes[i] is not NoteEditorModel note)
                    continue;

                for (int j = i + 1; j < notes.Count; j++) {
                    if (notes[j] is not NoteEditorModel noteCmp)
                        continue;
                    if (!IsTimeCollided(note.Time, noteCmp.Time))
                        break;
                    if (IsPositionCollided(note.Position, noteCmp.Position)) {
                        note.CollisionCount++;
                        noteCmp.CollisionCount++;
                    }
                }
            }
        }

        private static void Collide<T, TFilterState>(ReadOnlySpan<T> notes, NoteCoord coord, List<T> destination, TFilterState filterState, Func<T, TFilterState, bool>? filter)
            where T : class, IStageLocatable
        {
            Asserts.InOrder(notes, ModelComparers.NoteTime);

            var index = notes.BinarySearch(new NoteTimeComparable(coord.Time));
            if (index < 0)
                index = ~index;

            for (int i = index; i < notes.Length; i++) {
                var cmp = notes[i];
                if (filter?.Invoke(cmp, filterState) is false)
                    continue;

                if (!IsTimeCollided(coord.Time, cmp.Time))
                    break;
                if (IsPositionCollided(coord.Position, cmp.Position))
                    destination.Add(cmp);
            }

            for (int i = index - 1; i >= 0; i--) {
                var cmp = notes[i];
                if (filter?.Invoke(cmp, filterState) is false)
                    continue;

                if (!IsTimeCollided(coord.Time, cmp.Time))
                    break;
                if (IsPositionCollided(coord.Position, cmp.Position))
                    destination.Add(cmp);
            }
        }

        private static void Collide<T>(ReadOnlySpan<T> notes, NoteCoord coord, List<T> destination, Func<T, bool>? filter = null)
            where T : class, IStageLocatable
        {
            if (filter is null)
                Collide(notes, coord, destination, default(object), null);
            else
                Collide(notes, coord, destination, filter, static (n, f) => f(n));
        }

        internal static void UpdateCollisionPreAdding(ChartEditorModel chart, NoteEditorModel note)
        {
            using var p_ = ListPool<NoteEditorModel>.Get(out var list);
            Collide(chart.Notes.AsSpan(), note.PositionCoord, list);
            foreach (var collision in list) {
                collision.CollisionCount++;
            }
            note.CollisionCount += list.Count;
        }

        internal static void UpdateCollisionsPostRemoving(ChartEditorModel chart, NoteEditorModel note)
        {
            using var p_ = ListPool<NoteEditorModel>.Get(out var list);
            Collide(chart.Notes.AsSpan(), note.PositionCoord, list);
            foreach (var collision in list) {
                collision.CollisionCount--;
            }
            note.CollisionCount -= list.Count;
        }

        internal static void UpdateCollisionPreMoving(ChartEditorModel chart, NoteEditorModel note)
        {
            using var p_ = ListPool<NoteEditorModel>.Get(out var list);
            Collide(chart.Notes.AsSpan(), note.PositionCoord, list, note, static (n, cmp) => n != cmp);
            foreach (var collision in list) {
                collision.CollisionCount--;
            }
            note.CollisionCount -= list.Count;
        }

        internal static void UpdateCollisionPostMoving(ChartEditorModel chart, NoteEditorModel note)
        {
            using var p_ = ListPool<NoteEditorModel>.Get(out var list);
            Collide(chart.Notes.AsSpan(), note.PositionCoord, list, note, static (n, cmp) => n != cmp);
            foreach (var collision in list) {
                collision.CollisionCount++;
            }
            note.CollisionCount += list.Count;
        }
    }
}

using CommunityToolkit.Diagnostics;
using Deenote.Core;
using Deenote.EditorModels.Comparisons;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Deenote.EditorModels
{
    public enum OriginalLinkHandling
    {
        Ignore,
        /// <summary>
        /// Split the original link into two parts.
        /// </summary>
        Split,
        /// <summary>
        /// Preserve the original link, or switch 2 links.
        /// </summary>
        Preserve,
    }

    public static partial class NoteHelpers
    {
        public static void ReorderLink<T>(T node)
            where T : class, INoteLinkMutable<T>, IStageLocatable
        {
            var curr = node;
            var prev = curr.PrevLink;
            while (prev is not null && ModelComparers.TimeUnique.Compare(prev, node) < 0) {
                curr = prev;
                prev = curr.PrevLink;
            }

            // Node should move backward
            if (curr != node) {
                Debug.Assert(node.PrevLink is not null);
                node.PrevLink!.NextLink = node.NextLink;
                if (node.NextLink is not null) {
                    node.NextLink.PrevLink = node.PrevLink;
                }

                node.NextLink = curr;
                node.PrevLink = prev;
                curr.PrevLink = node;
                if (prev is not null) {
                    prev.NextLink = node;
                }
                return;
            }

            var next = curr.NextLink;
            while (next is not null && ModelComparers.TimeUnique.Compare(node, next) < 0) {
                curr = next;
                next = curr.NextLink;
            }

            // Node should move forward
            if (curr != node) {
                Debug.Assert(node.NextLink is not null);
                node.NextLink!.PrevLink = node.PrevLink;
                if (node.PrevLink is not null) {
                    node.PrevLink.NextLink = node.NextLink;
                }
                node.PrevLink = curr;
                curr.NextLink = node;
                node.NextLink = next;
                if (next is not null) {
                    next.PrevLink = node;
                }
            }

            AssertLinkOrder(node);
        }

        private static void LinkImpl<T>(T? prev, T? next, OriginalLinkHandling handling)
            where T : class, INoteLinkMutable<T>
        {
            switch (prev, next) {
                case (null, null):
                    return;
                case (null, _):
                    if (next.PrevLink is not null) {
                        if (handling is OriginalLinkHandling.Ignore)
                            ThrowHelper.ThrowInvalidOperationException("Link operation will cause an invalid status of link chain.");
                        else
                            next.PrevLink.NextLink = null;
                    }
                    next.PrevLink = prev;
                    return;
                case (_, null):
                    if (prev.NextLink is not null) {
                        if (handling is OriginalLinkHandling.Ignore)
                            ThrowHelper.ThrowInvalidOperationException("Link operation will cause an invalid status of link chain.");
                        else
                            prev.NextLink.PrevLink = null;
                    }
                    prev.NextLink = next;
                    return;
            }

            switch (handling) {
                case OriginalLinkHandling.Ignore:
                    if (prev.NextLink is not null || next.PrevLink is not null) {
                        ThrowHelper.ThrowInvalidOperationException("Link operation will cause an invalid status of link chain.");
                    }
                    break;
                case OriginalLinkHandling.Split:
                    if (prev.NextLink is not null) {
                        prev.NextLink.PrevLink = null;
                    }
                    if (next.PrevLink is not null) {
                        next.PrevLink.NextLink = null;
                    }
                    break;
                case OriginalLinkHandling.Preserve:
                    if (prev.NextLink is not null) {
                        prev.NextLink.PrevLink = next.PrevLink;
                    }
                    if (next.PrevLink is not null) {
                        next.PrevLink.NextLink = prev.NextLink;
                    }
                    break;
            }
            if (prev == next) {
                prev.NextLink = null;
                next.PrevLink = null;
            }
            else {
                prev.NextLink = next;
                next.PrevLink = prev;
            }
        }

        /// <summary>
        /// Unlink the note from its original link chain.
        /// For <see cref="OriginalLinkHandling.Split"/>, the original link will be split into two parts.
        /// For <see cref="OriginalLinkHandling.Preserve"/>, the original link will be remained.
        /// </summary>
        public static void Unlink<T>(T note, OriginalLinkHandling handling = OriginalLinkHandling.Ignore)
            where T : class, INoteLinkMutable<T>
            => LinkImpl(note, note, handling);

        /// <summary>
        /// Link the prev note to the next note.
        /// For <see cref="OriginalLinkHandling.Split"/>, the original link will be cut.
        /// For <see cref="OriginalLinkHandling.Preserve"/>, the original prev.Next will be linked to original next.Prev.
        /// </summary>
        public static void Link<T>(T? prev, T? next, OriginalLinkHandling handling = OriginalLinkHandling.Ignore)
            where T : class, INoteLinkMutable<T>
            => LinkImpl(prev, next, handling);

        /// <summary>
        /// Link the notes in the span.
        /// For <see cref="OriginalLinkHandling.Split"/>, the original link will be cut into many parts.
        /// For <see cref="OriginalLinkHandling.Preserve"/>, the notes are taken from original links, and the original link will be remained.
        /// </summary>
        public static void Link<T>(ReadOnlySpan<T> notes, OriginalLinkHandling handling = OriginalLinkHandling.Ignore)
            where T : class, INoteLinkMutable<T>
        {
            T? prev;
            switch (handling) {
                case OriginalLinkHandling.Ignore:
                    if (notes.Length <= 1)
                        return;
                    if (HasInvalidStatusForIgnoringLink(notes))
                        ThrowHelper.ThrowInvalidOperationException("Link operation will cause an invalid status of link chain.");

                    static bool HasInvalidStatusForIgnoringLink(ReadOnlySpan<T> notes)
                    {
                        if (notes[0].NextLink is not null || notes[^1].PrevLink is not null)
                            return true;
                        foreach (var note in notes[1..^1]) {
                            if (note.NextLink is not null || note.PrevLink is not null)
                                return true;
                        }
                        return false;
                    }
                    break;
                case OriginalLinkHandling.Split:
                    if (notes.IsEmpty)
                        return;
                    prev = notes[0];
                    if (prev.PrevLink is not null)
                        prev.PrevLink.NextLink = null;
                    prev.PrevLink = null;
                    foreach (var note in notes[1..]) {
                        if (prev.NextLink is not null)
                            prev.NextLink.PrevLink = null;
                        if (note.PrevLink is not null)
                            note.PrevLink.NextLink = null;
                        prev.NextLink = note;
                        note.PrevLink = prev;
                        prev = note;
                    }
                    if (prev.NextLink is not null)
                        prev.NextLink.PrevLink = null;
                    prev.NextLink = null;
                    break;
                case OriginalLinkHandling.Preserve:
                    if (notes.IsEmpty)
                        return;
                    prev = notes[0];
                    if (prev.PrevLink is not null)
                        prev.PrevLink.NextLink = prev.NextLink;
                    if (prev.NextLink is not null)
                        prev.NextLink.PrevLink = prev.PrevLink;
                    prev.PrevLink = null;

                    foreach (var note in notes[1..]) {
                        if (note.PrevLink is not null)
                            note.PrevLink.NextLink = note.NextLink;
                        if (note.NextLink is not null)
                            note.NextLink.PrevLink = note.PrevLink;
                        prev.NextLink = note;
                        note.PrevLink = prev;
                        prev = note;
                    }
                    prev.NextLink = null;
                    break;
            }
        }

        public static void CloneLinkInfos<TSource, TTarget>(Span<TSource> source, Span<TTarget> target) where TSource : class, INoteLink where TTarget : class, INoteLinkMutable<TTarget>
            => CloneLinkInfos((ReadOnlySpan<TSource>)source, (ReadOnlySpan<TTarget>)target);

        public static void CloneLinkInfos<TSource, TTarget>(ReadOnlySpan<TSource> source, Span<TTarget> target) where TSource : class, INoteLink where TTarget : class, INoteLinkMutable<TTarget>
            => CloneLinkInfos(source, (ReadOnlySpan<TTarget>)target);

        public static void CloneLinkInfos<TSource, TTarget>(Span<TSource> source, ReadOnlySpan<TTarget> target) where TSource : class, INoteLink where TTarget : class, INoteLinkMutable<TTarget>
            => CloneLinkInfos((ReadOnlySpan<TSource>)source, target);

        public static void CloneLinkInfos<TSource, TTarget>(ReadOnlySpan<TSource> source, ReadOnlySpan<TTarget> target)
            where TSource : class, INoteLink
            where TTarget : class, INoteLinkMutable<TTarget>
        {
            Guard.HasSizeEqualTo(source, target.Length);

            foreach (var note in target) {
                Marshal.UnlinkNext(note);
                Marshal.UnlinkPrev(note);
            }

            // <next, prev>
            using var dp = DictionaryPool<INoteLink, TTarget>.Get(out var slideLookup);

            for (int i = 0; i < source.Length; i++) {
                var link = source[i];
                if (link.PrevLink is not null || link.NextLink is not null)
                    slideLookup.Add(link, target[i]);
            }

            for (int i = 0; i < source.Length; i++) {
                var from = source[i];
                var to = target[i];

                if (slideLookup.ContainsKey(from)) {
                    var prevLink = from.PrevLink;
                    TTarget? copiedPrev = default;

                    // Find the nearest previous link in 'source'
                    while (prevLink is not null && !slideLookup.TryGetValue(prevLink, out copiedPrev)) {
                        prevLink = prevLink.PrevLink;
                    }

                    if (prevLink is not null) {
                        Asserts.NotNull(copiedPrev);
                        Marshal.Link(copiedPrev, to);
                    }
                }
            }
        }

        public static void CloneLinkInfos<TSource, TTarget>(IReadOnlyList<TSource> source, IReadOnlyList<TTarget> target)
            where TSource : class, INoteLink
            where TTarget : class, INoteLinkMutable<TTarget>
        {
            Guard.HasSizeEqualTo(source, target.Count);

            foreach (var note in target) {
                Marshal.UnlinkNext(note);
                Marshal.UnlinkPrev(note);
            }

            // <next, prev>
            using var dp = DictionaryPool<INoteLink, TTarget>.Get(out var slideLookup);

            for (int i = 0; i < source.Count; i++) {
                var link = source[i];
                if (link.PrevLink is not null || link.NextLink is not null)
                    slideLookup.Add(link, target[i]);
            }

            for (int i = 0; i < source.Count; i++) {
                var from = source[i];
                var to = target[i];

                if (slideLookup.ContainsKey(from)) {
                    var prevLink = from.PrevLink;
                    TTarget? copiedPrev = default;

                    // Find the nearest previous link in 'source'
                    while (prevLink is not null && !slideLookup.TryGetValue(prevLink, out copiedPrev)) {
                        prevLink = prevLink.PrevLink;
                    }

                    if (prevLink is not null) {
                        Asserts.NotNull(copiedPrev);
                        Marshal.Link(copiedPrev, to);
                    }
                }
            }
        }

        [System.Diagnostics.Conditional("UNITY_ASSERTIONS")]
        private static void AssertLinkOrder<T>(T node)
            where T : class, INoteLinkMutable<T>, IStageLocatable
        {
            var prev = node.PrevLink;
            while (prev is not null) {
                if (ModelComparers.TimeUnique.Compare(prev, node) > 0) {
                    Debug.LogAssertion($"Broken link order: {prev.Time}:{prev.Uid} > cur:{node.Time}:{node.Uid}");
                    return;
                }
            }

            var next = node.NextLink;
            while (next is not null) {
                if (ModelComparers.TimeUnique.Compare(node, next) > 0) {
                    Debug.LogAssertion($"Broken link order: cur:{node.Time}:{node.Uid} > {next.Time}:{next.Uid}");
                    return;
                }
            }
        }

        private static partial class Marshal
        {
            public static void Link<TPrev, TNext>(TPrev prev, TNext next)
                where TPrev : INoteLinkMutable<TNext>
                where TNext : INoteLinkMutable<TPrev>
            {
                prev.NextLink = next;
                next.PrevLink = prev;
            }

            public static void UnlinkNext<T>(T note) where T : class, INoteLinkMutable<T>
            {
                if (note.NextLink is not null)
                    note.NextLink.PrevLink = null;
                note.NextLink = null;
            }

            public static void UnlinkPrev<T>(T note) where T : class, INoteLinkMutable<T>
            {
                if (note.PrevLink is not null)
                    note.PrevLink.NextLink = null;
                note.PrevLink = null;
            }
        }
    }
}
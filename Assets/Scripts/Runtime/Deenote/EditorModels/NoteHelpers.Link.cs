using CommunityToolkit.Diagnostics;
using Deenote.Core;
using System;
using UnityEngine.Pool;

namespace Deenote.EditorModels
{
    public static partial class NoteHelpers
    {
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
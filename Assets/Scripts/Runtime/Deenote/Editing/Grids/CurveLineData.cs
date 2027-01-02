#nullable enable
using CommunityToolkit.HighPerformance.Buffers;
using Deenote.EditorModels;
using Deenote.Entities;
using Deenote.Entities.Models;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deenote.Editing.Grids
{
    internal sealed class CurveLineData
    {
        private const int CubicCurveSegmentCount = 400;

        private readonly double[] x;
        private readonly double[] a;
        private readonly double[] b;
        private readonly double[] c;
        private readonly double[] d;

        public float MinX => (float)x[0];
        public float MaxX => (float)x[^1];

        private CurveLineData(int pointCount)
        {
            x = new double[pointCount];
            a = new double[pointCount];
            c = new double[pointCount];
            b = new double[pointCount - 1];
            d = new double[pointCount - 1];
        }

        public static CurveLineData Linear<T>(IReadOnlyList<T> interpolationNotes, Func<T, float> valueSelector)
            where T : ITimeLocatable
        {
            var curve = new CurveLineData(interpolationNotes.Count);

            for (int i = 0; i < interpolationNotes.Count; i++) {
                var note = interpolationNotes[i];
                curve.x[i] = note.Time;
                curve.a[i] = valueSelector.Invoke(note);
            }
            for (int i = 0; i < interpolationNotes.Count - 1; i++) {
                curve.b[i] = (curve.a[i + 1] - curve.a[i]) / (curve.x[i + 1] - curve.x[i]);
            }
            Array.Clear(curve.c, 0, curve.c.Length);
            Array.Clear(curve.d, 0, curve.d.Length);

            return curve;
        }

        public static CurveLineData Cubic<T>(IReadOnlyList<T> interpolationNotes, Func<T, float> valueSelector)
            where T : ITimeLocatable
        {
            var curve = new CurveLineData(interpolationNotes.Count);

            var x = curve.x.AsSpan();
            var a = curve.a.AsSpan();
            var b = curve.b.AsSpan();
            var c = curve.c.AsSpan();
            var d = curve.d.AsSpan();

            int count = interpolationNotes.Count;

            for (int i = 0; i < count; i++) {
                x[i] = interpolationNotes[i].Time;
                a[i] = valueSelector.Invoke(interpolationNotes[i]);
            }

            using var workspace = SpanOwner<double>.Allocate(5 * count);
            var alpha = workspace.Span.Slice(0, count);
            var h = workspace.Span.Slice(count, count);
            var mu = workspace.Span.Slice(2 * count, count);
            var l = workspace.Span.Slice(3 * count, count);
            var z = workspace.Span.Slice(4 * count, count);

            for (int i = 0; i < count - 1; i++) {
                h[i] = x[i + 1] - x[i];
            }
            for (int i = 1; i < count - 1; i++) {
                alpha[i] = 3 * (a[i + 1] - a[i]) / h[i] - 3 * (a[i] - a[i - 1]) / h[i - 1];
            }

            l[0] = 1d;
            mu[0] = 0d;
            z[0] = 0d;
            for (int i = 1; i < count - 1; i++) {
                l[i] = 2 * (x[i + 1] - x[i - 1]) - h[i - 1] * mu[i - 1];
                mu[i] = h[i] / l[i];
                z[i] = (alpha[i] - h[i - 1] * z[i - 1]) / l[i];
            }
            l[^1] = 1d;
            z[^1] = 0d;
            c[^1] = 0d;

            for (int i = count - 2; i >= 0; i--) {
                c[i] = z[i] - mu[i] * c[i + 1];
                b[i] = (a[i + 1] - a[i]) / h[i] - h[i] * (c[i + 1] + 2 * c[i]) / 3;
                d[i] = (c[i + 1] - c[i]) / (3 * h[i]);
            }

            return curve;
        }

        public float? GetValue(float time)
        {
            if (time < x[0] || time > x[^1])
                return null;

            for (int i = 0; i < x.Length - 1; i++) {
                if (!(time < x[i + 1])) continue;
                double diff = time - x[i];
                return (float)(
                    a[i] +
                    b[i] * diff +
                    c[i] * diff * diff +
                    d[i] * diff * diff * diff
                );
            }

            Debug.Assert(time == x[^1]);
            return (float)a[^1];
        }

        public SpanOwner<NoteCoord> GetRenderValues(float renderMinTime, float renderMaxTime)
        {
            if (MinX >= renderMaxTime || MaxX <= renderMinTime || renderMinTime >= renderMaxTime)
                return SpanOwner<NoteCoord>.Empty;

            float min = Mathf.Max(MinX, renderMinTime);
            float max = Mathf.Min(MaxX, renderMaxTime);
            var coords = SpanOwner<NoteCoord>.Allocate(CubicCurveSegmentCount + 1);
            var span = coords.Span;
            for (int i = 0; i < span.Length; i++) {
                float time = i == CubicCurveSegmentCount ? max : Mathf.Lerp(min, max, (float)i / CubicCurveSegmentCount);
                float pos = GetValue(time)!.Value;
                span[i] = NoteCoord.ClampPosition(pos, time);
            }
            return coords;
        }
    }
}

using Deenote.Core;
using Deenote.EditorModels.Comparisons;
using System.Diagnostics;
using System.Linq;

namespace Deenote.EditorModels
{
    public static partial class NoteHelpers
    {
        [Conditional("DEBUG")]
        internal static void AssertValidChart(ChartEditorModel chart)
        {
            Asserts.InOrder(chart.Notes, ModelComparers.TimeUnique);
            Asserts.InOrder(chart.StageNotes, ModelComparers.TimeUnique);
            Asserts.InOrder(chart.WarningNotes, ModelComparers.TimeUnique);

            var list = chart.Notes
                .SelectMany(x => x.IsHold ? new IStageLocatable[] { x, x.Tail } : new IStageLocatable[] { x })
                .OrderBy(x => x, ModelComparers.TimeUnique)
                .ToList();

            Debug.Assert(list.Count == chart.Notes.Count, "StageNotes doesn't match Notes");
            if (list.Count == chart.Notes.Count) {
                Debug.Assert(list.Zip(chart.StageNotes, (x, y) => (x, y)).All(tpl => tpl == tpl), "StageNotes doesn't match Notes");
            }

            var slideCount = 0;
            var slideEnumerateCount = 0;
            foreach (var note in chart.Notes) {
                if (!note.IsSlide)
                    continue;
                slideCount++;

                if (note.PrevLink is null) {
                    slideEnumerateCount++;
                    var n = note.NextLink;
                    while (n is not null) {
                        slideEnumerateCount++;
                        n = n.NextLink;
                    }
                }

                if (note.NextLink is not null)
                    Debug.Assert(note.NextLink.PrevLink == note, "Chart contains unmatched link");
                if (note.PrevLink is not null)
                    Debug.Assert(note.PrevLink.NextLink == note, "Chart contains unmatched link");
            }

            Debug.Assert(slideCount == slideEnumerateCount, "Chart contains link cycle");
        }
    }
}

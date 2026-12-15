using System;

namespace Deenote.EditorModels.Comparisons
{
    public readonly struct NoteTimeComparable : IComparable<IStageLocatable>
    {
        private readonly float _value;

        public NoteTimeComparable(float value) => _value = value;

        public int CompareTo(IStageLocatable other) => other.Time.CompareTo(_value);
    }
}
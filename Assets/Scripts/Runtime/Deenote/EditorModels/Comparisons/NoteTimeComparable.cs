using Deenote.Entities.Models;
using System;

namespace Deenote.EditorModels.Comparisons
{
    public readonly struct NoteTimeComparable : IComparable<ITimeLocatable>
    {
        private readonly float _value;

        public NoteTimeComparable(float value) => _value = value;

        public int CompareTo(ITimeLocatable other) => other.Time.CompareTo(_value);
    }

    public readonly struct NoteTimeUniqueComparable : IComparable<ITimeLocatable>
    {
        private readonly uint _uid;
        private readonly float _value;

        public NoteTimeUniqueComparable(uint uid, float value)
        {
            _value = value;
            _uid = uid;
        }

        public int CompareTo(ITimeLocatable other)
        {
            var cmpA = _value.CompareTo(other.Time);
            if (cmpA != 0)
                return cmpA;
            var cmpB = _uid.CompareTo(other.Uid);
            if (cmpB != 0)
                return cmpB;
            return cmpB;
        }
    }
}
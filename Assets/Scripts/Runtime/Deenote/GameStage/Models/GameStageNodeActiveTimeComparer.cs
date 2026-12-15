using Deenote.EditorModels;
using Deenote.EditorModels.Comparisons;
using System;
using System.Collections.Generic;

namespace Deenote.GameStage.Models
{
    internal sealed class GameStageNodeActiveTimeComparer : IComparer<IStageLocatable>
    {
        private readonly GameStageManager _context;

        public GameStageNodeActiveTimeComparer(GameStageManager context)
        {
            _context = context;
        }

        public int Compare(IStageLocatable x, IStageLocatable y)
        {
            var xv = new GameStageNodeView(x, _context);
            var yv = new GameStageNodeView(y, _context);
            var cmp = xv.ActiveTime.CompareTo(yv.ActiveTime);
            if (cmp != 0)
                return cmp;

            cmp = ModelComparers.TimeUnique.Compare(x, y);
            return cmp;
        }
    }

    internal readonly struct GameStageNodeActiveTimeComparable : IComparable<IStageLocatable>
    {
        private readonly GameStageManager _context;
        private readonly float _time;
        public GameStageNodeActiveTimeComparable(float time, GameStageManager context)
        {
            _time = time;
            _context = context;
        }

        public int CompareTo(IStageLocatable other)
        {
            var xv = new GameStageNodeView(other, _context);
            var cmp = _time.CompareTo(xv.ActiveTime);
            return cmp;
        }
    }
}

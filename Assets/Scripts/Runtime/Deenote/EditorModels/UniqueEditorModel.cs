using System.Threading;
using TriInspector;

namespace Deenote.EditorModels
{
    public interface IUniqueEditorModel
    {
        uint Uid { get; }
    }

    public class UniqueEditorModel : IUniqueEditorModel
    {
        private static int _uidGen;

        [ReadOnly, ShowInInspector]
        public uint Uid { get; }

        protected UniqueEditorModel()
        {
            Uid = unchecked((uint)Interlocked.Increment(ref _uidGen));
        }
    }
}
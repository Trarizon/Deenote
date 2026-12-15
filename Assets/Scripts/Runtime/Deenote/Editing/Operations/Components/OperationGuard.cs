using CommunityToolkit.Diagnostics;

namespace Deenote.Editing.Operations.Components
{
    internal struct OperationGuard
    {
        private const byte GuardUndone = 1;
        private const byte GuardRedone = 2;

        private byte _guard;

        public OperationGuard(bool enable) => _guard = enable ? GuardUndone : default;

        public static void OnRedoing(OperationGuard guard)
        {
            if (guard._guard == GuardRedone) {
                ThrowHelper.ThrowInvalidOperationException("Redo operation repeatedly");
            }
        }

        public static void OnRedone(ref OperationGuard guard)
        {
            if (guard._guard != 0)
                guard._guard = GuardRedone;
        }

        public static void OnUndoing(OperationGuard guard)
        {
            if (guard._guard == GuardUndone) {
                ThrowHelper.ThrowInvalidOperationException("Undo operation repeatedly");
            }
        }

        public static void OnUndone(ref OperationGuard guard)
        {
            if (guard._guard != 0)
                guard._guard = GuardUndone;
        }
    }
}
using Deenote.EditorModels;

namespace Deenote.Editing.Operations.Components
{
    internal interface IChartOperation : IOperation
    {
        ChartEditorModel Chart { get; }
    }

    internal abstract class NotifiableChartOperation : NotifiableOperation, IChartOperation
    {
        public ChartEditorModel Chart { get; }

        protected NotifiableChartOperation(ChartEditorModel chart, bool enableGuard = true) : base(enableGuard)
            => Chart = chart;
    }

    internal abstract class NotifiableChartOperation<T> : NotifiableOperation<T>, IChartOperation
    {
        public ChartEditorModel Chart { get; }

        protected NotifiableChartOperation(ChartEditorModel chart, bool enableGuard = true) : base(enableGuard)
            => Chart = chart;
    }
}

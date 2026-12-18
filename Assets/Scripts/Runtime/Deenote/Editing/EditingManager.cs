using Deenote.CoreB.Notification;
using Deenote.Editing.Grids;
using Deenote.Editing.Operations;
using Deenote.Entities;
using Deenote.Systems.Configurations;

namespace Deenote.Editing;

public sealed class EditingManager
{
    public EditorGrids Grids { get; }
    public ChartNotesSelector NotesSelector { get; }
    internal StageDragSelector DragSelector { get; }
    public StageNotesPlacer2 NotesPlacer { get; }

    public NotesClipBoard2 NotesClipBoard { get; }
    public OperationMemento2 OperationMemento { get; }
    public ChartEditor ChartEditor { get; }

    internal EditingManager(ChartNotesSelector notesSelector, StageDragSelector dragSelector, StageNotesPlacer2 notesPlacer,
        EditorGrids grids, OperationMemento2 operationMemento, ChartEditor chartEditor)
    {
        Grids = grids;
        NotesSelector = notesSelector;
        DragSelector = dragSelector;
        NotesPlacer = notesPlacer;

        NotesClipBoard = new();
        OperationMemento = operationMemento;
        ChartEditor = chartEditor;

        App.ProjectManager.RegisterPropertyChanged((s, e) =>
        {
            if (e.MatchAny(nameof(s.CurrentChart), nameof(s.CurrentProject)))
                Grids.HideCurve();

            if (e.Match(nameof(s.CurrentProject))) {
                OperationMemento.Reset();
            }
        });

        App.ProjectManager.ProjectSaved += (e) =>
        {
            OperationMemento.SaveAtCurrent();
        };

        App.Current.SaveSystem.SavingConfigurations += SaveConfigurations;
        App.Current.SaveSystem.LoadedConfigurations += LoadConfigurations;
    }

    private void SaveConfigurations(ConfigSerializer.ConfigRegistration configs)
    {
        configs.Set("stage/grids/pos_grid_count", Grids.PositionGridCount);
        configs.Set("stage/grids/pos_grid_visible", Grids.PositionGridVisible);
        configs.Set("stage/grids/time_grid_count", Grids.TimeGridSubBeatCount);
        configs.Set("stage/grids/time_grid_visible", Grids.TimeGridVisible);
    }

    private void LoadConfigurations(ConfigSerializer.ConfigReader configs)
    {
        Grids.PositionGridCount = configs.GetInt32("stage/grids/pos_grid_count", 9);
        Grids.PositionGridVisible = configs.GetBoolean("stage/grids/pos_grid_visible", true);
        Grids.TimeGridSubBeatCount = configs.GetInt32("stage/grids/time_grid_count", 1);
        Grids.TimeGridVisible = configs.GetBoolean("stage/grids/time_grid_visible", true);
    }

    // TODO: 不知道放哪，先放这
    public void InsertTempo(TempoRange range)
    {
        if (App.ProjectManager.CurrentProject2 is null)
            return;

        var op = App.ProjectManager.CurrentProject2.GetInsertTempoOperation(range);
        OperationMemento.Do(op);
    }
}

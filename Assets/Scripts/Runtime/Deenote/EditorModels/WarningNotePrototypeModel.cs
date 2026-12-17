using Deenote.Entities;

namespace Deenote.EditorModels
{
    public sealed class WarningNotePrototypeModel : INoteProtoTypeModel<WarningNoteEditorModel>
    {
        public float Time { get; set; }

        public WarningNotePrototypeModel()
        {
        }

        public WarningNoteEditorModel CreateAt(NoteCoord coord)
        {
            return new WarningNoteEditorModel(coord.Time + Time);
        }

        public void FromModel(WarningNoteEditorModel model, NoteCoord coord)
        {
            Time = model.Time - coord.Time;
        }
    }
}

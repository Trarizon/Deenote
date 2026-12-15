namespace Deenote.EditorModels
{
    public interface IStageSelectable
    {
        bool IsSelected { get; set; }
    }

    public interface IStageLocatable : IUniqueEditorModel
    {
        float Time { get; }
        float Position { get; }
        float Speed { get; }

        bool IsComboNote { get; }
    }

    public interface INoteLink
    {
        INoteLink? PrevLink { get; }
        INoteLink? NextLink { get; }
    }

    public interface INoteLinkMutable<T>
    {
        T? PrevLink { get; set; }
        T? NextLink { get; set; }
    }

    public interface INoteLink<T> : INoteLink where T : INoteLink
    {
        new T? PrevLink { get; }
        new T? NextLink { get; }

        INoteLink? INoteLink.NextLink => NextLink;
        INoteLink? INoteLink.PrevLink => PrevLink;
    }
}
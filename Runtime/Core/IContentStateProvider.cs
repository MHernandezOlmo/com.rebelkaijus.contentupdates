namespace RebelKaijus.ContentUpdates
{
    public interface IContentStateProvider
    {
        ContentUpdateState LoadState();
        void SaveState(ContentUpdateState state);
    }
}

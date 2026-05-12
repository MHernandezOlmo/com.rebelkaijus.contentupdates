namespace RebelKaijus.ContentUpdates
{
    public class InMemoryContentStateProvider : IContentStateProvider
    {
        private ContentUpdateState _state = new ContentUpdateState();

        public ContentUpdateState LoadState()
        {
            return _state != null ? _state.Clone() : new ContentUpdateState();
        }

        public void SaveState(ContentUpdateState state)
        {
            _state = state != null ? state.Clone() : new ContentUpdateState();
        }
    }
}

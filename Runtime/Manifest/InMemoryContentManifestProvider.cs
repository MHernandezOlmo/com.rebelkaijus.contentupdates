using System;
using System.Collections;

namespace RebelKaijus.ContentUpdates
{
    public class InMemoryContentManifestProvider : IContentManifestProvider
    {
        private ContentManifest _manifest;

        public InMemoryContentManifestProvider()
        {
        }

        public InMemoryContentManifestProvider(ContentManifest manifest)
        {
            SetManifest(manifest);
        }

        public void SetManifest(ContentManifest manifest)
        {
            _manifest = manifest != null ? manifest.Clone() : null;
        }

        public void ClearManifest()
        {
            _manifest = null;
        }

        public IEnumerator LoadManifest(
            Action<ContentManifest> onLoaded,
            Action<string> onFailed)
        {
            if (_manifest == null)
            {
                onFailed?.Invoke("No content manifest configured.");
                yield break;
            }

            onLoaded?.Invoke(_manifest.Clone());
            yield break;
        }
    }
}

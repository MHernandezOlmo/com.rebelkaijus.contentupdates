using System;
using System.Collections;

namespace RebelKaijus.ContentUpdates
{
    public interface IContentManifestProvider
    {
        IEnumerator LoadManifest(
            Action<ContentManifest> onLoaded,
            Action<string> onFailed);
    }
}

using System;

namespace RebelKaijus.ContentUpdates
{
    public class DefaultContentVersionComparer : IContentVersionComparer
    {
        public bool IsRemoteNewer(string localVersion, string remoteVersion)
        {
            return !string.Equals(localVersion, remoteVersion, StringComparison.Ordinal);
        }
    }
}

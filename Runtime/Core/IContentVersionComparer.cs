namespace RebelKaijus.ContentUpdates
{
    public interface IContentVersionComparer
    {
        bool IsRemoteNewer(string localVersion, string remoteVersion);
    }
}

namespace RebelKaijus.ContentUpdates
{
    public class ContentUpdateResult
    {
        public string ContentId;
        public string Type;
        public string LocalVersion;
        public string RemoteVersion;
        public string AddressableKey;
        public long SizeBytes;
        public string Hash;
        public ContentUpdateStatus Status;

        public ContentUpdateResult Clone()
        {
            return new ContentUpdateResult
            {
                ContentId = ContentId,
                Type = Type,
                LocalVersion = LocalVersion,
                RemoteVersion = RemoteVersion,
                AddressableKey = AddressableKey,
                SizeBytes = SizeBytes,
                Hash = Hash,
                Status = Status
            };
        }
    }
}

using System;

namespace RebelKaijus.ContentUpdates
{
    [Serializable]
    public class InstalledContentEntry
    {
        public string Id;
        public string Version;
        public string Hash;
        public long InstalledAtUnixTime;

        public InstalledContentEntry Clone()
        {
            return new InstalledContentEntry
            {
                Id = Id,
                Version = Version,
                Hash = Hash,
                InstalledAtUnixTime = InstalledAtUnixTime
            };
        }
    }
}

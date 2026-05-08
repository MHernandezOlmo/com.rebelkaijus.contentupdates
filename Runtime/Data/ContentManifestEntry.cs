using System;
using System.Collections.Generic;

namespace RebelKaijus.ContentUpdates
{
    [Serializable]
    public class ContentManifestEntry
    {
        public string Id;
        public string Type;
        public string Version;
        public string AddressableKey;
        public long SizeBytes;
        public string Hash;
        public List<string> Tags = new List<string>();

        public ContentManifestEntry Clone()
        {
            return new ContentManifestEntry
            {
                Id = Id,
                Type = Type,
                Version = Version,
                AddressableKey = AddressableKey,
                SizeBytes = SizeBytes,
                Hash = Hash,
                Tags = Tags != null ? new List<string>(Tags) : new List<string>()
            };
        }
    }
}

using System;
using System.Collections.Generic;

namespace RebelKaijus.ContentUpdates
{
    [Serializable]
    public class ContentManifest
    {
        public string ManifestVersion;
        public string ContentVersion;
        public string RequiredAppVersion;
        public List<ContentManifestEntry> Entries = new List<ContentManifestEntry>();

        public ContentManifest Clone()
        {
            ContentManifest clone = new ContentManifest
            {
                ManifestVersion = ManifestVersion,
                ContentVersion = ContentVersion,
                RequiredAppVersion = RequiredAppVersion,
                Entries = new List<ContentManifestEntry>()
            };

            if (Entries == null)
                return clone;

            foreach (ContentManifestEntry entry in Entries)
            {
                if (entry != null)
                    clone.Entries.Add(entry.Clone());
            }

            return clone;
        }
    }
}

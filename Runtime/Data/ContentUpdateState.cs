using System;
using System.Collections.Generic;

namespace RebelKaijus.ContentUpdates
{
    [Serializable]
    public class ContentUpdateState
    {
        public List<InstalledContentEntry> InstalledEntries = new List<InstalledContentEntry>();

        public ContentUpdateState Clone()
        {
            ContentUpdateState clone = new ContentUpdateState
            {
                InstalledEntries = new List<InstalledContentEntry>()
            };

            if (InstalledEntries == null)
                return clone;

            foreach (InstalledContentEntry entry in InstalledEntries)
            {
                if (entry != null)
                    clone.InstalledEntries.Add(entry.Clone());
            }

            return clone;
        }
    }
}

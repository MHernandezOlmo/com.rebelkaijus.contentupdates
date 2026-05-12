using System;
using System.Collections;
using System.Collections.Generic;

namespace RebelKaijus.ContentUpdates
{
    public class ContentUpdateSystem : IContentUpdateSystem
    {
        private ContentManifest _manifest;
        private ContentUpdateState _state;
        private readonly IContentVersionComparer _versionComparer;
        private readonly IContentStateProvider _stateProvider;
        private readonly IContentManifestProvider _manifestProvider;

        public bool HasManifest => _manifest != null;
        public ContentManifest CurrentManifest => _manifest?.Clone();

        public ContentUpdateSystem(
            IContentVersionComparer versionComparer = null,
            IContentStateProvider stateProvider = null,
            IContentManifestProvider manifestProvider = null)
        {
            _versionComparer = versionComparer ?? new DefaultContentVersionComparer();
            _stateProvider = stateProvider ?? new InMemoryContentStateProvider();
            _manifestProvider = manifestProvider ?? new InMemoryContentManifestProvider();
            _state = new ContentUpdateState();
        }

        public void Initialize()
        {
            ReloadState();
        }

        public void Tick(float deltaTime)
        {
        }

        public void Dispose()
        {
        }

        public IEnumerator ReloadManifest(Action onCompleted = null, Action<string> onFailed = null)
        {
            bool loaded = false;
            bool failed = false;
            string failureMessage = null;

            IEnumerator loadManifest = _manifestProvider.LoadManifest(
                manifest =>
                {
                    SetManifest(manifest);
                    loaded = true;
                },
                error =>
                {
                    failed = true;
                    failureMessage = string.IsNullOrWhiteSpace(error)
                        ? "Failed to load content manifest."
                        : error;
                });

            if (loadManifest == null)
            {
                failed = true;
            }
            else
            {
                while (loadManifest.MoveNext())
                    yield return loadManifest.Current;
            }

            if (loaded)
            {
                onCompleted?.Invoke();
                yield break;
            }

            onFailed?.Invoke(failed && !string.IsNullOrWhiteSpace(failureMessage)
                ? failureMessage
                : "Failed to load content manifest.");
        }

        public void SetManifest(ContentManifest manifest)
        {
            _manifest = NormalizeManifest(manifest);
        }

        public void ClearManifest()
        {
            _manifest = null;
        }

        public bool IsInstalled(string contentId)
        {
            if (!IsValidId(contentId))
                return false;

            Dictionary<string, InstalledContentEntry> installedEntries = CreateInstalledEntryMap(_state);
            return installedEntries.ContainsKey(contentId);
        }

        public bool HasUpdate(string contentId)
        {
            ContentUpdateResult result = GetResult(contentId);

            return result != null &&
                   (result.Status == ContentUpdateStatus.NotInstalled ||
                    result.Status == ContentUpdateStatus.UpdateAvailable);
        }

        public ContentUpdateResult GetResult(string contentId)
        {
            if (!IsValidId(contentId))
                return null;

            Dictionary<string, ContentManifestEntry> manifestEntries = CreateManifestEntryMap(_manifest);
            Dictionary<string, InstalledContentEntry> installedEntries = CreateInstalledEntryMap(_state);

            manifestEntries.TryGetValue(contentId, out ContentManifestEntry manifestEntry);
            installedEntries.TryGetValue(contentId, out InstalledContentEntry installedEntry);

            if (manifestEntry != null)
                return CreateManifestResult(manifestEntry, installedEntry);

            if (installedEntry != null)
                return CreateRemovedResult(installedEntry);

            // Unknown ids return null instead of a synthetic result because there is no manifest or state data to report.
            return null;
        }

        public IReadOnlyList<ContentUpdateResult> GetAllResults()
        {
            Dictionary<string, ContentManifestEntry> manifestEntries = CreateManifestEntryMap(_manifest);
            Dictionary<string, InstalledContentEntry> installedEntries = CreateInstalledEntryMap(_state);
            List<ContentUpdateResult> results = new List<ContentUpdateResult>();

            foreach (ContentManifestEntry manifestEntry in manifestEntries.Values)
            {
                installedEntries.TryGetValue(manifestEntry.Id, out InstalledContentEntry installedEntry);
                results.Add(CreateManifestResult(manifestEntry, installedEntry));
            }

            foreach (InstalledContentEntry installedEntry in installedEntries.Values)
            {
                if (!manifestEntries.ContainsKey(installedEntry.Id))
                    results.Add(CreateRemovedResult(installedEntry));
            }

            return CloneResults(results);
        }

        public IReadOnlyList<ContentUpdateResult> GetPendingUpdates()
        {
            List<ContentUpdateResult> pendingUpdates = new List<ContentUpdateResult>();

            foreach (ContentUpdateResult result in GetAllResults())
            {
                if (result.Status == ContentUpdateStatus.NotInstalled ||
                    result.Status == ContentUpdateStatus.UpdateAvailable)
                {
                    pendingUpdates.Add(result.Clone());
                }
            }

            return pendingUpdates;
        }

        public void MarkInstalled(string contentId, string version)
        {
            MarkInstalled(contentId, version, null);
        }

        public void MarkInstalled(string contentId, string version, string hash)
        {
            if (!IsValidId(contentId))
                return;

            _state = NormalizeState(_state);

            InstalledContentEntry existingEntry = _state.InstalledEntries.Find(entry => entry.Id == contentId);
            if (existingEntry == null)
            {
                existingEntry = new InstalledContentEntry { Id = contentId };
                _state.InstalledEntries.Add(existingEntry);
            }

            existingEntry.Version = version;
            existingEntry.Hash = hash;
            existingEntry.InstalledAtUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        public void MarkRemoved(string contentId)
        {
            if (!IsValidId(contentId))
                return;

            _state = NormalizeState(_state);
            _state.InstalledEntries.RemoveAll(entry => entry.Id == contentId);
        }

        public void ReloadState()
        {
            _state = NormalizeState(_stateProvider.LoadState());
        }

        public void SaveState()
        {
            _stateProvider.SaveState(ExportState());
        }

        public ContentUpdateState ExportState()
        {
            return NormalizeState(_state).Clone();
        }

        public void ImportState(ContentUpdateState state)
        {
            _state = NormalizeState(state);
        }

        private ContentUpdateResult CreateManifestResult(ContentManifestEntry manifestEntry, InstalledContentEntry installedEntry)
        {
            if (installedEntry == null)
            {
                return new ContentUpdateResult
                {
                    ContentId = manifestEntry.Id,
                    Type = manifestEntry.Type,
                    RemoteVersion = manifestEntry.Version,
                    AddressableKey = manifestEntry.AddressableKey,
                    SizeBytes = manifestEntry.SizeBytes,
                    Hash = manifestEntry.Hash,
                    Status = ContentUpdateStatus.NotInstalled
                };
            }

            bool updateAvailable = _versionComparer.IsRemoteNewer(installedEntry.Version, manifestEntry.Version);

            return new ContentUpdateResult
            {
                ContentId = manifestEntry.Id,
                Type = manifestEntry.Type,
                LocalVersion = installedEntry.Version,
                RemoteVersion = manifestEntry.Version,
                AddressableKey = manifestEntry.AddressableKey,
                SizeBytes = manifestEntry.SizeBytes,
                Hash = manifestEntry.Hash,
                Status = updateAvailable ? ContentUpdateStatus.UpdateAvailable : ContentUpdateStatus.Installed
            };
        }

        private static ContentUpdateResult CreateRemovedResult(InstalledContentEntry installedEntry)
        {
            return new ContentUpdateResult
            {
                ContentId = installedEntry.Id,
                LocalVersion = installedEntry.Version,
                Hash = installedEntry.Hash,
                Status = ContentUpdateStatus.RemovedFromManifest
            };
        }

        private static IReadOnlyList<ContentUpdateResult> CloneResults(List<ContentUpdateResult> results)
        {
            List<ContentUpdateResult> clones = new List<ContentUpdateResult>(results.Count);

            foreach (ContentUpdateResult result in results)
                clones.Add(result.Clone());

            return clones;
        }

        private static ContentManifest NormalizeManifest(ContentManifest manifest)
        {
            if (manifest == null)
                return null;

            ContentManifest clone = manifest.Clone();
            Dictionary<string, ContentManifestEntry> entriesById = CreateManifestEntryMap(clone);
            clone.Entries = new List<ContentManifestEntry>(entriesById.Values);
            return clone;
        }

        private static ContentUpdateState NormalizeState(ContentUpdateState state)
        {
            if (state == null)
                return new ContentUpdateState();

            ContentUpdateState clone = state.Clone();
            Dictionary<string, InstalledContentEntry> entriesById = CreateInstalledEntryMap(clone);
            clone.InstalledEntries = new List<InstalledContentEntry>(entriesById.Values);
            return clone;
        }

        private static Dictionary<string, ContentManifestEntry> CreateManifestEntryMap(ContentManifest manifest)
        {
            Dictionary<string, ContentManifestEntry> entriesById = new Dictionary<string, ContentManifestEntry>();

            if (manifest?.Entries == null)
                return entriesById;

            foreach (ContentManifestEntry entry in manifest.Entries)
            {
                if (entry == null || !IsValidId(entry.Id))
                    continue;

                entriesById[entry.Id] = entry.Clone();
            }

            return entriesById;
        }

        private static Dictionary<string, InstalledContentEntry> CreateInstalledEntryMap(ContentUpdateState state)
        {
            Dictionary<string, InstalledContentEntry> entriesById = new Dictionary<string, InstalledContentEntry>();

            if (state?.InstalledEntries == null)
                return entriesById;

            foreach (InstalledContentEntry entry in state.InstalledEntries)
            {
                if (entry == null || !IsValidId(entry.Id))
                    continue;

                entriesById[entry.Id] = entry.Clone();
            }

            return entriesById;
        }

        private static bool IsValidId(string id)
        {
            return !string.IsNullOrWhiteSpace(id);
        }
    }
}

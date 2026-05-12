using System;
using System.Collections;
using System.Collections.Generic;

namespace RebelKaijus.ContentUpdates
{
    public interface IContentUpdateSystem
    {
        void Initialize();
        void Tick(float deltaTime);
        void Dispose();

        bool HasManifest { get; }
        ContentManifest CurrentManifest { get; }

        IEnumerator ReloadManifest(Action onCompleted = null, Action<string> onFailed = null);
        void SetManifest(ContentManifest manifest);
        void ClearManifest();

        bool IsInstalled(string contentId);
        bool HasUpdate(string contentId);

        ContentUpdateResult GetResult(string contentId);
        IReadOnlyList<ContentUpdateResult> GetAllResults();
        IReadOnlyList<ContentUpdateResult> GetPendingUpdates();

        void MarkInstalled(string contentId, string version);
        void MarkInstalled(string contentId, string version, string hash);
        void MarkRemoved(string contentId);

        void ReloadState();
        void SaveState();
        ContentUpdateState ExportState();
        void ImportState(ContentUpdateState state);
    }
}

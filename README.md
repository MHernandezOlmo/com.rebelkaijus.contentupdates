# RebelKaijus Content Updates

`com.rebelkaijus.contentupdates` provides reusable in-memory state management for comparing a remote content manifest against locally installed content state.

It answers questions such as what exists remotely, what is installed locally, what is missing, what is outdated, what has been removed from the manifest, and which updates are pending.

This package is developed locally under `LocalPackages` because this Unity project acts as the package-authoring workspace. Each package in this folder is intended to be able to live as its own repository.

## Package Info

- Package name: `com.rebelkaijus.contentupdates`
- Display name: `RebelKaijus Content Updates`
- Current version: `0.1.0`
- Unity version: `6000.0`

## Dependencies

- `com.rebelkaijus.core`

Core is used only for installer integration. Content Updates does not depend on Persistence, Addressables, Cloudflare, R2, S3, UI, Audio, Input, Run, Combat, Hub, PlayerSettings, PlayerProgression, PlayerStatistics, or project-specific packages.

## Responsibilities

Content Updates owns:

- Generic remote manifest data.
- Generic local installed content state.
- Update comparison logic.
- Pending update result calculation.
- Version comparison extension through `IContentVersionComparer`.
- Core installer integration.
- Project-side setup generation for installers, ids, and example version comparers.

Content Updates does not:

- Download manifests or content.
- Install Addressables or call Addressables APIs.
- Validate files or hashes.
- Save or load files.
- Use `PlayerPrefs`.
- Call web APIs.
- Know about Cloudflare R2, S3, CDNs, Firebase, Steam, or any hosting provider.
- Render UI.
- Depend on scene objects.
- Use `MonoBehaviour` for core runtime logic.

## Conceptual Model

```text
ContentManifest = remote truth
ContentUpdateState = local installed state
ContentUpdateSystem = comparison and state logic
ContentUpdateResult = what needs action
```

Project-side code obtains a manifest from somewhere, deserializes it, and passes it to `ContentUpdateSystem`. The system compares that manifest with local installed state and returns results. Project-side code then decides how to download content, install assets, persist state, show UI, retry failures, or validate hashes.

## Runtime Structure

```text
Runtime/
   RebelKaijus.ContentUpdates.asmdef
   Core/
      IContentUpdateSystem.cs
      IContentVersionComparer.cs
   Data/
      ContentManifest.cs
      ContentManifestEntry.cs
      ContentUpdateState.cs
      InstalledContentEntry.cs
      ContentUpdateResult.cs
      ContentUpdateStatus.cs
   Versioning/
      DefaultContentVersionComparer.cs
   Systems/
      ContentUpdateSystem.cs
   Installers/
      ContentUpdateSystemInstallerBase.cs
```

## Editor Structure

```text
Editor/
   RebelKaijus.ContentUpdates.Editor.asmdef
   ContentUpdatesSetupCreationEditorWindow.cs
   Templates/
      ContentUpdateSystemInstaller.cs.template
      ContentUpdateIds.cs.template
      ExampleSemVerContentVersionComparer.cs.template
```

## Core Concepts

### Content Manifest

`ContentManifest` is the remote truth supplied by project code.

```json
{
  "ManifestVersion": "1",
  "ContentVersion": "2026.05.07",
  "RequiredAppVersion": "0.1.0",
  "Entries": [
    {
      "Id": "weekly_content",
      "Type": "event",
      "Version": "1.2.0",
      "AddressableKey": "weekly_content_bundle",
      "SizeBytes": 52428800,
      "Hash": "example_hash",
      "Tags": ["weekly", "event"]
    }
  ]
}
```

`AddressableKey`, `Hash`, `SizeBytes`, and `Tags` are metadata only. This package never calls Addressables, downloads files, or validates hashes.

### Content Update State

`ContentUpdateState` is the local installed content state. It can be serialized by project-side persistence if desired.

```csharp
[Serializable]
public class ContentUpdateState
{
    public List<InstalledContentEntry> InstalledEntries = new();
}
```

### Content Update System

`IContentUpdateSystem` is the runtime API that other systems should depend on.

```csharp
IContentUpdateSystem contentUpdates = new ContentUpdateSystem();

contentUpdates.ImportState(savedState);
contentUpdates.SetManifest(remoteManifest);

IReadOnlyList<ContentUpdateResult> pendingUpdates = contentUpdates.GetPendingUpdates();

foreach (ContentUpdateResult update in pendingUpdates)
{
    // Project code downloads or installs content with its own services.
    contentUpdates.MarkInstalled(update.ContentId, update.RemoteVersion, update.Hash);
}

ContentUpdateState newState = contentUpdates.ExportState();
// Project code persists newState if desired.
```

Unknown ids return `null` from `GetResult`. Invalid entries with null, empty, or whitespace ids are ignored during manifest and state normalization. Duplicate ids are handled with a deterministic "last valid entry wins" rule.

## Example Flow

1. Project downloads a manifest using its own service.
2. Project deserializes the manifest into `ContentManifest`.
3. Project passes the manifest into `ContentUpdateSystem`.
4. Project gets pending updates with `GetPendingUpdates`.
5. Project downloads content with its own service.
6. Project marks content as installed with `MarkInstalled`.
7. Project persists `ContentUpdateState` if desired.

## Versioning

The runtime core does not force semantic versioning. Versions are strings so each project can choose its own scheme.

`DefaultContentVersionComparer` treats any different local and remote version as an update:

```csharp
public bool IsRemoteNewer(string localVersion, string remoteVersion)
{
    return !string.Equals(localVersion, remoteVersion, StringComparison.Ordinal);
}
```

For project-specific rules, implement `IContentVersionComparer` in project scripts and inject it through the installer. Examples include:

- `SemVerContentVersionComparer`
- `DateBasedContentVersionComparer`
- `SeasonWeekContentVersionComparer`

## Installer Integration

`ContentUpdateSystemInstallerBase` integrates the system into the Core installer lifecycle.

It:

- Creates an `IContentVersionComparer` through `CreateVersionComparer`.
- Creates `ContentUpdateSystem` with that comparer.
- Calls `ConfigureContentUpdates` for project-specific setup.
- Registers `IContentUpdateSystem` in the Core references repository.
- Initializes, ticks, disposes, and unregisters the system.

Example:

```csharp
public class MyContentUpdateSystemInstaller : ContentUpdateSystemInstallerBase
{
    protected override IContentVersionComparer CreateVersionComparer()
    {
        return new MyProjectVersionComparer();
    }

    protected override void ConfigureContentUpdates(IContentUpdateSystem system)
    {
        system.ImportState(myLoadedState);
    }
}
```

## Editor Setup

Menu item:

```text
Tools/RebelKaijus/Content Updates/Create Content Updates Setup
```

Default output:

```text
Assets/Scripts/Systems/ContentUpdates/
   ContentUpdateSystemInstaller.cs
   ContentUpdateIds.cs
   ExampleSemVerContentVersionComparer.cs
```

Generated scripts are project-side editable code. They are not part of the runtime package.

## Architecture Rules

- Content Updates owns update comparison and installed content state only.
- Runtime code must remain reusable and project-independent.
- Project-specific manifest providers, downloaders, installers, persistence services, and UI controllers belong in project scripts.
- Other systems should depend on `IContentUpdateSystem`, not concrete `ContentUpdateSystem`.
- Use `IContentVersionComparer` for project-specific version logic.
- Use templates for project-specific comparers and ids.
- Prefer composition and injection over modifying `ContentUpdateSystem`.
- Do not add project-specific code to Runtime.
- Avoid scene references and `MonoBehaviour` in runtime system logic.

## Difference From Other Systems

Content Updates is not an Addressables wrapper. It may carry an `AddressableKey` as metadata, but installation belongs elsewhere.

Content Updates is not a CDN client. Cloudflare R2, S3, Steam, Firebase, custom servers, local files, and editor test data are all outside this package.

Content Updates is not persistence. It exports and imports serializable state, but project code decides where and when that state is saved.

Content Updates is not UI. It reports status and metadata so project UI can present download size, version, or status however it chooses.

## Package Development Notes

This package is edited inside:

```text
LocalPackages/com.rebelkaijus.contentupdates
```

When changing Content Updates, keep the runtime focused on generic comparison and state. Add project-specific manifest sources, downloaders, file validation, save/load logic, UI, and version comparers in project scripts or dedicated packages.

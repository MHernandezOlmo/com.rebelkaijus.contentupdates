# RebelKaijus Content Updates

`com.rebelkaijus.contentupdates` compares a remote content description with local installed content state. It answers what is installed, missing, outdated, removed from the manifest, and pending update.

The runtime package is intentionally implementation-agnostic. It does not download content, save files, use `PlayerPrefs`, use `Application.persistentDataPath`, call Addressables, know about a CDN, render UI, or reference project-specific code. The only package dependency is `com.rebelkaijus.core`.

This package is developed locally under `LocalPackages` because this Unity project acts as the package-authoring workspace. Each package in this folder is intended to be able to live as its own repository.

## Package Info

- Package name: `com.rebelkaijus.contentupdates`
- Display name: `RebelKaijus Content Updates`
- Current version: `0.2.0`
- Unity version: `6000.0`

## Conceptual Model

```text
ContentManifest = remote content description
ContentUpdateState = local installed content state
ContentUpdateSystem = comparison and state ownership
ContentUpdateResult = what needs action
```

Project code supplies a `ContentManifest` from any source it wants. Project code also supplies, or generates from the included templates, any downloader, installer, manifest provider, or persistence implementation.

`AddressableKey`, `Hash`, `SizeBytes`, and `Tags` are metadata only. This package never calls Addressables, downloads files, validates hashes, or knows where content is hosted.

## Runtime Structure

```text
Runtime/
   RebelKaijus.ContentUpdates.asmdef
   Core/
      IContentUpdateSystem.cs
      IContentVersionComparer.cs
      IContentStateProvider.cs
   Data/
      ContentManifest.cs
      ContentManifestEntry.cs
      ContentUpdateState.cs
      InstalledContentEntry.cs
      ContentUpdateResult.cs
      ContentUpdateStatus.cs
   State/
      InMemoryContentStateProvider.cs
   Versioning/
      DefaultContentVersionComparer.cs
   Systems/
      ContentUpdateSystem.cs
   Installers/
      ContentUpdateSystemInstallerBase.cs
```

## State Loading And Saving

`IContentStateProvider` controls where content update state is loaded from and saved to:

```csharp
public interface IContentStateProvider
{
    ContentUpdateState LoadState();
    void SaveState(ContentUpdateState state);
}
```

By default, `ContentUpdateSystem` uses `InMemoryContentStateProvider`. This keeps the runtime package safe and agnostic while still letting the system own its state lifecycle.

Projects can provide implementations such as:

- `persistentDataPath` JSON provider
- `PlayerPrefs` provider
- backend or cloud provider
- encrypted local provider

`Initialize()` calls `ReloadState()`. `ReloadState()` loads from the injected `IContentStateProvider`. `SaveState()` saves the current internal state through the injected provider. `ExportState()` returns a clone of the current state. `ImportState(ContentUpdateState state)` replaces the current internal state but does not automatically save.

`MarkInstalled()` and `MarkRemoved()` update the internal state only. Call `SaveState()` when the project decides the state should be persisted.

## Version Comparison

`IContentVersionComparer` controls whether a remote version is newer than a local version. The default comparer treats any different version string as an update.

For project-specific rules, implement `IContentVersionComparer` and inject it through the installer.

## Installer Example

```csharp
public class MyContentUpdateSystemInstaller : ContentUpdateSystemInstallerBase
{
    protected override IContentVersionComparer CreateVersionComparer()
    {
        return new ExampleSemVerContentVersionComparer();
    }

    protected override IContentStateProvider CreateStateProvider()
    {
        return new PersistentDataPathContentStateProvider();
    }
}
```

## Runtime Usage

```csharp
IContentUpdateSystem contentUpdates = new ContentUpdateSystem(
    new ExampleSemVerContentVersionComparer(),
    new InMemoryContentStateProvider());

contentUpdates.Initialize();
contentUpdates.SetManifest(remoteManifest);

IReadOnlyList<ContentUpdateResult> pendingUpdates = contentUpdates.GetPendingUpdates();

foreach (ContentUpdateResult update in pendingUpdates)
{
    // Project code downloads or installs content with its own services.
    contentUpdates.MarkInstalled(update.ContentId, update.RemoteVersion, update.Hash);
}

contentUpdates.SaveState();
```

Unknown ids return `null` from `GetResult`. Invalid entries with null, empty, or whitespace ids are ignored during manifest and state normalization. Duplicate ids use a deterministic "last valid entry wins" rule.

## Editor Setup

Menu item:

```text
Tools/RebelKaijus/Content Updates/Create Content Updates Setup
```

Default generated scripts:

```text
Assets/Scripts/Systems/ContentUpdates/
   ContentUpdateSystemInstaller.cs
   ContentUpdateIds.cs
   ExampleSemVerContentVersionComparer.cs

Assets/Scripts/ContentUpdates/
   PersistentDataPathContentStateProvider.cs
```

Generated scripts are project-side editable code. They are not part of the runtime package.

## Project-Side Templates

The package includes templates for common project implementations while keeping runtime clean.

`PersistentDataPathContentStateProvider` is generated into the Unity project and stores `ContentUpdateState` as JSON at:

```text
Application.persistentDataPath/ContentUpdates/content_update_state.json
```

That generated class belongs to the importing project, not the package runtime. Projects can modify it to add encryption, custom paths, backups, cloud sync, migrations, telemetry, or different error handling.

## Migration Notes

The previous constructor remains source-compatible:

```csharp
new ContentUpdateSystem(versionComparer);
```

It now uses `InMemoryContentStateProvider` automatically. To persist through the system, pass an `IContentStateProvider`:

```csharp
new ContentUpdateSystem(versionComparer, stateProvider);
```

Projects that previously called `ImportState(savedState)` and `ExportState()` can continue to do so. New code can use `ReloadState()` and `SaveState()` when state should flow through the injected provider.

## Architecture Rules

- Content Updates owns update comparison and installed content state only.
- Runtime code must remain reusable and project-independent.
- Project-specific manifest providers, downloaders, installers, persistence services, and UI controllers belong in project scripts.
- Other systems should depend on `IContentUpdateSystem`, not concrete `ContentUpdateSystem`.
- Use `IContentVersionComparer` for project-specific version logic.
- Use `IContentStateProvider` for project-specific state loading and saving.
- Use templates for project-specific implementations.
- Do not add project-specific code to Runtime.
- Avoid scene references and `MonoBehaviour` in runtime system logic.

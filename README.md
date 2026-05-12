# RebelKaijus Content Updates

`com.rebelkaijus.contentupdates` compares a remote content description with local installed content state. It answers what is installed, missing, outdated, removed from the manifest, and pending update.

The runtime package is intentionally implementation-agnostic. It does not download content, save files, use `PlayerPrefs`, use `Application.persistentDataPath`, call Addressables, know about a CDN, render UI, or reference project-specific code. The only package dependency is `com.rebelkaijus.core`.

This package is developed locally under `LocalPackages` because this Unity project acts as the package-authoring workspace. Each package in this folder is intended to be able to live as its own repository.

## Package Info

- Package name: `com.rebelkaijus.contentupdates`
- Display name: `RebelKaijus Content Updates`
- Current version: `0.3.0`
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
      IContentManifestProvider.cs
   Data/
      ContentManifest.cs
      ContentManifestEntry.cs
      ContentUpdateState.cs
      InstalledContentEntry.cs
      ContentUpdateResult.cs
      ContentUpdateStatus.cs
   State/
      InMemoryContentStateProvider.cs
   Manifest/
      InMemoryContentManifestProvider.cs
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

## Manifest Loading

`IContentManifestProvider` controls how the current remote content description is loaded:

```csharp
public interface IContentManifestProvider
{
    IEnumerator LoadManifest(
        Action<ContentManifest> onLoaded,
        Action<string> onFailed);
}
```

By default, `ContentUpdateSystem` uses `InMemoryContentManifestProvider`. It stores an optional manifest clone and is useful for tests, editor setup, and manual workflows.

`ReloadManifest()` asks the injected provider to load a manifest. When loading succeeds, the system calls `SetManifest(manifest)` internally and then invokes `onCompleted`. When loading fails, it invokes `onFailed` with the provider error.

`SetManifest(ContentManifest manifest)` and `ClearManifest()` are still available. Use them when another project service owns manifest loading and simply wants to pass the result into the content update system.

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

    protected override IContentManifestProvider CreateManifestProvider()
    {
        return new RemoteJsonContentManifestProvider("https://your-domain.com/content-updates/manifest.json");
    }
}
```

## Runtime Usage

```csharp
IContentUpdateSystem contentUpdates = new ContentUpdateSystem(
    new ExampleSemVerContentVersionComparer(),
    new InMemoryContentStateProvider(),
    new InMemoryContentManifestProvider(remoteManifest));

contentUpdates.Initialize();
yield return contentUpdates.ReloadManifest();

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
   RemoteJsonContentManifestProvider.cs
```

Generated scripts are project-side editable code. They are not part of the runtime package.

## Project-Side Templates

The package includes templates for common project implementations while keeping runtime clean.

`PersistentDataPathContentStateProvider` is generated into the Unity project and stores `ContentUpdateState` as JSON at:

```text
Application.persistentDataPath/ContentUpdates/content_update_state.json
```

That generated class belongs to the importing project, not the package runtime. Projects can modify it to add encryption, custom paths, backups, cloud sync, migrations, telemetry, or different error handling.

`RemoteJsonContentManifestProvider` is also generated into the Unity project. It uses `UnityWebRequest.Get` and `Newtonsoft.Json` to load a JSON `ContentManifest` from a URL such as:

```text
https://your-domain.com/content-updates/manifest.json
```

That generated class also belongs to the importing project, not the package runtime. Projects can replace the placeholder URL, add authentication, retries, caching, validation, custom headers, CDN routing, or a different serializer.

## Migration Notes

The previous constructor remains source-compatible:

```csharp
new ContentUpdateSystem(versionComparer);
```

It now uses `InMemoryContentStateProvider` and `InMemoryContentManifestProvider` automatically. To persist through the system or let the system load manifests, pass providers:

```csharp
new ContentUpdateSystem(versionComparer, stateProvider, manifestProvider);
```

Projects that previously called `ImportState(savedState)`, `ExportState()`, and `SetManifest(remoteManifest)` can continue to do so. New code can use `ReloadState()`, `SaveState()`, and `ReloadManifest()` when state and manifest loading should flow through injected providers.

## Architecture Rules

- Content Updates owns update comparison, current manifest, and installed content state only.
- Runtime code must remain reusable and project-independent.
- Project-specific manifest providers, downloaders, installers, persistence services, and UI controllers belong in project scripts.
- Other systems should depend on `IContentUpdateSystem`, not concrete `ContentUpdateSystem`.
- Use `IContentVersionComparer` for project-specific version logic.
- Use `IContentStateProvider` for project-specific state loading and saving.
- Use `IContentManifestProvider` for project-specific manifest loading.
- Use templates for project-specific implementations.
- Do not add project-specific code to Runtime.
- Avoid scene references and `MonoBehaviour` in runtime system logic.

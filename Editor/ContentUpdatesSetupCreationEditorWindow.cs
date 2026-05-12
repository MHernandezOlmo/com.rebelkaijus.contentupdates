using System.IO;
using UnityEditor;
using UnityEngine;

namespace RebelKaijus.ContentUpdates.Editor
{
    public class ContentUpdatesSetupCreationEditorWindow : EditorWindow
    {
        private const string PackageTemplateRoot = "Packages/com.rebelkaijus.contentupdates/Editor/Templates";
        private const string LocalTemplateRoot = "LocalPackages/com.rebelkaijus.contentupdates/Editor/Templates";
        private const string PersistentDataPathStateProviderPath = "Assets/Scripts/ContentUpdates/PersistentDataPathContentStateProvider.cs";
        private const string RemoteJsonManifestProviderPath = "Assets/Scripts/ContentUpdates/RemoteJsonContentManifestProvider.cs";

        private string targetRoot = "Assets/Scripts/Systems/ContentUpdates";
        private bool createInstaller = true;
        private bool createContentIds = true;
        private bool createExampleSemVerComparer = true;
        private bool createPersistentDataPathStateProvider = true;
        private bool createRemoteJsonManifestProvider = true;

        [MenuItem("Tools/RebelKaijus/Content Updates/Create Content Updates Setup")]
        public static void Open()
        {
            GetWindow<ContentUpdatesSetupCreationEditorWindow>("Create Content Updates Setup");
        }

        private void OnGUI()
        {
            GUILayout.Label("Content Updates Setup Generator", EditorStyles.boldLabel);

            targetRoot = EditorGUILayout.TextField("Target Root", targetRoot);

            GUILayout.Space(8);

            createInstaller = EditorGUILayout.Toggle("Create Installer", createInstaller);
            createContentIds = EditorGUILayout.Toggle("Create ContentUpdateIds", createContentIds);
            createExampleSemVerComparer = EditorGUILayout.Toggle("Create SemVer Comparer", createExampleSemVerComparer);
            createPersistentDataPathStateProvider = EditorGUILayout.Toggle("Create PersistentDataPath State Provider", createPersistentDataPathStateProvider);
            createRemoteJsonManifestProvider = EditorGUILayout.Toggle("Create Remote JSON Manifest Provider", createRemoteJsonManifestProvider);

            GUILayout.Space(12);

            if (GUILayout.Button("Create Content Updates Setup"))
                CreateContentUpdatesSetup();
        }

        private void CreateContentUpdatesSetup()
        {
            Directory.CreateDirectory(targetRoot);
            bool createdAnyFile = false;

            if (createInstaller)
                createdAnyFile |= CopyInstallerTemplate();

            if (createContentIds)
                createdAnyFile |= CopyTemplate("ContentUpdateIds.cs.template", "ContentUpdateIds.cs");

            if (createExampleSemVerComparer)
                createdAnyFile |= CopyTemplate("ExampleSemVerContentVersionComparer.cs.template", "ExampleSemVerContentVersionComparer.cs");

            if (createPersistentDataPathStateProvider)
                createdAnyFile |= CopyTemplateToPath("PersistentDataPathContentStateProvider.cs.template", PersistentDataPathStateProviderPath);

            if (createRemoteJsonManifestProvider)
                createdAnyFile |= CopyTemplateToPath("RemoteJsonContentManifestProvider.cs.template", RemoteJsonManifestProviderPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (createdAnyFile)
                Debug.Log("Content Updates setup created.");
        }

        private bool CopyTemplate(string templateName, string outputName)
        {
            string outputPath = $"{targetRoot}/{outputName}";

            if (File.Exists(outputPath))
            {
                Debug.LogWarning($"{outputPath} already exists. Skipping.");
                return false;
            }

            if (!TryReadTemplate(templateName, out string templateContent))
                return false;

            File.WriteAllText(outputPath, templateContent);
            return true;
        }

        private bool CopyInstallerTemplate()
        {
            string outputPath = $"{targetRoot}/ContentUpdateSystemInstaller.cs";

            if (File.Exists(outputPath))
            {
                Debug.LogWarning($"{outputPath} already exists. Skipping.");
                return false;
            }

            if (!TryReadTemplate("ContentUpdateSystemInstaller.cs.template", out string templateContent))
                return false;

            templateContent = templateContent.Replace(
                "{{STATE_PROVIDER_OVERRIDE}}",
                createPersistentDataPathStateProvider ? GetPersistentDataPathStateProviderOverride() : string.Empty);

            templateContent = templateContent.Replace(
                "{{MANIFEST_PROVIDER_OVERRIDE}}",
                createRemoteJsonManifestProvider ? GetRemoteJsonManifestProviderOverride() : string.Empty);

            File.WriteAllText(outputPath, templateContent);
            return true;
        }

        private bool CopyTemplateToPath(string templateName, string outputPath)
        {
            string directory = Path.GetDirectoryName(outputPath);

            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            if (File.Exists(outputPath))
            {
                Debug.LogWarning($"{outputPath} already exists. Skipping.");
                return false;
            }

            if (!TryReadTemplate(templateName, out string templateContent))
                return false;

            File.WriteAllText(outputPath, templateContent);
            return true;
        }

        private static string GetPersistentDataPathStateProviderOverride()
        {
            return @"    protected override IContentStateProvider CreateStateProvider()
    {
        return new PersistentDataPathContentStateProvider();
    }

";
        }

        private static string GetRemoteJsonManifestProviderOverride()
        {
            return @"    protected override IContentManifestProvider CreateManifestProvider()
    {
        return new RemoteJsonContentManifestProvider(""https://your-domain.com/content-updates/manifest.json"");
    }

";
        }

        private static bool TryReadTemplate(string templateName, out string templateContent)
        {
            string packagePath = $"{PackageTemplateRoot}/{templateName}";
            string localPath = $"{LocalTemplateRoot}/{templateName}";

            if (File.Exists(packagePath))
            {
                templateContent = File.ReadAllText(packagePath);
                return true;
            }

            if (File.Exists(localPath))
            {
                templateContent = File.ReadAllText(localPath);
                return true;
            }

            Debug.LogError($"Template not found: {packagePath} or {localPath}");
            templateContent = null;
            return false;
        }
    }
}

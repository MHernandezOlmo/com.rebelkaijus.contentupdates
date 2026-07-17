using System.IO;
using UnityEditor;
using UnityEngine;

namespace RebelKaijus.ContentUpdates.Editor
{
    public class ContentUpdatesSetupCreationEditorWindow : EditorWindow
    {
        private const string PackageTemplateRoot = "Packages/com.rebelkaijus.contentupdates/Editor/Templates";
        private const string LocalTemplateRoot = "LocalPackages/com.rebelkaijus.contentupdates/Editor/Templates";

        private string targetRoot = "Assets/Scripts/Systems/ContentUpdates";
        private bool createContentUpdateData = true;
        private bool createContentUpdateSystemExtensions = true;
        private bool createInstaller = true;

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

            createContentUpdateData = EditorGUILayout.Toggle("Create ContentUpdateData", createContentUpdateData);
            createContentUpdateSystemExtensions = EditorGUILayout.Toggle("Create ContentUpdateSystemExtensions", createContentUpdateSystemExtensions);
            createInstaller = EditorGUILayout.Toggle("Create Installer", createInstaller);

            GUILayout.Space(12);

            if (GUILayout.Button("Create Content Updates Setup"))
                CreateContentUpdatesSetup();
        }

        private void CreateContentUpdatesSetup()
        {
            Directory.CreateDirectory(targetRoot);
            bool createdAnyFile = false;

            if (createContentUpdateData)
                createdAnyFile |= CopyTemplate("ContentUpdateData.cs.template", "ContentUpdateData.cs");

            if (createContentUpdateSystemExtensions)
                createdAnyFile |= CopyTemplate("ContentUpdateSystemExtensions.cs.template", "ContentUpdateSystemExtensions.cs");

            if (createInstaller)
                createdAnyFile |= CopyTemplate("ContentUpdateSystemInstaller.cs.template", "ContentUpdateSystemInstaller.cs");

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

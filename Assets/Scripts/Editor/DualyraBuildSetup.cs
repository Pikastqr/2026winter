using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace DoubleMouse.Editor
{
    [InitializeOnLoad]
    public static class DualyraBuildSetup
    {
        private const string ProductName = "Dualyra";
        private const string IconPath = "Assets/AppIcon.png";

        static DualyraBuildSetup()
        {
            EditorApplication.delayCall += ApplyIfNeeded;
        }

        private static void ApplyIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }
            Apply(false);
        }

        [MenuItem("Dualyra/Apply Product Name & App Icon")]
        public static void ApplyFromMenu()
        {
            Apply(true);
        }

        private static void Apply(bool forceLog)
        {
            bool changed = false;

            if (PlayerSettings.productName != ProductName)
            {
                PlayerSettings.productName = ProductName;
                changed = true;
            }

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
            {
                var currentIcons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
                bool matches = currentIcons != null && currentIcons.Length > 0 && currentIcons[0] == icon;
                if (!matches)
                {
                    PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                    changed = true;
                }
            }
            else if (forceLog)
            {
                Debug.LogWarning($"[DualyraBuildSetup] Icon not found at {IconPath}");
            }

            if (changed)
            {
                AssetDatabase.SaveAssets();
                Debug.Log("[DualyraBuildSetup] Applied product name 'Dualyra' and default app icon.");
            }
            else if (forceLog)
            {
                Debug.Log("[DualyraBuildSetup] Product name and app icon are already up to date.");
            }
        }
    }
}

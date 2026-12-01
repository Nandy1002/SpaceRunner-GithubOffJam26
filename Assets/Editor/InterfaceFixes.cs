using SpaceRunner.Campaign;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceRunner.Editor
{
    public static class InterfaceFixes
    {
        // Primary actions (START RUN, ENTER SECTOR, NEXT) use an amber tint over a white image with
        // dark ink labels. A re-run art pass had set the image to dark navy, hiding the labels.
        [MenuItem("Space Runner/Campaign/Restore Primary Button Colours")]
        public static void RestorePrimaryButtons()
        {
            const string path = "Assets/Prefabs/Campaign/CampaignInterface.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var ui = root.GetComponent<CampaignUI>();
            foreach (var button in new[] { ui.continueButton, ui.launchButton, ui.nextButton })
            {
                if (button == null) continue;
                if (button.targetGraphic is Image image) image.color = Color.white;
                var colors = button.colors;
                colors.normalColor = new Color(.96f, .65f, .29f);
                colors.highlightedColor = new Color(1, .77f, .43f);
                colors.selectedColor = new Color(1, .74f, .39f);
                colors.pressedColor = new Color(.78f, .47f, .18f);
                colors.disabledColor = new Color(.42f, .45f, .44f, .35f);
                button.colors = colors;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("PRIMARY_BUTTONS_RESTORED");
        }
    }
}

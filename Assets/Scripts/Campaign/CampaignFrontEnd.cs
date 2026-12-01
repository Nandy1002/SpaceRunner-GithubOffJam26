using UnityEngine;

namespace SpaceRunner.Campaign
{
    public sealed class CampaignFrontEnd : MonoBehaviour
    {
        public CampaignCatalog catalog;
        public GameObject presentationRoot;
        private void Start()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (InputManager.Instance != null)
            {
                InputManager.Instance.GameplayInputBlocked = true;
                InputManager.Instance.CursorExternallyManaged = true;
            }
            Audio.GameAudio.Ensure(catalog.audioPrefab);
            var view = Instantiate(catalog.interfacePrefab);
            view.Initialize(catalog, null);
            view.SetMenuPresentation(presentationRoot);
        }
    }
}

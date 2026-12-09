#if MAX && (DEVELOPMENT_BUILD || UNITY_EDITOR)
namespace ThirdPartyService.ServiceImplementation.AdsService.AppLovin.Dev
{
    using System;
    using UnityEngine;
    using VContainer.Unity;
    using Object = UnityEngine.Object;

    // Development builds and the Editor only: a small "MAX" button on the left edge that opens
    // MAX's Mediation Debugger, to check on a device that every network initializes.
    public class MAXDevPanelInstaller : IStartable, IDisposable
    {
        private GameObject panelObject;

        public void Start()
        {
            this.panelObject = new GameObject(nameof(MAXDevPanel));
            Object.DontDestroyOnLoad(this.panelObject);
            this.panelObject.AddComponent<MAXDevPanel>();
        }

        public void Dispose()
        {
            if (this.panelObject != null) Object.Destroy(this.panelObject);
        }
    }

    public class MAXDevPanel : MonoBehaviour
    {
        private void OnGUI()
        {
            var unit = Mathf.Max(24f, Screen.height / 40f);
            GUI.skin.button.fontSize = (int)(unit * 0.6f);
            if (GUI.Button(new Rect(0, Screen.height * 0.45f, unit * 3f, unit * 1.5f), "MAX"))
            {
                if (MaxSdk.IsInitialized()) MaxSdk.ShowMediationDebugger();
                else Debug.Log("[MAX] Mediation Debugger needs the SDK initialized.");
            }
        }
    }
}
#endif

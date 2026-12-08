using UnityEngine;

namespace SheepCircle
{
    /// <summary>
    /// Makes sure the portrait helpers exist in a player build. PortraitMobileAutoSetup
    /// only adds them while the editor has the scene open, and only in memory, so a
    /// scene that was never re-saved would ship with the fixed landscape camera and
    /// no notch handling.
    /// </summary>
    static class MobileBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic && cam.GetComponent<MobileCameraScaler>() == null)
                cam.gameObject.AddComponent<MobileCameraScaler>();

            // Find through the HUD, not by name: PlayHud is switched off while the
            // title card is up, and GameObject.Find skips inactive objects.
            HUD hud = Object.FindFirstObjectByType<HUD>(FindObjectsInactive.Include);
            if (hud == null) return;

            Transform playHud = hud.transform.Find("PlayHud");
            if (playHud != null && playHud.GetComponent<SafeAreaFitter>() == null)
                playHud.gameObject.AddComponent<SafeAreaFitter>();
        }
    }
}

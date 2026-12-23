using UnityEngine;

namespace MidnightPump
{
    /// <summary>
    /// Entry point for the pre-wired scene. Builds the playable station at runtime
    /// if the editor generator has not already authored it, and also covers a
    /// freshly opened project before the one-click scene tool has been run.
    /// </summary>
    public class MidnightPumpBootstrap : MonoBehaviour
    {
        public bool BuildOnStart = true;
        static bool _started;

        async void Start()
        {
            if (!BuildOnStart || _started) return;
            _started = true;
            Application.targetFrameRate = 72;
            QualitySettings.vSyncCount = 0;
            await WorldAssembler.AssembleAsync(transform);
        }

        void OnDestroy()
        {
            _started = false;
        }
    }
}

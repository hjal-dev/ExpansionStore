using UnityEngine;

namespace ExpansionStore.Store
{
    public class ExpansionsButtonKeeper : MonoBehaviour
    {
        private const int EVERY_FRAME_FOR = 60;
        private const float SLOW_INTERVAL = 0.5f;

        private int _framesSinceShown;
        private float _nextSlowRefresh;

        private void OnEnable()
        {
            _framesSinceShown = 0;
        }

        private void LateUpdate()
        {
            if (_framesSinceShown < EVERY_FRAME_FOR)
            {
                _framesSinceShown++;
                ExpansionsButton.Refresh();
                return;
            }

            if (Time.unscaledTime >= _nextSlowRefresh)
            {
                _nextSlowRefresh = Time.unscaledTime + SLOW_INTERVAL;
                ExpansionsButton.Refresh();
            }
        }
    }
}

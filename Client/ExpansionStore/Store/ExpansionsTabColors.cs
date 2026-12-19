using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpansionStore.Store
{
    public class ExpansionsTabColors : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float FADE_IN_SECONDS = 0.25f;

        private static readonly Color BackgroundIdle = new Color32(0x54, 0x58, 0x5B, 0x26);
        private static readonly Color IconIdle = new Color32(0xFF, 0xA6, 0x00, 0xFF);
        private static readonly Color LabelIdle = new Color32(0xC5, 0xC3, 0xB2, 0xFF);
        private static readonly Color BackgroundHover = new Color32(0x9E, 0x9C, 0x90, 0xFF);
        private static readonly Color IconHover = new Color32(0x00, 0x00, 0x00, 0xFF);
        private static readonly Color LabelHover = new Color32(0x00, 0x00, 0x00, 0xFF);

        public Image Icon;
        public TMP_Text Label;
        public Image Background;

        private bool _hovered;
        private bool _fading;
        private float _blend;

        private void Start()
        {
            Behaviour animator = GetComponent("Animator") as Behaviour;
            if (animator != null)
            {
                animator.enabled = false;
            }

            Apply(0f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _blend = 0f;
            _fading = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _fading = false;
            _blend = 0f;
            Apply(0f);
        }

        private void OnDisable()
        {
            _hovered = false;
            _fading = false;
            _blend = 0f;
            Apply(0f);
        }

        private void LateUpdate()
        {
            if (!_fading || !_hovered)
            {
                return;
            }

            _blend = Mathf.MoveTowards(_blend, 1f, Time.unscaledDeltaTime / FADE_IN_SECONDS);
            Apply(_blend);
            if (_blend >= 1f)
            {
                _fading = false;
            }
        }

        private void Apply(float blend)
        {
            if (Background != null)
            {
                Background.color = Color.Lerp(BackgroundIdle, BackgroundHover, blend);
            }

            if (Icon != null)
            {
                Icon.color = Color.Lerp(IconIdle, IconHover, blend);
            }

            if (Label != null)
            {
                Label.color = Color.Lerp(LabelIdle, LabelHover, blend);
            }
        }
    }
}

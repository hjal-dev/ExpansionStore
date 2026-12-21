using Comfort.Common;
using EFT.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpansionStore.Store
{
    public class ExpansionsHeroHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private const float ANIMATION_SECONDS = 0.25f;
        private const float DESCRIPTION_FADE_SECONDS = 0.5f;
        private const float DESCRIPTION_MIN_ALPHA = 0.8f;
        private const float GLOW_FADE_SECONDS = 0.2f;

        private static readonly Color LabelIdle = new Color32(0xFF, 0xA8, 0x00, 0xCC);
        private static readonly Color LabelHover = new Color32(0xFF, 0xA8, 0x00, 0xFF);

        public Image GlowHover;
        public TextMeshProUGUI Label;
        public CanvasGroup Description;
        public Image Figure;
        public Sprite[] Frames;
        // Looked up by name at play time: EmbeddedAssets rebuilds clips after an audio reset (raid end).
        private const string HOVER_SOUND = "shop_entrance_hover";
        private const string CLICK_SOUND = "shop_entrance_click";

        private bool _hovered;
        private float _hoveredFor;
        private float _glow;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            _hoveredFor = 0f;
            Play(HOVER_SOUND);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            ShowFrame(0);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            Play(CLICK_SOUND);
            StoreLauncher.Open();
        }

        private void OnDisable()
        {
            _hovered = false;
            _glow = 0f;
            ShowFrame(0);
            Apply();
            if (Description != null)
            {
                Description.alpha = DESCRIPTION_MIN_ALPHA;
            }
        }

        private void Update()
        {
            float step = Time.unscaledDeltaTime;

            float glowTarget = _hovered ? 1f : 0f;
            _glow = Mathf.MoveTowards(_glow, glowTarget, step / GLOW_FADE_SECONDS);
            Apply();

            if (Description != null)
            {
                float target = _hovered ? 1f : DESCRIPTION_MIN_ALPHA;
                float speed = (1f - DESCRIPTION_MIN_ALPHA) / DESCRIPTION_FADE_SECONDS;
                Description.alpha = Mathf.MoveTowards(Description.alpha, target, step * speed);
            }

            if (_hovered && Frames != null && Frames.Length > 0)
            {
                _hoveredFor += step;
                int frame = Mathf.Min(Frames.Length - 1, (int)(_hoveredFor / ANIMATION_SECONDS * Frames.Length));
                ShowFrame(frame);
            }
        }

        private void Apply()
        {
            if (GlowHover != null)
            {
                Color colour = GlowHover.color;
                colour.a = _glow;
                GlowHover.color = colour;
            }

            if (Label != null)
            {
                Label.color = Color.Lerp(LabelIdle, LabelHover, _glow);
            }
        }

        private void ShowFrame(int index)
        {
            if (Figure == null || Frames == null || index < 0 || index >= Frames.Length || Frames[index] == null)
            {
                return;
            }

            Figure.sprite = Frames[index];
        }

        private static void Play(string name)
        {
            if (!Singleton<GUISounds>.Instantiated)
            {
                return;
            }

            AudioClip clip = EmbeddedAssets.Clip(name);
            if (clip != null)
            {
                Singleton<GUISounds>.Instance.PlaySound(clip);
            }
        }
    }
}

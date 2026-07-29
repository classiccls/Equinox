using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Gameplay.Characters.UI
{
    /// <summary>
    /// Binds the shared HP-bar prefab to a CharacterHealth component.
    /// </summary>
    public sealed class HealthBarView : MonoBehaviour
    {
        [SerializeField] private CharacterHealth character;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private RectTransform barFront;
        [SerializeField] private float minTop;
        [SerializeField] private float maxTop = 300f;

        private void Awake()
        {
            if (character == null)
                character = GetComponentInParent<CharacterHealth>();
            if (hpText == null)
                hpText = GetComponentInChildren<TMP_Text>();
            if (barFront == null)
            {
                Transform bar = transform.Find("BarFront");
                if (bar != null)
                    barFront = bar.GetComponent<RectTransform>();
            }
        }

        private void OnEnable()
        {
            if (character != null)
                character.OnHealthChanged += UpdateUI;
        }

        private void OnDisable()
        {
            if (character != null)
                character.OnHealthChanged -= UpdateUI;
        }

        private void Start()
        {
            if (character != null)
                UpdateUI(character.CurrentHp, character.MaxHp);
        }

        private void UpdateUI(int current, int maximum)
        {
            if (hpText != null)
                hpText.text = $"{current}/{maximum}";
            if (barFront == null)
                return;

            float ratio =
                maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
            Image frontImage = barFront.GetComponent<Image>();
            if (frontImage != null)
                frontImage.enabled = ratio > 0f;

            RectTransform container = barFront.parent as RectTransform;
            float fallbackHeight = Mathf.Max(0f, maxTop - minTop);
            float barHeight =
                container != null && container.rect.height > 0.01f
                    ? container.rect.height
                    : fallbackHeight;
            Vector2 offsetMax = barFront.offsetMax;
            offsetMax.y = -Mathf.Lerp(barHeight, 0f, ratio);
            barFront.offsetMax = offsetMax;
        }
    }
}

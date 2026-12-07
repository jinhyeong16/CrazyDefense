using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class HeroAbilityRow : BaseComponent
    {
        public static readonly PrefabAuto<HeroAbilityRow> Auto = PrefabAuto.Get<HeroAbilityRow>("UI/Components/HeroAbilityRow");

        [SerializeField] private Image _background;
        [SerializeField] private Image _levelBox;
        [SerializeField] private TextMeshProUGUI _levelText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private GameObject _lockIcon;
        [SerializeField] private Color _unlockedColor = new Color(0.84f, 0.76f, 0.6f);
        [SerializeField] private Color _unlockedBoxColor = new Color(0.72f, 0.62f, 0.45f);
        [SerializeField] private Color _unlockedTextColor = new Color(0.23f, 0.17f, 0.07f);
        [SerializeField] private Color _lockedColor = new Color(0.2f, 0.18f, 0.2f);
        [SerializeField] private Color _lockedBoxColor = new Color(0.14f, 0.13f, 0.15f);
        [SerializeField] private Color _lockedTextColor = new Color(0.65f, 0.63f, 0.66f);

        public void Set(HeroAbilityData ability, bool unlocked)
        {
            var text = string.IsNullOrEmpty(ability.PassiveName) ? ability.Description : $"[{ability.PassiveName}] {ability.Description}";
            Set(ability.NeedLevel, text, unlocked);
        }

        // 풀린 줄은 밝은 바탕에 자물쇠가 없고, 못 푼 줄은 어두운 바탕에 자물쇠가 붙는다
        public void Set(int needLevel, string text, bool unlocked)
        {
            _levelText.text = Localization.GetString(LocalKey.Hero_AbilityLevel, needLevel);
            _descriptionText.text = text;
            _lockIcon.SetActive(unlocked == false);
            _background.color = unlocked ? _unlockedColor : _lockedColor;
            _levelBox.color = unlocked ? _unlockedBoxColor : _lockedBoxColor;
            var textColor = unlocked ? _unlockedTextColor : _lockedTextColor;
            _levelText.color = textColor;
            _descriptionText.color = textColor;
        }
    }
}

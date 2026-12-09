using TMPro;
using UnityEngine;
using Game.UIFramework;

namespace Game.World
{
    public class UnitHealthBar : BaseComponent
    {
        public const string Path = "World/UnitHealthBar";

        [SerializeField] private Transform _fill;
        [SerializeField] private SpriteRenderer _fillRenderer;
        [SerializeField] private TextMeshPro _text;

        private int _shownHealth;

        public void Bind(Transform parent, Vector3 position, float scale, Color color)
        {
            CachedTransform.SetParent(parent, false);
            CachedTransform.localPosition = position;
            CachedTransform.localScale = Vector3.one * scale;
            _fillRenderer.color = color;
            _shownHealth = -1;
        }

        public void Refresh(double health, double maxHealth, bool isVisible)
        {
            gameObject.SetActive(isVisible);
            _fill.localScale = new Vector3(Mathf.Clamp01((float)(health / maxHealth)), 1f, 1f);
            var shown = Mathf.CeilToInt((float)health);
            if (shown != _shownHealth)
            {
                _shownHealth = shown;
                _text.SetText("{0}", shown);
            }
        }
    }
}

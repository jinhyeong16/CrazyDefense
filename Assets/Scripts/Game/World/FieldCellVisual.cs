using TMPro;
using UnityEngine;
using Game.Battle;
using Game.Core;
using Game.UI;
using Game.UIFramework;
using Game.Utility;

namespace Game.World
{
    public class FieldCellVisual : BaseComponent
    {
        public const string Path = "World/FieldCellVisual";
        [SerializeField] private SpriteRenderer _renderer;

        private bool _isAtlasApplied;

        public void Place(FieldCell cell)
        {
            if (_isAtlasApplied == false)
            {
                _isAtlasApplied = true;
                BattleHelper.ApplyAtlasShapes(new[] { _renderer });
            }
            CachedTransform.localPosition = new Vector3((float)cell.X, -(float)cell.Y, 0f);
            CachedTransform.localRotation = Quaternion.identity;
            CachedTransform.localScale = Vector3.one;
            _renderer.size = Vector2.one * ((float)cell.Radius * 2f * GameRoot.Instance.BattleConfigDataContainer.Data.FieldCellGapRate);
        }

        public void SetColor(Color color)
        {
            _renderer.color = color;
        }
    }
}

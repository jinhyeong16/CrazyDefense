using UnityEngine;
using UnityEngine.UI;
using Game.UIFramework;

namespace Game.UI
{
    public class SlotBulb : BaseComponent
    {
        public static readonly PrefabAuto<SlotBulb> Auto = PrefabAuto.Get<SlotBulb>("UI/Components/SlotBulb");

        [SerializeField] private Image _image;

        public void SetAlpha(float alpha)
        {
            _image.canvasRenderer.SetAlpha(alpha);
        }
    }
}

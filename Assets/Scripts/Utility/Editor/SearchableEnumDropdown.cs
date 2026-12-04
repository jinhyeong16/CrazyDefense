using System;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Game.Utility
{
    public class SearchableEnumDropdown : AdvancedDropdown
    {
        private string[] _displayNameArray;
        private Action<int> _onSelected;

        public SearchableEnumDropdown(AdvancedDropdownState state, string[] displayNames, Action<int> onSelected)
            : base(state)
        {
            _displayNameArray = displayNames;
            _onSelected = onSelected;
            minimumSize = new Vector2(0f, 320f);
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem("Enum");
            for(int i = 0; i < _displayNameArray.Length; ++i)
            {
                root.AddChild(new EnumDropdownItem(_displayNameArray[i], i));
            }

            return root;
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            if (item is EnumDropdownItem enumItem)
            {
                _onSelected?.Invoke(enumItem.Index);
            }
        }

        private class EnumDropdownItem : AdvancedDropdownItem
        {
            public int Index { get; }

            public EnumDropdownItem(string displayName, int index) : base(displayName)
            {
                Index = index;
            }
        }
    }
}

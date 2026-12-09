using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Battle;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;

namespace Game.UI
{
    public class CraftPanel : BaseComponent, IRecyclableScrollDataSource
    {
        [SerializeField] private RectTransform _cardRect;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private IconTile[] _materialTileArray;
        [SerializeField] private Image _resultIcon;
        [SerializeField] private Button _summonButton;
        [SerializeField] private RecyclableGrid _list;

        private List<CraftEntry> _entryList = new List<CraftEntry>(32);
        private HeroData _selectedHero;
        private int _signature;

        public void Open()
        {
            _selectedHero = null;
            _signature = 0;
            gameObject.SetActive(true);
            Refresh();
            _list.ScrollToIndex(0);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            var manager = BattleHelper.Manager;
            manager.BuildCraftList(_entryList);

            var selected = FindSelected();
            _selectedHero = selected?.Hero;
            var signature = GetSignature(manager.CanAct);
            if (signature == _signature)
            {
                return;
            }
            _signature = signature;

            _list.Reload();
            ShowCard(selected, manager.CanAct);
        }

        public int GetItemCount()
        {
            return _entryList.Count;
        }

        public void CreateCell(IRecyclableItem cell, int index)
        {
            var tile = (IconTile)cell;
            var entry = _entryList[index];
            tile.SetHero(entry.Hero);
            tile.SetName(Localization.GetString(LocalKey.Battle_Progress, Mathf.FloorToInt(GetProgress(entry) * 100f)));
            tile.SetState(entry.IsReady, entry.Hero == _selectedHero, false);
            tile.Clicked -= HandleTileClicked;
            tile.Clicked += HandleTileClicked;
        }

        public void Execute()
        {
            HandleSummonClicked();
        }

        protected override void Awake()
        {
            base.Awake();
            _summonButton.onClick.AddListener(HandleSummonClicked);
            _list.Initialize(this);
        }

        private CraftEntry FindSelected()
        {
            for(int i = 0; i < _entryList.Count; ++i)
            {
                if (_entryList[i].Hero == _selectedHero)
                {
                    return _entryList[i];
                }
            }
            return _entryList.Count > 0 ? _entryList[0] : null;
        }

        private int GetSignature(bool canAct)
        {
            var hash = canAct ? 17 : 31;
            hash = hash * 31 + (_selectedHero == null ? 0 : _selectedHero.Id);
            for(int i = 0; i < _entryList.Count; ++i)
            {
                var entry = _entryList[i];
                hash = hash * 31 + entry.Hero.Id;
                hash = hash * 31 + (entry.IsReady ? 1 : 0);
                for(int j = 0; j < entry.MaterialList.Count; ++j)
                {
                    hash = hash * 31 + entry.MaterialList[j].HaveCount;
                }
            }
            return hash;
        }

        private void ShowCard(CraftEntry entry, bool canAct)
        {
            _cardRect.gameObject.SetActive(entry != null);
            if (entry == null)
            {
                return;
            }

            _nameText.text = entry.Hero.Name;
            _resultIcon.sprite = BattleHelper.GetHeroSprite(entry.Hero);
            var isReady = entry.IsReady && canAct;
            _summonButton.interactable = isReady;

            var tileIndex = 0;
            for(int i = 0; i < entry.MaterialList.Count; ++i)
            {
                var material = entry.MaterialList[i];
                for(int n = 0; n < material.NeedCount && tileIndex < _materialTileArray.Length; ++n)
                {
                    var tile = _materialTileArray[tileIndex++];
                    var isOwned = n < material.HaveCount;
                    tile.gameObject.SetActive(true);
                    tile.SetHero(material.Hero);
                    tile.SetName(Localization.GetString(isOwned ? LocalKey.Battle_Owned : LocalKey.Battle_NotOwned));
                    tile.SetState(isOwned, false, isOwned == false);
                }
            }
            for(; tileIndex < _materialTileArray.Length; ++tileIndex)
            {
                _materialTileArray[tileIndex].gameObject.SetActive(false);
            }
        }

        private static float GetProgress(CraftEntry entry)
        {
            var have = 0;
            var need = 0;
            for(int i = 0; i < entry.MaterialList.Count; ++i)
            {
                have += entry.MaterialList[i].HaveCount;
                need += entry.MaterialList[i].NeedCount;
            }
            return need > 0 ? have / (float)need : 0f;
        }

        private void HandleTileClicked(IconTile tile)
        {
            _selectedHero = tile.Hero;
            Refresh();
        }

        private void HandleSummonClicked()
        {
            if (_selectedHero != null)
            {
                BattleHelper.Manager.Craft(_selectedHero);
                Refresh();
            }
        }
    }
}

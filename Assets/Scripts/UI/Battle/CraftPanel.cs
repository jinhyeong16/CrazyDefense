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
    public class CraftPanel : BaseComponent
    {
        [SerializeField] private GameObject _cardRoot;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private IconTile[] _materialTileArray;
        [SerializeField] private Image _resultIcon;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TextMeshProUGUI _actionText;
        [SerializeField] private Transform _listRoot;
        [SerializeField] private Sprite _unknownSprite;

        private List<CraftEntry> _entryList = new List<CraftEntry>(32);
        private List<IconTile> _tileList = new List<IconTile>(32);
        private HeroData _selectedHero;
        private bool _isMerge;
        private int _signature;

        public void Open(bool isMerge)
        {
            _isMerge = isMerge;
            _selectedHero = null;
            _signature = 0;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            ReleaseTiles();
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            var manager = BattleHelper.Manager;
            if (_isMerge)
            {
                manager.BuildMergeList(_entryList);
            }
            else
            {
                manager.BuildCraftList(_entryList);
            }

            var selected = FindSelected();
            _selectedHero = selected?.Hero;
            var signature = GetSignature(manager.CanAct);
            if (signature == _signature)
            {
                return;
            }
            _signature = signature;

            ReleaseTiles();
            for(int i = 0; i < _entryList.Count; ++i)
            {
                var entry = _entryList[i];
                var tile = IconTile.Auto.CreateForUI(_listRoot);
                tile.SetHero(entry.Hero);
                tile.SetState(entry.IsReady, entry == selected, false);
                tile.Clicked += HandleTileClicked;
                _tileList.Add(tile);
            }
            ShowCard(selected, manager.CanAct);
        }

        public void Execute()
        {
            if (_selectedHero == null)
            {
                return;
            }
            if (_isMerge)
            {
                BattleHelper.Manager.Merge(_selectedHero);
            }
            else
            {
                BattleHelper.Manager.Craft(_selectedHero);
            }
            Refresh();
        }

        protected override void Awake()
        {
            base.Awake();
            _actionButton.onClick.AddListener(Execute);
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
            hash = hash * 31 + (_isMerge ? 1 : 2);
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
            _cardRoot.SetActive(entry != null);
            if (entry == null)
            {
                return;
            }

            var resultGradeId = HeroHelper.GetGrade(entry.Hero).MergeResultGradeId;
            _nameText.text = _isMerge ? Localization.GetString(LocalKey.Battle_MergeName, entry.Hero.Name) : entry.Hero.Name;
            _resultIcon.sprite = _isMerge ? _unknownSprite : BattleHelper.GetHeroSprite(entry.Hero);
            _actionText.text = _isMerge
                ? Localization.GetString(LocalKey.Battle_MergeRandom, GameRoot.Instance.GradeDataContainer.Get(resultGradeId).Name)
                : Localization.GetString(LocalKey.Battle_Summon);
            _actionButton.interactable = entry.IsReady && canAct;

            for(int i = 0; i < _materialTileArray.Length; ++i)
            {
                var tile = _materialTileArray[i];
                tile.gameObject.SetActive(i < entry.MaterialList.Count);
                if (i >= entry.MaterialList.Count)
                {
                    continue;
                }
                var material = entry.MaterialList[i];
                var isOwned = material.HaveCount >= material.NeedCount;
                tile.SetHero(material.Hero);
                tile.SetName(material.NeedCount > 1
                    ? Localization.GetString(LocalKey.Battle_Count, material.HaveCount, material.NeedCount)
                    : Localization.GetString(isOwned ? LocalKey.Battle_Owned : LocalKey.Battle_NotOwned));
                tile.SetState(isOwned, false, isOwned == false);
            }
        }

        private void ReleaseTiles()
        {
            for(int i = 0; i < _tileList.Count; ++i)
            {
                _tileList[i].Clicked -= HandleTileClicked;
                IconTile.Auto.Release(_tileList[i]);
            }
            _tileList.Clear();
        }

        private void HandleTileClicked(IconTile tile)
        {
            _selectedHero = tile.Hero;
            Refresh();
        }
    }
}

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
    // 신화 합성 화면. 위에 고른 신화의 재료와 소환 버튼, 아래에 신화 목록
    public class CraftPanel : BaseComponent
    {
        [SerializeField] private RectTransform _cardRect;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private IconTile[] _materialTileArray;
        [SerializeField] private Image _resultIcon;
        [SerializeField] private Button _summonButton;
        [SerializeField] private Transform _listRoot;

        private List<CraftEntry> _entryList = new List<CraftEntry>(32);
        private List<IconTile> _tileList = new List<IconTile>(32);
        private HeroData _selectedHero;
        private int _signature;

        public void Open()
        {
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
            manager.BuildCraftList(_entryList);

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
                tile.SetName(Localization.GetString(LocalKey.Battle_Progress, Mathf.FloorToInt(GetProgress(entry) * 100f)));
                tile.SetState(entry.IsReady, entry == selected, false);
                tile.Clicked += HandleTileClicked;
                _tileList.Add(tile);
            }
            ShowCard(selected, manager.CanAct);
        }

        public void Execute()
        {
            HandleSummonClicked();
        }

        protected override void Awake()
        {
            base.Awake();
            _summonButton.onClick.AddListener(HandleSummonClicked);
        }

        // 고른 것이 없으면 첫 항목을 보여 준다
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
            // 누를 수 있는 버튼은 노란색, 못 누르는 버튼은 회색
            var isReady = entry.IsReady && canAct;
            _summonButton.interactable = isReady;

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

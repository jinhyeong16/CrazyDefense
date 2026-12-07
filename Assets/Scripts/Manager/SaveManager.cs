using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using Game.DataLoader;

namespace Game.Core
{
    public class SaveData
    {
        public int Gem;
        public int OpenStageId = 1;
        public int GreatHeroId; // 0 이면 고른 적 없음
        public int Gold;
        public int MythicStone; // 신화 영웅이 함께 쓰는 강화 재료
        public Dictionary<int, int> HeroLevelDict = new Dictionary<int, int>(32); // 없으면 1레벨
        public Dictionary<int, int> HeroCardDict = new Dictionary<int, int>(32); // 신화를 뺀 영웅의 카드 수
        public Dictionary<int, int> StageIdBestWaveDict = new Dictionary<int, int>(4);
    }

    public class SaveManager : BaseManager
    {
        private SaveData _data;

        public event Action Changed;

        public int Gem => _data.Gem;
        public int OpenStageId => _data.OpenStageId;
        public int GreatHeroId => _data.GreatHeroId;

        public int Gold => _data.Gold;
        public int MythicStone => _data.MythicStone;

        private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        public int GetBestWave(int stageId)
        {
            return _data.StageIdBestWaveDict.TryGetValue(stageId, out var wave) ? wave : 0;
        }

        public void RecordWave(int stageId, int wave)
        {
            if (wave <= GetBestWave(stageId))
            {
                return;
            }
            _data.StageIdBestWaveDict[stageId] = wave;
            Save();
        }

        public void RecordClear(int stageId, int waveCount, int gem, int nextStageId)
        {
            _data.Gem += gem;
            _data.StageIdBestWaveDict[stageId] = waveCount;
            _data.OpenStageId = Math.Max(_data.OpenStageId, nextStageId);
            Save();
        }

        public void SelectGreatHero(int greatHeroId)
        {
            if (_data.GreatHeroId == greatHeroId)
            {
                return;
            }
            _data.GreatHeroId = greatHeroId;
            Save();
        }

        public int GetHeroLevel(int heroId)
        {
            return _data.HeroLevelDict.TryGetValue(heroId, out var level) ? level : 1;
        }

        // 신화는 영웅마다 카드가 아니라 공용 신화석을 센다
        public int GetHeroCard(HeroData hero)
        {
            if (hero.GradeType == GradeType.Mythic)
            {
                return _data.MythicStone;
            }
            return _data.HeroCardDict.TryGetValue(hero.Id, out var count) ? count : 0;
        }

        public void AddGold(int amount)
        {
            _data.Gold += amount;
            Save();
        }

        public void AddHeroCard(HeroData hero, int amount)
        {
            if (hero.GradeType == GradeType.Mythic)
            {
                _data.MythicStone += amount;
            }
            else
            {
                _data.HeroCardDict[hero.Id] = GetHeroCard(hero) + amount;
            }
            Save();
        }

        public bool CanLevelUp(HeroData hero)
        {
            var need = GameRoot.Instance.HeroLevelDataContainer.GetNeed(hero.GradeType, GetHeroLevel(hero.Id));
            return need != null && GetHeroCard(hero) >= need.NeedCard && _data.Gold >= need.NeedGold;
        }

        public bool TryLevelUp(HeroData hero)
        {
            if (CanLevelUp(hero) == false)
            {
                return false;
            }
            var level = GetHeroLevel(hero.Id);
            var need = GameRoot.Instance.HeroLevelDataContainer.GetNeed(hero.GradeType, level);
            _data.Gold -= need.NeedGold;
            if (hero.GradeType == GradeType.Mythic)
            {
                _data.MythicStone -= need.NeedCard;
            }
            else
            {
                _data.HeroCardDict[hero.Id] = GetHeroCard(hero) - need.NeedCard;
            }
            _data.HeroLevelDict[hero.Id] = level + 1;
            Save();
            return true;
        }

        public void Reset()
        {
            _data = new SaveData();
            Save();
        }

        protected override void OnInitialize()
        {
            _data = File.Exists(FilePath) ? JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(FilePath)) : new SaveData();
        }

        private void Save()
        {
            File.WriteAllText(FilePath, JsonConvert.SerializeObject(_data));
            Changed?.Invoke();
        }
    }
}

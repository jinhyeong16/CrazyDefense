using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.Utility;

namespace Game.Battle
{
    public partial class BattleManager
    {
        public int AllyCount
        {
            get
            {
                var count = 0;
                for(int i = 0; i < _unitList.Count; ++i)
                {
                    if (_unitList[i].IsEnemy == false && _unitList[i].IsDead == false)
                    {
                        ++count;
                    }
                }
                return count;
            }
        }

        public bool HasFieldRoom => AllyCount < _cellList.Count;

        public BattleUnit FindAlly(double x, double y)
        {
            BattleUnit best = null;
            var bestDistance = double.MaxValue;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy || unit.IsDead)
                {
                    continue;
                }
                var distance = Distance(unit.X, unit.Y, x, y);
                if (distance < unit.Radius + _config.UnitPickMargin && distance < bestDistance)
                {
                    best = unit;
                    bestDistance = distance;
                }
            }
            return best;
        }

        public bool IsGreatHeroAt(double x, double y)
        {
            return Distance(GreatHeroX, GreatHeroY, x, y) < _config.GreatHeroPickRadius;
        }

        public int FindNearestCell(double x, double y, bool onlyFree)
        {
            var best = -1;
            var bestDistance = double.MaxValue;
            for(int i = 0; i < _cellList.Count; ++i)
            {
                if (onlyFree && FindCellUnit(i) != null)
                {
                    continue;
                }
                var distance = Distance(_cellList[i].X, _cellList[i].Y, x, y);
                if (distance < bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }
            return best;
        }

        public int GetHeroCount(HeroData hero)
        {
            var count = 0;
            for(int i = 0; i < _benchArray.Length; ++i)
            {
                if (_benchArray[i] != null && _benchArray[i].Hero == hero)
                {
                    ++count;
                }
            }
            for(int i = 0; i < _unitList.Count; ++i)
            {
                if (_unitList[i].Hero == hero && _unitList[i].IsDead == false)
                {
                    ++count;
                }
            }
            return count;
        }

        public bool DeployBench(int benchIndex, int cellIndex)
        {
            var unit = _benchArray[benchIndex];
            if (unit == null || CanAct == false)
            {
                return false;
            }
            if (cellIndex < 0)
            {
                cellIndex = FindFreeCell();
            }
            if (HasFieldRoom == false || cellIndex < 0 || FindCellUnit(cellIndex) != null)
            {
                RaiseFloatText(_config.FrontLineX, FieldTop, Localization.GetString(LocalKey.Battle_FieldFull), FloatTextType.Warning);
                return false;
            }

            _benchArray[benchIndex] = null;
            unit.Cooldown = _heroConfig.FirstCooldown;
            PutField(unit, cellIndex);
            return true;
        }

        public bool SellBench(int benchIndex)
        {
            var unit = _benchArray[benchIndex];
            if (unit == null || unit.IsMythic || CanAct == false)
            {
                return false;
            }
            _benchArray[benchIndex] = null;
            AddCoin(_config.SellCoin, _config.FrontLineX, FieldTop);
            return true;
        }

        public bool SellField(BattleUnit unit)
        {
            if (unit == null || unit.IsDead || unit.IsMythic || CanAct == false)
            {
                return false;
            }
            unit.IsDead = true;
            RemoveDeadUnits();
            AddCoin(_config.SellCoin, unit.X, unit.Y - unit.Radius);
            return true;
        }

        public void MoveField(BattleUnit unit, int cellIndex)
        {
            if (unit.IsDead || cellIndex < 0 || Phase == BattlePhaseType.Wave)
            {
                return;
            }
            var other = FindCellUnit(cellIndex);
            if (other != null && other != unit)
            {
                other.CellIndex = unit.CellIndex;
            }
            unit.CellIndex = cellIndex;
        }

        public bool ReturnToBench(BattleUnit unit)
        {
            if (unit.IsDead || Phase == BattlePhaseType.Wave)
            {
                return false;
            }
            var benchIndex = Array.IndexOf(_benchArray, null);
            if (benchIndex < 0)
            {
                RaiseFloatText(unit.X, unit.Y - unit.Radius, Localization.GetString(LocalKey.Battle_BenchFull), FloatTextType.Warning);
                return false;
            }

            _unitList.Remove(unit);
            unit.CellIndex = -1;
            _benchArray[benchIndex] = unit;
            UnitRemoved?.Invoke(unit);
            Touch();
            return true;
        }

        public void BuildCraftList(List<CraftEntry> entryList)
        {
            entryList.Clear();
            var mythicList = GameRoot.Instance.HeroDataContainer.MythicHeroList;
            for(int i = 0; i < mythicList.Count; ++i)
            {
                var entry = BuildCraftEntry(mythicList[i]);
                if (entry != null)
                {
                    entryList.Add(entry);
                }
            }
            entryList.Sort(CompareCraft);
        }

        public void BuildMergeList(List<CraftEntry> entryList)
        {
            entryList.Clear();
            var heroList = GameRoot.Instance.HeroDataContainer.RouletteHeroList;
            for(int i = 0; i < heroList.Count; ++i)
            {
                var hero = heroList[i];
                var count = GetHeroCount(hero);
                if (HeroHelper.GetGrade(hero).MergeResultGradeId == 0 || count < _heroConfig.MergeCount)
                {
                    continue;
                }
                var entry = new CraftEntry { Hero = hero, IsMerge = true, IsReady = true };
                entry.MaterialList.Add(new CraftMaterialEntry { Hero = hero, HaveCount = _heroConfig.MergeCount, NeedCount = _heroConfig.MergeCount });
                entryList.Add(entry);
            }
        }

        public bool Craft(HeroData mythic)
        {
            var entry = BuildCraftEntry(mythic);
            if (entry == null || entry.IsReady == false || CanAct == false)
            {
                return false;
            }

            var toBench = Array.IndexOf(_benchArray, null) >= 0;
            var isFieldFirst = toBench == false && HasFieldRoom == false;
            for(int i = 0; i < entry.MaterialList.Count; ++i)
            {
                Consume(entry.MaterialList[i].Hero, entry.MaterialList[i].NeedCount, isFieldFirst);
            }
            RemoveDeadUnits();

            var unit = CreateAlly(mythic);
            if (toBench || PutField(unit, FindFreeCell()) == false)
            {
                _benchArray[Array.IndexOf(_benchArray, null)] = unit;
            }
            BannerRaised?.Invoke(Localization.GetString(LocalKey.Battle_MythicBorn), mythic.Name);
            Touch();
            return true;
        }

        public bool Merge(HeroData hero)
        {
            var grade = HeroHelper.GetGrade(hero);
            if (grade.MergeResultGradeId == 0 || GetHeroCount(hero) < _heroConfig.MergeCount || CanAct == false)
            {
                return false;
            }

            Consume(hero, _heroConfig.MergeCount, false);
            RemoveDeadUnits();

            var root = GameRoot.Instance;
            var resultGrade = root.GradeDataContainer.Get(grade.MergeResultGradeId);
            var result = RandomUtil.Pick(root.HeroDataContainer.GetGradeList(resultGrade.GradeType));
            GainHero(result);
            BannerRaised?.Invoke(result.Name, Localization.GetString(LocalKey.Battle_MergeName, resultGrade.Name));
            Touch();
            return true;
        }

        private static double Distance(double x1, double y1, double x2, double y2)
        {
            var dx = x2 - x1;
            var dy = y2 - y1;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static int CompareCraft(CraftEntry a, CraftEntry b)
        {
            if (a.IsReady != b.IsReady)
            {
                return a.IsReady ? -1 : 1;
            }
            return GetProgress(b).CompareTo(GetProgress(a));
        }

        private static double GetProgress(CraftEntry entry)
        {
            var have = 0;
            var need = 0;
            for(int i = 0; i < entry.MaterialList.Count; ++i)
            {
                have += entry.MaterialList[i].HaveCount;
                need += entry.MaterialList[i].NeedCount;
            }
            return have / (double)need;
        }

        private CraftEntry BuildCraftEntry(HeroData mythic)
        {
            var heroContainer = GameRoot.Instance.HeroDataContainer;
            var entry = new CraftEntry { Hero = mythic, IsReady = true };
            var hasAny = false;
            var hasFieldMaterial = false;
            for(int i = 0; i < mythic.MaterialHeroIdArray.Length; ++i)
            {
                var material = heroContainer.Get(mythic.MaterialHeroIdArray[i]);
                var index = entry.MaterialList.FindIndex(x => x.Hero == material);
                if (index >= 0)
                {
                    var existing = entry.MaterialList[index];
                    ++existing.NeedCount;
                    entry.MaterialList[index] = existing;
                    continue;
                }
                entry.MaterialList.Add(new CraftMaterialEntry { Hero = material, NeedCount = 1 });
            }

            for(int i = 0; i < entry.MaterialList.Count; ++i)
            {
                var material = entry.MaterialList[i];
                var count = GetHeroCount(material.Hero);
                material.HaveCount = Math.Min(material.NeedCount, count);
                entry.MaterialList[i] = material;
                hasAny |= count > 0;
                entry.IsReady &= count >= material.NeedCount;
                hasFieldMaterial |= HasFieldHero(material.Hero);
            }
            if (hasAny == false)
            {
                return null;
            }

            entry.IsReady &= Array.IndexOf(_benchArray, null) >= 0 || HasFieldRoom || hasFieldMaterial;
            return entry;
        }

        private bool HasFieldHero(HeroData hero)
        {
            for(int i = 0; i < _unitList.Count; ++i)
            {
                if (_unitList[i].Hero == hero && _unitList[i].IsDead == false)
                {
                    return true;
                }
            }
            return false;
        }

        private void Consume(HeroData hero, int count, bool isFieldFirst)
        {
            if (isFieldFirst)
            {
                count = ConsumeField(hero, count);
                ConsumeBench(hero, count);
                return;
            }
            count = ConsumeBench(hero, count);
            ConsumeField(hero, count);
        }

        private int ConsumeBench(HeroData hero, int count)
        {
            for(int i = 0; i < _benchArray.Length && count > 0; ++i)
            {
                if (_benchArray[i] != null && _benchArray[i].Hero == hero)
                {
                    _benchArray[i] = null;
                    --count;
                }
            }
            return count;
        }

        private int ConsumeField(HeroData hero, int count)
        {
            for(int i = 0; i < _unitList.Count && count > 0; ++i)
            {
                if (_unitList[i].Hero == hero && _unitList[i].IsDead == false)
                {
                    _unitList[i].IsDead = true;
                    --count;
                }
            }
            return count;
        }

        private BattleUnit FindCellUnit(int cellIndex)
        {
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy == false && unit.IsDead == false && unit.CellIndex == cellIndex)
                {
                    return unit;
                }
            }
            return null;
        }

        private int FindFreeCell()
        {
            for(int i = 0; i < _cellList.Count; ++i)
            {
                if (FindCellUnit(i) == null)
                {
                    return i;
                }
            }
            return -1;
        }

        private bool PutField(BattleUnit unit, int cellIndex)
        {
            if (cellIndex < 0)
            {
                return false;
            }
            unit.CellIndex = cellIndex;
            unit.X = _cellList[cellIndex].X;
            unit.Y = _cellList[cellIndex].Y;
            _unitList.Add(unit);
            UnitSpawned?.Invoke(unit);
            Touch();
            return true;
        }

        private BattleUnit CreateAlly(HeroData hero)
        {
            var health = Math.Round(HeroHelper.GetBaseHealth(hero) * GetHeroMultiplier(hero));
            var speed = (double)hero.MoveSpeed;
            if (hero.GradeType != GradeType.Mythic)
            {
                speed += RandomUtil.Range((double)_heroConfig.MoveSpeedJitterMinimum, _heroConfig.MoveSpeedJitterMaximum);
            }
            return new BattleUnit
            {
                Uid = ++_uidSeed,
                Hero = hero,
                Health = health,
                MaxHealth = health,
                Radius = HeroHelper.GetRadius(hero),
                Range = hero.Range,
                MoveSpeed = speed,
                AttackInterval = HeroHelper.GetAttackInterval(hero),
                Cooldown = _heroConfig.FirstCooldown,
            };
        }

        private BattleUnit GainHero(HeroData hero)
        {
            var unit = CreateAlly(hero);
            if (HasFieldRoom && PutField(unit, FindFreeCell()))
            {
                return unit;
            }

            var benchIndex = Array.IndexOf(_benchArray, null);
            if (benchIndex < 0)
            {
                Coin += _config.SellCoin;
                RaiseFloatText(_config.FrontLineX, FieldTop, Localization.GetString(LocalKey.Battle_BenchFullSold, _config.SellCoin), FloatTextType.Coin);
                Touch();
                return null;
            }
            _benchArray[benchIndex] = unit;
            Touch();
            return unit;
        }

        private void GiveHero(HeroData hero)
        {
            if (hero.GradeType != GradeType.Mythic)
            {
                GainHero(hero);
                return;
            }

            var unit = CreateAlly(hero);
            if (HasFieldRoom == false || PutField(unit, FindFreeCell()) == false)
            {
                var benchIndex = Array.IndexOf(_benchArray, null);
                if (benchIndex < 0)
                {
                    Coin += _config.MythicOverflowCoin;
                    Touch();
                    return;
                }
                _benchArray[benchIndex] = unit;
            }
            BannerRaised?.Invoke(Localization.GetString(LocalKey.Battle_MythicGained), hero.Name);
            Touch();
        }

        private void UpdateSummon(double dt)
        {
            for(int i = _summonList.Count - 1; i >= 0; --i)
            {
                var entry = _summonList[i];
                entry.Delay -= dt;
                _summonList[i] = entry;
            }
            for(int i = 0; i < _summonList.Count;)
            {
                if (_summonList[i].Delay > 0d)
                {
                    ++i;
                    continue;
                }
                var entry = _summonList[i];
                _summonList.RemoveAt(i);
                var unit = GainHero(entry.Hero);
                if (unit != null)
                {
                    HeroSummoned?.Invoke(unit, Array.IndexOf(_benchArray, unit), entry.Cell);
                }
            }
        }

        private void RemoveDeadUnits()
        {
            for(int i = _unitList.Count - 1; i >= 0; --i)
            {
                var unit = _unitList[i];
                if (unit.IsDead == false)
                {
                    continue;
                }
                _unitList.RemoveAt(i);
                UnitRemoved?.Invoke(unit);
                Touch();
            }
        }
    }
}

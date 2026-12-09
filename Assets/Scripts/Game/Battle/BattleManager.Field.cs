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
        private static readonly double[][][] SlotArray =
        {
            new[] { new[] { 0d, 0d } },
            new[] { new[] { -0.55d, 0.2d }, new[] { 0.55d, -0.2d } },
            new[] { new[] { 0d, -0.4d }, new[] { -0.5d, 0.25d }, new[] { 0.5d, 0.25d } },
        };

        public bool HasRoomFor(HeroData hero)
        {
            return FindFreeCell(hero) >= 0;
        }

        public bool CanMerge(HeroData hero)
        {
            return HeroHelper.GetGrade(hero).MergeResultGradeId != 0 && GetHeroCount(hero) >= _heroConfig.MergeCount && CanAct;
        }

        public bool HasMerge(HeroData hero)
        {
            return HeroHelper.GetGrade(hero).MergeResultGradeId != 0;
        }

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

        public int FindNearestCell(double x, double y, bool onlyFree, HeroData hero = null)
        {
            var best = -1;
            var bestDistance = double.MaxValue;
            for(int i = 0; i < _cellList.Count; ++i)
            {
                if (onlyFree && CanPlace(i, hero) == false)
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
                cellIndex = FindFreeCell(unit.Hero);
            }
            if (cellIndex < 0 || CanPlace(cellIndex, unit.Hero) == false)
            {
                RaiseFloatText(NoticeX, NoticeY, Localization.GetString(LocalKey.Battle_FieldFull), FloatTextType.Warning);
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
            AddCoin(_config.SellCoin, NoticeX, NoticeY);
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
            if (unit.IsDead || cellIndex < 0)
            {
                return;
            }
            if (cellIndex == unit.CellIndex)
            {
                return;
            }
            var oldCell = unit.CellIndex;
            var moveList = new List<BattleUnit>(_heroConfig.MergeCount);
            var otherList = new List<BattleUnit>(_heroConfig.MergeCount);
            CollectCellUnits(oldCell, moveList);
            CollectCellUnits(cellIndex, otherList);
            if (otherList.Count > 0 && otherList[0].Hero != unit.Hero)
            {
                for(int i = 0; i < otherList.Count; ++i)
                {
                    otherList[i].CellIndex = -1;
                }
                for(int i = 0; i < moveList.Count; ++i)
                {
                    moveList[i].CellIndex = -1;
                }
                for(int i = 0; i < otherList.Count; ++i)
                {
                    SetCell(otherList[i], oldCell);
                }
                for(int i = 0; i < moveList.Count; ++i)
                {
                    SetCell(moveList[i], cellIndex);
                    moveList[i].StepReady = true;
                }
                return;
            }

            var room = _heroConfig.MergeCount - otherList.Count;
            for(int i = 0; i < moveList.Count && room > 0; ++i, --room)
            {
                moveList[i].CellIndex = -1;
                SetCell(moveList[i], cellIndex);
                moveList[i].StepReady = true;
            }
        }

        public void GetButtonAnchor(BattleUnit unit, out double x, out double y)
        {
            var top = unit.Y;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var other = _unitList[i];
                if (other.IsEnemy == false && other.IsDead == false && other.CellIndex == unit.CellIndex)
                {
                    top = Math.Min(top, other.Y);
                }
            }
            x = unit.CellIndex >= 0 ? _cellList[unit.CellIndex].X : unit.X;
            y = top;
        }

        private void CollectCellUnits(int cellIndex, List<BattleUnit> list)
        {
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy == false && unit.IsDead == false && unit.CellIndex == cellIndex)
                {
                    list.Add(unit);
                }
            }
        }

        public bool ReturnToBench(BattleUnit unit)
        {
            if (unit.IsDead)
            {
                return false;
            }
            var benchIndex = Array.IndexOf(_benchArray, null);
            if (benchIndex < 0)
            {
                RaiseFloatText(unit.X, unit.Y - unit.Radius, Localization.GetString(LocalKey.Battle_BenchFull), FloatTextType.Warning);
                return false;
            }

            RemoveUnit(unit);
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

        public bool Craft(HeroData mythic)
        {
            var entry = BuildCraftEntry(mythic);
            if (entry == null || entry.IsReady == false || CanAct == false)
            {
                return false;
            }

            for(int i = 0; i < entry.MaterialList.Count; ++i)
            {
                _craftCountDict.Remove((mythic.Id, entry.MaterialList[i].Hero.Id));
            }

            var unit = CreateAlly(mythic);
            CountMaterial(mythic);
            var benchIndex = Array.IndexOf(_benchArray, null);
            if (benchIndex >= 0)
            {
                _benchArray[benchIndex] = unit;
            }
            else
            {
                PutField(unit, FindFreeCell(mythic));
            }
            BannerRaised?.Invoke(Localization.GetString(LocalKey.Battle_MythicBorn), mythic.Name);
            Touch();
            return true;
        }

        public bool Merge(HeroData hero, int cellIndex)
        {
            var grade = HeroHelper.GetGrade(hero);
            if (CanMerge(hero) == false)
            {
                return false;
            }

            var left = _heroConfig.MergeCount;
            if (cellIndex >= 0)
            {
                left = ConsumeCell(hero, cellIndex, left);
            }
            Consume(hero, left, cellIndex >= 0);
            RemoveDeadUnits();

            var root = GameRoot.Instance;
            var resultGrade = root.GradeDataContainer.Get(grade.MergeResultGradeId);
            var result = RandomUtil.Pick(root.HeroDataContainer.GetGradeList(resultGrade.GradeType));
            var unit = GainHero(result, cellIndex);
            if (unit != null && unit.CellIndex >= 0)
            {
                HeroMerged?.Invoke(unit);
            }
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
                _craftCountDict.TryGetValue((mythic.Id, material.Hero.Id), out var count);
                material.HaveCount = Math.Min(material.NeedCount, count);
                entry.MaterialList[i] = material;
                hasAny |= material.HaveCount > 0;
                entry.IsReady &= material.HaveCount >= material.NeedCount;
            }
            if (hasAny == false)
            {
                return null;
            }

            entry.IsReady &= Array.IndexOf(_benchArray, null) >= 0 || HasRoomFor(mythic);
            return entry;
        }

        private void CountMaterial(HeroData hero)
        {
            var mythicList = GameRoot.Instance.HeroDataContainer.MythicHeroList;
            for(int i = 0; i < mythicList.Count; ++i)
            {
                var need = 0;
                for(int j = 0; j < mythicList[i].MaterialHeroIdArray.Length; ++j)
                {
                    if (mythicList[i].MaterialHeroIdArray[j] == hero.Id)
                    {
                        ++need;
                    }
                }
                if (need == 0)
                {
                    continue;
                }
                var key = (mythicList[i].Id, hero.Id);
                _craftCountDict.TryGetValue(key, out var count);
                _craftCountDict[key] = Math.Min(need, count + 1);
            }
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

        private int ConsumeCell(HeroData hero, int cellIndex, int count)
        {
            for(int i = 0; i < _unitList.Count && count > 0; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy == false && unit.IsDead == false && unit.CellIndex == cellIndex && unit.Hero == hero)
                {
                    unit.IsDead = true;
                    --count;
                }
            }
            return count;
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

        private int CountField()
        {
            var count = 0;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                if (_unitList[i].IsEnemy == false && _unitList[i].IsDead == false && _unitList[i].IsTemp == false)
                {
                    ++count;
                }
            }
            return count;
        }

        private int GetCellCount(int cellIndex)
        {
            var count = 0;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var unit = _unitList[i];
                if (unit.IsEnemy == false && unit.IsDead == false && unit.CellIndex == cellIndex)
                {
                    ++count;
                }
            }
            return count;
        }

        private bool CanPlace(int cellIndex, HeroData hero)
        {
            var first = FindCellUnit(cellIndex);
            return first == null || (hero != null && first.Hero == hero && GetCellCount(cellIndex) < _heroConfig.MergeCount);
        }

        private int FindFreeCell(HeroData hero)
        {
            if (HeroCount >= _config.MaxHeroCount)
            {
                return -1;
            }
            for(int i = 0; i < _cellList.Count; ++i)
            {
                var first = FindCellUnit(i);
                if (first != null && CanPlace(i, hero))
                {
                    return i;
                }
            }
            var isBack = hero.AttackType != AttackType.Melee || hero.HealTargetCount > 0;
            var size = _config.GridSize;
            for(int i = 0; i < _cellList.Count; ++i)
            {
                var row = isBack ? size - 1 - i / size : i / size;
                var index = row * size + ColumnOrder(size, i % size);
                if (FindCellUnit(index) == null)
                {
                    return index;
                }
            }
            return -1;
        }

        private static int ColumnOrder(int size, int rank)
        {
            var middle = size / 2;
            var offset = (rank + 1) / 2;
            return rank % 2 == 1 ? middle - offset : middle + offset;
        }

        private void SetCell(BattleUnit unit, int cellIndex)
        {
            unit.CellIndex = cellIndex;
        }

        private void GetHome(BattleUnit unit, out double x, out double y)
        {
            var cell = _cellList[unit.CellIndex];
            var count = 0;
            var rank = 0;
            for(int i = 0; i < _unitList.Count; ++i)
            {
                var other = _unitList[i];
                if (other.IsEnemy || other.IsDead || other.CellIndex != unit.CellIndex)
                {
                    continue;
                }
                ++count;
                if (other.Uid < unit.Uid)
                {
                    ++rank;
                }
            }
            if (_unitList.Contains(unit) == false)
            {
                ++count;
            }
            var slot = SlotArray[Math.Min(count, SlotArray.Length) - 1][Math.Min(rank, count - 1)];
            x = cell.X + slot[0] * cell.Radius;
            y = cell.Y + slot[1] * cell.Radius;
        }

        private bool PutField(BattleUnit unit, int cellIndex)
        {
            if (cellIndex < 0)
            {
                return false;
            }
            SetCell(unit, cellIndex);
            GetHome(unit, out unit.X, out unit.Y);
            AddUnit(unit);
            UnitSpawned?.Invoke(unit);
            Touch();
            return true;
        }

        private BattleUnit CreateAlly(HeroData hero)
        {
            var health = Math.Round(HeroHelper.GetBaseHealth(hero) * GetHeroMultiplier(hero) * (1d + _appliedTeamHealth));
            var speed = (double)hero.MoveSpeed;
            if (hero.GradeType != GradeType.Mythic)
            {
                speed += RandomUtil.Range((double)_heroConfig.MoveSpeedJitterMinimum, _heroConfig.MoveSpeedJitterMaximum);
            }
            var level = HeroHelper.GetLevel(hero);
            var skillList = new List<SkillData>(4);
            var allSkillList = GameRoot.Instance.SkillDataContainer.GetHeroList(hero.Id);
            for(int i = 0; i < allSkillList.Count; ++i)
            {
                if (allSkillList[i].UnlockLevel <= level)
                {
                    skillList.Add(allSkillList[i]);
                }
            }
            return new BattleUnit
            {
                Uid = ++_uidSeed,
                Hero = hero,
                SkillList = skillList,
                SkillReadyAt = new double[skillList.Count],
                Health = health,
                MaxHealth = health,
                Radius = HeroHelper.GetRadius(hero),
                Range = ApplyMods(hero, null, SkillParam.Range, hero.IsHealAround ? Math.Max(hero.Range, GetHealAroundRange()) : hero.Range),
                MoveSpeed = speed,
                AttackInterval = HeroHelper.GetAttackInterval(hero),
                Cooldown = _heroConfig.FirstCooldown,
            };
        }

        private BattleUnit GainHero(HeroData hero, int preferredCell = -1)
        {
            CountMaterial(hero);
            var unit = CreateAlly(hero);
            if (preferredCell >= 0 && CanPlace(preferredCell, hero) && PutField(unit, preferredCell))
            {
                return unit;
            }
            if (PutField(unit, FindFreeCell(hero)))
            {
                return unit;
            }

            var benchIndex = Array.IndexOf(_benchArray, null);
            if (benchIndex < 0)
            {
                Coin += _config.SellCoin;
                RaiseFloatText(NoticeX, NoticeY, Localization.GetString(LocalKey.Battle_BenchFullSold, _config.SellCoin), FloatTextType.Coin);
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

            CountMaterial(hero);
            var unit = CreateAlly(hero);
            if (PutField(unit, FindFreeCell(hero)) == false)
            {
                var benchIndex = Array.IndexOf(_benchArray, null);
                if (benchIndex < 0)
                {
                    Coin += _config.SellCoin;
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
                    OnHeroSummoned(unit);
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
                (unit.IsEnemy ? _enemyList : _allyList).Remove(unit);
                UnitRemoved?.Invoke(unit);
                Touch();
            }
        }
    }
}

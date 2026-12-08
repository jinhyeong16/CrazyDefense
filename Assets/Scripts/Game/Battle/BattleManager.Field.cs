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
        // 한 칸에 같은 영웅만 MergeCount 명까지 선다. 한 명은 칸 한가운데, 둘은 가운데에서 같은 거리로 갈라서고, 셋은 삼각형이다 (칸 반지름 비율, 위치 수 - 순번)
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

        public bool IsGreatHeroAt(double x, double y)
        {
            return Distance(GreatHeroX, GreatHeroY, x, y) < _config.GreatHeroPickRadius;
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
            // 한 칸에 선 같은 영웅은 함께 움직인다. 같은 영웅 칸은 남은 자리만큼, 다른 영웅 칸은 통째로 맞바꾼다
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
                }
                return;
            }

            var room = _heroConfig.MergeCount - otherList.Count;
            for(int i = 0; i < moveList.Count && room > 0; ++i, --room)
            {
                moveList[i].CellIndex = -1;
                SetCell(moveList[i], cellIndex);
            }
        }

        // 판매·합성 버튼이 설 자리: 칸 가운데 위, 꼭대기 병사 머리 위. 버튼이 병사를 가리면 끌기가 버튼에 걸린다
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

        // 재료는 영웅을 얻을 때 센다. 소환하면 그 신화의 센 수만 0으로 돌아가고 재료 영웅은 그대로 둔다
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

        public bool Merge(HeroData hero)
        {
            var grade = HeroHelper.GetGrade(hero);
            if (CanMerge(hero) == false)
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

        // 영웅을 얻는 모든 경우에 그 영웅이 든 신화마다 재료 하나를 채운다. 필요한 수까지만 센다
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
                if (_unitList[i].IsEnemy == false && _unitList[i].IsDead == false)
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

        // 빈 칸이거나, 같은 영웅만 서 있고 자리가 남은 칸이면 둘 수 있다
        private bool CanPlace(int cellIndex, HeroData hero)
        {
            var first = FindCellUnit(cellIndex);
            return first == null || (hero != null && first.Hero == hero && GetCellCount(cellIndex) < _heroConfig.MergeCount);
        }

        // 같은 영웅이 선 칸의 남은 자리를 먼저 채우고, 없으면 빈 칸. 원거리와 힐러는 소환석에서 가까운 칸부터, 근거리는 먼 칸부터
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
            var isBack = hero.AttackType != AttackType.Melee;
            for(int i = 0; i < _cellOrder.Length; ++i)
            {
                var index = _cellOrder[isBack ? i : _cellOrder.Length - 1 - i];
                if (FindCellUnit(index) == null)
                {
                    return index;
                }
            }
            return -1;
        }

        private void SetCell(BattleUnit unit, int cellIndex)
        {
            unit.CellIndex = cellIndex;
        }

        // 칸에 선 사람 수와 먼저 온 순서로 자리가 정해지므로 사람이 늘고 줄 때마다 모두 새 자리로 걸어간다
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
            // 영웅 레벨이 해금 레벨에 닿은 스킬만 쓴다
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
                Range = hero.IsHealAround ? Math.Max(hero.Range, GetHealAroundRange()) : hero.Range,
                MoveSpeed = speed,
                AttackInterval = HeroHelper.GetAttackInterval(hero),
                Cooldown = _heroConfig.FirstCooldown,
            };
        }

        private BattleUnit GainHero(HeroData hero)
        {
            CountMaterial(hero);
            var unit = CreateAlly(hero);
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

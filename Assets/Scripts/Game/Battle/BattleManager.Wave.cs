using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.Battle
{
    public partial class BattleManager
    {
        public IReadOnlyList<WaveFormationData> GetFormation(int waveNumber)
        {
            return GameRoot.Instance.WaveFormationDataContainer.GetList(StageNumber, waveNumber);
        }

        public double GetEnemyCellX(int column)
        {
            return _gridLeft + (column + 0.5d) * _pitch;
        }

        public double GetEnemyCellY(int row)
        {
            return _enemyGridTop + (row + 0.5d) * _pitch;
        }

        public void SetPreview(bool isPreview)
        {
            if (Step == BattleStepType.Place && IsIntro == false)
            {
                IsPreview = isPreview;
                Touch();
            }
        }

        public bool StartWave()
        {
            if (CanStartWave == false)
            {
                return false;
            }
            Step = BattleStepType.Fight;
            _firstWaveStarted = true;
            IsPreview = false;
            FightSeconds = 0d;
            RollWavePassives();
            WaveStarted?.Invoke(true);
            Touch();
            return true;
        }

        private void BeginPlace()
        {
            var waveNumber = WaveIndex + 1;
            Step = BattleStepType.Place;
            FightSeconds = 0d;
            var stageScale = Math.Pow(_stageMultiplier, Math.Pow(waveNumber / (double)WaveCount, _config.WaveScaleExponent));
            _waveHealthScale = stageScale * Math.Pow(_spawn.HealthGrowth, waveNumber - 1) * _spawn.EnemyHealthRate;
            _waveAttackScale = stageScale * (1d + (waveNumber - 1) * (double)_config.EnemyGrowthPerWave) * _config.EnemyAttackRate;
            BuildFormation(waveNumber);
            Touch();
        }

        private void BuildFormation(int waveNumber)
        {
            ClearEnemies();
            var root = GameRoot.Instance;
            var list = GetFormation(waveNumber);
            var total = 0d;
            for(int i = 0; i < list.Count; ++i)
            {
                var enemy = root.EnemyDataContainer.Get(list[i].EnemyId);
                if (enemy.Tier != EnemyTierType.Boss && enemy.Tier != EnemyTierType.MidBoss)
                {
                    total += enemy.Health * _waveHealthScale;
                }
            }
            for(int i = 0; i < list.Count; ++i)
            {
                var enemy = root.EnemyDataContainer.Get(list[i].EnemyId);
                var health = enemy.Tier == EnemyTierType.Boss ? total * _spawn.BossHealthRate
                    : enemy.Tier == EnemyTierType.MidBoss ? total * _spawn.MidBossHealthRate
                    : enemy.Health * _waveHealthScale;
                CreateEnemy(enemy, GetEnemyCellX(list[i].X), GetEnemyCellY(list[i].Y), health);
            }
            WaveEnemyTotal = list.Count;
        }

        private void ClearEnemies()
        {
            for(int i = 0; i < _enemyList.Count; ++i)
            {
                _enemyList[i].IsDead = true;
            }
            _zoneList.Clear();
            RemoveDeadUnits();
        }

        private int CountAliveHeroes()
        {
            var count = 0;
            for(int i = 0; i < _allyList.Count; ++i)
            {
                if (_allyList[i].IsDead == false && _allyList[i].IsTemp == false)
                {
                    ++count;
                }
            }
            return count;
        }

        private int CountAliveAttackers()
        {
            for(int i = 0; i < _allyList.Count; ++i)
            {
                if (_allyList[i].IsDead == false && _allyList[i].IsTemp == false && _allyList[i].IsHealer == false)
                {
                    return 1;
                }
            }
            return 0;
        }

        private int CountAliveEnemies()
        {
            var count = 0;
            for(int i = 0; i < _enemyList.Count; ++i)
            {
                if (_enemyList[i].IsDead == false)
                {
                    ++count;
                }
            }
            return count;
        }

        private void UpdatePlace(double dt)
        {
            UpdateSummon(dt);
            if (IsReturning)
            {
                UpdatePlaceIntro(dt);
            }
            RemoveDeadUnits();
        }

        private void BeginPlaceIntro()
        {
            IsReturning = true;
            _placeNext = 0;
            _placeElapsed = 0d;
            _placeQueue.Clear();
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var unit = _allyList[i];
                if (unit.IsDead == false && unit.IsTemp == false && unit.CellIndex >= 0)
                {
                    _placeQueue.Add(unit);
                }
            }
            PlaceOutBegan?.Invoke();
            Touch();
        }

        private void UpdatePlaceIntro(double dt)
        {
            _placeElapsed += dt;
            while (_placeNext < _placeQueue.Count && _placeElapsed >= _config.PlaceFirstDelay + _config.PlaceHeroInterval * _placeNext)
            {
                var unit = _placeQueue[_placeNext++];
                GetHome(unit, out unit.X, out unit.Y);
                unit.IsMoving = false;
                PlaceHeroAppeared?.Invoke(unit);
                Touch();
            }
            var end = _placeQueue.Count > 0 ? _config.PlaceFirstDelay + _config.PlaceHeroInterval * (_placeQueue.Count - 1) + _config.PlaceActiveDelay : _config.PlaceGridSeconds;
            if (_placeElapsed >= end)
            {
                IsReturning = false;
                _placeQueue.Clear();
                Touch();
            }
        }

        private void CheckFightEnd()
        {
            if (CountAliveEnemies() == 0)
            {
                WinWave();
                return;
            }
            if (CountAliveHeroes() == 0 || CountAliveAttackers() == 0 || FightSeconds >= FightLimit)
            {
                LoseWave();
            }
        }

        private void WinWave()
        {
            var finished = WaveIndex + 1;
            var gold = _config.WaveClearGoldBase + _config.WaveClearGoldStep * (finished - 1);
            Coin += gold;
            EndFight();
            WaveCleared?.Invoke(gold);
            if (finished >= WaveCount)
            {
                ClearStage();
                return;
            }
            ++WaveIndex;
            _mythicMultiplier *= _config.MythicGrowthPerWave;
            RefreshShop();
            BeginPlace();
            BeginPlaceIntro();
            if (finished % _spawn.RewardWaveInterval == 0)
            {
                OfferReward();
            }
        }

        private void LoseWave()
        {
            EndFight();
            LoseBattle();
        }

        private void EndFight()
        {
            Step = BattleStepType.Place;
            for(int i = 0; i < _projectileList.Count; ++i)
            {
                _projectileList[i].IsDone = true;
            }
            _projectileList.Clear();
            _zoneList.Clear();
            _songList.Clear();
            _chestSkill = null;
            _chestCoinSeconds = 0d;
            _performSeconds = 0d;
            _performOwner = null;
            _huntSeconds = 0d;
            for(int i = 0; i < _allyList.Count; ++i)
            {
                var unit = _allyList[i];
                if (unit.IsTemp)
                {
                    unit.IsDead = true;
                    continue;
                }
                ResetAlly(unit);
            }
            RemoveDeadUnits();
            Touch();
        }

        private void ResetAlly(BattleUnit unit)
        {
            unit.Shield = 0d;
            unit.ShieldSeconds = 0d;
            unit.FlameSeconds = 0d;
            unit.PoisonSeconds = 0d;
            unit.BuffSeconds = 0d;
            unit.BuffDamage = 0d;
            unit.BuffSpeed = 0d;
            unit.AmpSeconds = 0d;
            unit.IsHidden = false;
            unit.IsMoving = false;
            unit.HitFlashSeconds = 0d;
            unit.Cooldown = _heroConfig.FirstCooldown;
        }
    }
}

using System;
using Game.DataLoader;

namespace Game.Battle
{
    public partial class BattleManager
    {
        private const double CheatDummyHealth = 1e12d;

        public bool IsTestMode { get; private set; }

        public void EnterTestMode()
        {
            IsTestMode = true;
            IsIntro = false;
            _summonList.Clear();
            for(int i = _unitList.Count - 1; i >= 0; --i)
            {
                UnitRemoved?.Invoke(_unitList[i]);
            }
            _unitList.Clear();
            _allyList.Clear();
            _enemyList.Clear();
            Array.Clear(_benchArray, 0, _benchArray.Length);
            WaveEnemyTotal = 0;
            Touch();
        }

        public void CheatGiveHero(HeroData hero)
        {
            if (Phase != BattlePhaseType.Wave)
            {
                return;
            }
            if (hero.GradeType == GradeType.Mythic)
            {
                GiveHero(hero);
                return;
            }
            var unit = GainHero(hero);
            if (unit != null)
            {
                OnHeroSummoned(unit);
            }
        }

        public void CheatSpawnDummy(EnemyData enemy, int direction, double edgeRate)
        {
            var x = FieldWidth * 0.5d;
            var y = _myGridTop + _pitch * _config.GridSize * 0.5d;
            var offset = _pitch * _config.GridSize * (0.5d - edgeRate);
            switch (direction)
            {
                case 0:
                    y -= offset;
                    break;
                case 1:
                    x += offset;
                    break;
                case 2:
                    y += offset;
                    break;
                default:
                    x -= offset;
                    break;
            }
            var unit = CreateEnemy(enemy, x, y, CheatDummyHealth);
            unit.IsAggro = true;
            unit.Attack = 0d;
            unit.MoveSpeed = 0d;
        }

        public void CheatClearEnemies()
        {
            for(int i = _enemyList.Count - 1; i >= 0; --i)
            {
                _enemyList[i].Health = 0d;
                _enemyList[i].IsDead = true;
            }
        }

        public void CheatClearAllies()
        {
            for(int i = 0; i < _benchArray.Length; ++i)
            {
                _benchArray[i] = null;
            }
            for(int i = _allyList.Count - 1; i >= 0; --i)
            {
                _allyList[i].IsDead = true;
            }
            Touch();
        }
    }
}

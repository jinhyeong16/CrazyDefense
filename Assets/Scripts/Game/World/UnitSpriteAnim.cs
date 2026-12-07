using UnityEngine;
using Game.Core;

namespace Game.World
{
    public class UnitSpriteAnim
    {
        public const float CellPixels = 256f;

        private readonly Sprite[] _idle;
        private readonly Sprite[] _run;
        private readonly Sprite[] _attack;
        private readonly float _idleFrameSeconds;
        private readonly float _runFrameSeconds;
        private readonly float _attackFrameSeconds;

        private float _idleElapsed;
        private float _runElapsed;
        private float _attackRemain;

        public static UnitSpriteAnim Create(string iconPath, float idleFrameSeconds, float runFrameSeconds, float attackFrameSeconds)
        {
            var name = System.IO.Path.GetFileName(iconPath);
            var run = Collect(name + "_run_");
            var attack = Collect(name + "_attack_");
            if (run.Length == 0 && attack.Length == 0)
            {
                return null;
            }
            var idle = Collect(name + "_idle_");
            if (idle.Length == 0)
            {
                idle = Collect(name + "_");
            }
            return idle.Length == 0 ? null : new UnitSpriteAnim(idle, run, attack, idleFrameSeconds, runFrameSeconds, attackFrameSeconds);
        }

        private UnitSpriteAnim(Sprite[] idle, Sprite[] run, Sprite[] attack, float idleFrameSeconds, float runFrameSeconds, float attackFrameSeconds)
        {
            _idle = idle;
            _run = run.Length > 0 ? run : idle;
            _attack = attack.Length > 0 ? attack : idle;
            _idleFrameSeconds = idleFrameSeconds;
            _runFrameSeconds = runFrameSeconds;
            _attackFrameSeconds = attackFrameSeconds;
        }

        public Sprite First => _idle[0];

        public void Reset()
        {
            // 같은 영웅이 한 칸에 겹쳐 서도 같은 프레임으로 움직이지 않게 시작 위치를 흩뜨린다.
            _idleElapsed = Random.value * _idle.Length * _idleFrameSeconds;
            _runElapsed = 0f;
            _attackRemain = 0f;
        }

        public void PlayAttack()
        {
            _attackRemain = _attack.Length * _attackFrameSeconds;
        }

        public Sprite Tick(float deltaTime, bool isMoving)
        {
            if (_attackRemain > 0f)
            {
                _attackRemain = Mathf.Max(0f, _attackRemain - deltaTime);
                var played = _attack.Length * _attackFrameSeconds - _attackRemain;
                return _attack[Mathf.Min(_attack.Length - 1, (int)(played / _attackFrameSeconds))];
            }
            if (isMoving)
            {
                _runElapsed += deltaTime;
                return _run[(int)(_runElapsed / _runFrameSeconds) % _run.Length];
            }
            _runElapsed = 0f;
            _idleElapsed += deltaTime;
            return _idle[(int)(_idleElapsed / _idleFrameSeconds) % _idle.Length];
        }

        private static Sprite[] Collect(string prefix)
        {
            var loader = SpriteLoader.Instance;
            var count = 0;
            while (loader.TryGet(prefix + count, out _))
            {
                ++count;
            }
            var array = new Sprite[count];
            for(int i = 0; i < count; ++i)
            {
                loader.TryGet(prefix + i, out array[i]);
            }
            return array;
        }
    }
}

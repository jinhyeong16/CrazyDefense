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

        private static readonly System.Collections.Generic.Dictionary<string, Sprite[][]> FrameCache = new System.Collections.Generic.Dictionary<string, Sprite[][]>(128, System.StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            FrameCache.Clear();
        }

        public static UnitSpriteAnim Create(string iconPath, float idleFrameSeconds, float runFrameSeconds, float attackFrameSeconds)
        {
            if (FrameCache.TryGetValue(iconPath, out var frames) == false)
            {
                frames = Build(iconPath);
                FrameCache[iconPath] = frames;
            }
            return frames == null ? null : new UnitSpriteAnim(frames[0], frames[1], frames[2], idleFrameSeconds, runFrameSeconds, attackFrameSeconds);
        }

        private static Sprite[][] Build(string iconPath)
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
            return idle.Length == 0 ? null : new[] { idle, run, attack };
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

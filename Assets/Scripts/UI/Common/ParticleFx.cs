using System;
using UnityEngine;
using Game.UIFramework;

namespace Game.UI
{
    public class ParticleFx : BaseComponent
    {
        [SerializeField] private ParticleSystem _particle;

        public bool IsCounted { get; set; }
        public Action Completed { get; set; }

        private Transform _follow;
        private Vector3 _followOffset;
        private bool _isPlaying;
        private ParticleSystemRenderer[] _rendererArray;
        private int[] _orderArray;

        public void Play(Transform parent, Vector3 worldPosition, float scale)
        {
            CachedTransform.SetParent(parent, false);
            CachedTransform.position = worldPosition;
            CachedTransform.localScale = Vector3.one * scale;
            gameObject.SetActive(true);
            _particle.Play(true);
        }

        public void Play(float size, bool isScaled)
        {
            CachedTransform.localScale = Vector3.one * size;
            var main = _particle.main;
            main.useUnscaledTime = !isScaled;
            _follow = null;
            _isPlaying = true;
            _particle.Clear(true);
            _particle.Play(true);
        }

        public void SetCanvasSorting(Transform parent)
        {
            var canvas = parent.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                return;
            }
            if (canvas.overrideSorting == false)
            {
                canvas = canvas.rootCanvas;
            }
            if (_rendererArray == null)
            {
                _rendererArray = GetComponentsInChildren<ParticleSystemRenderer>(true);
                _orderArray = new int[_rendererArray.Length];
                for(int i = 0; i < _rendererArray.Length; ++i)
                {
                    _orderArray[i] = _rendererArray[i].sortingOrder;
                }
            }
            for(int i = 0; i < _rendererArray.Length; ++i)
            {
                _rendererArray[i].sortingLayerID = canvas.sortingLayerID;
                _rendererArray[i].sortingOrder = canvas.sortingOrder + 1 + _orderArray[i];
            }
        }

        public void Follow(Transform target, Vector3 offset = default)
        {
            _follow = target;
            _followOffset = offset;
        }

        public void StopEmit()
        {
            _particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        public void Stop()
        {
            Finish();
        }

        private void LateUpdate()
        {
            if (_follow != null && _follow.gameObject.activeInHierarchy)
            {
                CachedTransform.localPosition = _follow.localPosition + _followOffset;
            }
        }

        private void OnParticleSystemStopped()
        {
            Finish();
        }

        private void Finish()
        {
            if (_isPlaying == false)
            {
                return;
            }
            _isPlaying = false;
            var completed = Completed;
            Completed = null;
            completed?.Invoke();
            if (IsCounted)
            {
                IsCounted = false;
                --EffectHelper.WorldActiveCount;
            }
            PrefabLoader.Release(this);
        }
    }
}

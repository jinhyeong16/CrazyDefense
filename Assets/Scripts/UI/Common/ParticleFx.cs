using UnityEngine;
using Game.UIFramework;

namespace Game.UI
{
    public class ParticleFx : BaseComponent
    {
        [SerializeField] private ParticleSystem _particle;

        public void Play(Transform parent, Vector3 worldPosition, float scale)
        {
            CachedTransform.SetParent(parent, false);
            CachedTransform.position = worldPosition;
            CachedTransform.localScale = Vector3.one * scale;
            gameObject.SetActive(true);
            _particle.Play(true);
        }

        public void StopEmit()
        {
            _particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}

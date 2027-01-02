using UnityEngine;

namespace Featherguard.Feedback
{
    public interface ISoundPlayer
    {
        void Play(SfxId id, float volume = 1f, float pitchJitter = 0.08f);
    }

    public interface ICombatFeedback : ISoundPlayer
    {
        IStormFeedback Storm { get; }
        IBrambleFeedback Brambles { get; }
        void Impact(Vector3 point, Color color, bool heavy);
        void PlayImpactEffect(ImpactEffect effect, Vector3 point, Vector3 ground, Vector3 facing, float targetRadius);
        void Graze(Vector3 point, Color color);
        void Hitstop(float duration);
        void BladeTrail(in Blade blade, Color color, float seconds);
        void Shake(float strength, float seconds);
        void Burst(Vector3 position, Color color, int count, float speed, float size);
        void Dust(Vector3 position, Color color, float radius);
        void Rise(Vector3 position, Color color, float radius);
        ParticleSystem Trail(Transform parent, Color color);
        void Release(ParticleSystem trail);
    }
}

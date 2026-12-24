using System;
using UnityEngine;

namespace CatHeroes
{
    [Serializable]
    public sealed class AudioEventBinding
    {
        public AudioEventId Event;
        public AudioClip Clip;
        [Range(0f, 1f)] public float Volume = 1f;
        public float Cooldown = 0.05f;
        public bool Loop;
        public bool IsMusic;
    }

    [CreateAssetMenu(menuName = "Cat Heroes/Audio Library")]
    public sealed class AudioLibrary : ScriptableObject
    {
        public AudioEventBinding[] Events;

        public AudioEventBinding Find(AudioEventId id)
        {
            if (Events == null) return null;
            for (int i = 0; i < Events.Length; i++)
                if (Events[i] != null && Events[i].Event == id)
                    return Events[i];
            return null;
        }
    }
}

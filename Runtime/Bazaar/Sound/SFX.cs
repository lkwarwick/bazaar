using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Bazaar
{
    /// <summary>
    /// A reusable sound effect with an audio clip and optional mixer routing.
    /// </summary>
    [CreateAssetMenu(menuName = "Bazaar/Sound Effect", fileName = "New SFX")]
    public class SFX : ScriptableObject
    {
        [field: SerializeField] public AudioClip Clip { private set; get; }
        [field: SerializeField] public AudioMixerGroup MixerGroup { private set; get; }

        private static bool _isQuitting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void TrackQuitting()
        {
            _isQuitting = false;
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
        }

        private static void OnQuitting() => _isQuitting = true;

        /// <summary>
        /// Plays this sound effect using a temporary AudioSource that survives scene loads.
        /// </summary>
        /// <param name="clipLength">Optional playback duration in seconds.</param>
        /// <param name="offsetPitch">Whether to add a small random pitch variation.</param>
        /// <param name="position">Optional world position for spatial playback.</param>
        /// <returns>The AudioSource playing the effect, or null if the application is quitting.</returns>
        public AudioSource Play(
            float? clipLength = null,
            bool offsetPitch = false,
            Vector3? position = null)
        {
            if (Clip == null)
                throw new InvalidOperationException($"SFX asset '{name}' has no AudioClip assigned.");

            if (clipLength.HasValue &&
                (clipLength.Value <= 0f || float.IsNaN(clipLength.Value) || float.IsInfinity(clipLength.Value)))
            {
                throw new ArgumentOutOfRangeException(nameof(clipLength), "Clip length must be a finite positive value.");
            }

            float pitch = clipLength.HasValue ? Clip.length / clipLength.Value : 1f;
            if (offsetPitch)
                pitch += UnityEngine.Random.Range(-0.1f, 0.1f);

            if (float.IsNaN(pitch) || float.IsInfinity(pitch))
                throw new ArgumentOutOfRangeException(nameof(clipLength), "The requested clip length produces an invalid playback pitch.");

            pitch = Mathf.Max(0.01f, pitch);
            float playbackDuration = Clip.length / pitch;
            if (float.IsNaN(playbackDuration) || float.IsInfinity(playbackDuration))
                throw new InvalidOperationException($"SFX asset '{name}' has an invalid AudioClip duration.");

            // Objects spawned while quitting are never cleaned up.
            if (_isQuitting)
                return null;

            var audioSource = new GameObject { name = $"SFX ({Clip.name})" }.AddComponent<AudioSource>();
            // Keeps sounds started during a scene unload out of the closing scene.
            if (Application.isPlaying)
                UnityEngine.Object.DontDestroyOnLoad(audioSource.gameObject);
            audioSource.clip = Clip;
            audioSource.outputAudioMixerGroup = MixerGroup;
            audioSource.pitch = pitch;

            if (position.HasValue)
            {
                audioSource.transform.position = position.Value;
                audioSource.spatialBlend = 1f;
            }

            audioSource.Play();
            UnityEngine.Object.Destroy(audioSource.gameObject, playbackDuration);
            return audioSource;
        }

        /// <summary>
        /// Sets the AudioClip for this SFX instance.
        /// </summary>
        /// <param name="clip">The AudioClip to assign to this SFX instance.</param>
        public void SetClip(AudioClip clip)
        {
            Clip = clip;
        }

        /// <summary>
        /// Sets the AudioMixerGroup for this SFX instance.
        /// </summary>
        /// <param name="mixerGroup">The AudioMixerGroup to assign to this SFX instance.</param>
        public void SetMixerGroup(AudioMixerGroup mixerGroup)
        {
            MixerGroup = mixerGroup;
        }
    }
}

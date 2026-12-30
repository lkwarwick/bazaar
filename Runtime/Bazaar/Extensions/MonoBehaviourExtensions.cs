using System;
using System.Collections;
using UnityEngine;

namespace Bazaar
{
    /// <summary>
    /// Helpers for scheduling actions and managing coroutines on MonoBehaviours.
    /// </summary>
    public static class MonoBehaviourExtensions
    {
        /// <summary>
        /// Invokes an action at the end of the current frame.
        /// </summary>
        public static void InvokeEndOnFrame(this MonoBehaviour mono, Action action)
        {
            if (mono == null)
                throw new ArgumentNullException(nameof(mono));
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            mono.StartCoroutine(InvokeEndOfFrameCoroutine(action));
        }

        private static IEnumerator InvokeEndOfFrameCoroutine(Action action)
        {
            yield return new WaitForEndOfFrame();
            action();
        }

        /// <summary>
        /// Starts a coroutine that invokes callbacks over a duration.
        /// </summary>
        /// <param name="duration">The duration in seconds.</param>
        /// <param name="onStart">Invoked when the coroutine starts.</param>
        /// <param name="onUpdate">Invoked with progress from zero to one.</param>
        /// <param name="onComplete">Invoked after the final progress update.</param>
        /// <param name="progressFunction">Optional function that transforms normalized progress; defaults to linear progress.</param>
        /// <param name="useUnscaledTime">Whether to use unscaled time.</param>
        /// <returns>The started coroutine.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="monoBehaviour"/> is null.</exception>
        public static Coroutine Animate(
            this MonoBehaviour monoBehaviour,
            float duration,
            Action onStart = null,
            Action<float> onUpdate = null,
            Action onComplete = null,
            Func<float, float> progressFunction = null,
            bool useUnscaledTime = false)
        {
            if (monoBehaviour == null)
                throw new ArgumentNullException(nameof(monoBehaviour));

            return monoBehaviour.StartCoroutine(AnimateCoroutine(
                duration,
                onStart,
                onUpdate,
                onComplete,
                progressFunction,
                useUnscaledTime));
        }

        private static IEnumerator AnimateCoroutine(
            float duration,
            Action onStart,
            Action<float> onUpdate,
            Action onComplete,
            Func<float, float> progressFunction,
            bool useUnscaledTime)
        {
            onStart?.Invoke();

            var timer = 0f;
            while (timer < duration)
            {
                timer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                var progress = Mathf.Clamp01(timer / duration);
                if (progress >= 1f)
                    break;

                onUpdate?.Invoke(EvaluateProgress(progress, progressFunction));
                yield return null;
            }

            onUpdate?.Invoke(EvaluateProgress(1f, progressFunction));
            onComplete?.Invoke();
        }

        /// <summary>
        /// Stops an existing coroutine, if any, then starts the provided coroutine.
        /// </summary>
        public static void RestartCoroutine(this MonoBehaviour monoBehaviour, ref Coroutine coroutine, IEnumerator enumerator)
        {
            if (monoBehaviour == null)
                throw new ArgumentNullException(nameof(monoBehaviour));
            if (enumerator == null)
                throw new ArgumentNullException(nameof(enumerator));

            if (coroutine != null)
            {
                monoBehaviour.StopCoroutine(coroutine);
                coroutine = null;
            }

            coroutine = monoBehaviour.StartCoroutine(enumerator);
        }

        private static float EvaluateProgress(float progress, Func<float, float> progressFunction) =>
            progressFunction == null ? progress : progressFunction(progress);
    }
}

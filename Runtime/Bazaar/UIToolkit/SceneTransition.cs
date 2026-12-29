using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Bazaar
{
    public class SceneTransition : MonoBehaviour
    {
        private const float BlackScreenHoldDuration = 0.33f;

        private static SceneTransition _instance;

        private VisualElement _fadeOverlay;
        private float _opacity;
        private bool _transitioning;

        public static bool IsTransitioning => _instance != null && _instance._transitioning;

        public static event System.Action OnSceneTransitionEnd;

        public static void LoadScene(string sceneName, float fadeFromBlackDuration = 0.5f)
        {
            if (_instance == null)
                CreateInstance();

            if (_instance._transitioning)
            {
                Debug.LogWarning("A scene transition is already in progress.");
                return;
            }

            _instance.StartCoroutine(_instance.Transition(sceneName, fadeFromBlackDuration));
        }

        private static void CreateInstance()
        {
            var gameObject = new GameObject(nameof(SceneTransition));
            gameObject.SetActive(false);

            var sourceSettings = BazaarGlobals.SceneTransitionPanelSettings;
            if (sourceSettings == null)
                throw new InvalidOperationException("Assign Panel Settings in BazaarGlobals for scene transitions.");

            var panelSettings = Instantiate(sourceSettings);
            panelSettings.sortingOrder = 10000;

            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;

            _instance = gameObject.AddComponent<SceneTransition>();
            gameObject.SetActive(true);

            _instance._fadeOverlay = new VisualElement();
            _instance._fadeOverlay.style.position = Position.Absolute;
            _instance._fadeOverlay.style.left = 0;
            _instance._fadeOverlay.style.right = 0;
            _instance._fadeOverlay.style.top = 0;
            _instance._fadeOverlay.style.bottom = 0;
            _instance._fadeOverlay.style.backgroundColor = Color.black;
            _instance._fadeOverlay.style.opacity = 0;
            _instance._fadeOverlay.pickingMode = PickingMode.Ignore;
            document.rootVisualElement.Add(_instance._fadeOverlay);
        }

        private void Awake() => DontDestroyOnLoad(gameObject);

        private IEnumerator Transition(string sceneName, float fadeFromBlackDuration)
        {
            _transitioning = true;
            _fadeOverlay.pickingMode = PickingMode.Position;

            try
            {
                yield return Fade(1f, 0.5f);
                yield return null;

                var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                while (!load.isDone)
                    yield return null;

                yield return new WaitForSecondsRealtime(BlackScreenHoldDuration);
                yield return Fade(0f, fadeFromBlackDuration);

                OnSceneTransitionEnd?.Invoke();
            }
            finally
            {
                SetOpacity(0f);
                _fadeOverlay.pickingMode = PickingMode.Ignore;
                _transitioning = false;
            }
        }

        private IEnumerator Fade(float target, float duration)
        {
            var start = _opacity;
            if (duration <= 0f)
            {
                SetOpacity(target);
                yield break;
            }

            var elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetOpacity(Mathf.Lerp(start, target, elapsed / duration));
                yield return null;
            }

            SetOpacity(target);
        }

        private void SetOpacity(float opacity)
        {
            _opacity = opacity;
            _fadeOverlay.style.opacity = opacity;
        }
    }
}

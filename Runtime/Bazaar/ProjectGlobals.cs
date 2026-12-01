using UnityEngine;

namespace Bazaar
{
    public abstract class ProjectGlobalsBase : ScriptableObject { }

    public abstract class ProjectGlobals<T> : ProjectGlobalsBase where T : ProjectGlobals<T>
    {
        private static T _instance;

        protected static T I
        {
            get
            {
#if UNITY_EDITOR
                // Preloaded assets aren't reliably loaded in the Editor
                if (_instance == null)
                {
                    foreach (var asset in UnityEditor.PlayerSettings.GetPreloadedAssets())
                    {
                        if (asset is T match)
                        {
                            _instance = match;
                            break;
                        }
                    }
                }
#endif
                return _instance;
            }
        }

        protected virtual void OnEnable() => _instance = (T)this;
    }
}
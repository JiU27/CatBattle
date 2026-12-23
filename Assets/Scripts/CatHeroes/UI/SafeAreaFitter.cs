using UnityEngine;

namespace CatHeroes
{
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform _rt;

        void Awake()
        {
            _rt = transform as RectTransform;
            Apply(Screen.safeArea);
        }

        public void Apply(Rect safe)
        {
            if (_rt == null)
                _rt = transform as RectTransform;
            var min = safe.position;
            var max = safe.position + safe.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class UiModalStack : MonoBehaviour
    {
        public static UiModalStack Instance { get; private set; }

        public Image Overlay;
        readonly List<GameObject> _stack = new List<GameObject>();
        InputAction _cancel;

        void Awake()
        {
            Instance = this;
            if (Overlay != null)
            {
                Overlay.raycastTarget = true;
                Overlay.gameObject.SetActive(false);
            }
        }

        void OnEnable()
        {
            var asset = InputSystem.actions;
            if (asset != null)
            {
                _cancel = asset.FindAction("UI/Cancel", false);
                if (_cancel != null)
                {
                    _cancel.performed += OnCancel;
                    _cancel.Enable();
                }
            }
        }

        void OnDisable()
        {
            if (_cancel != null)
                _cancel.performed -= OnCancel;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void OnCancel(InputAction.CallbackContext ctx)
        {
            CloseTop();
        }

        public bool HasOpen
        {
            get { return _stack.Count > 0; }
        }

        public void Open(GameObject panel)
        {
            if (panel == null)
                return;
            CloseAllExceptResult(panel);
            if (!_stack.Contains(panel))
                _stack.Add(panel);
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            RefreshOverlay();
        }

        public void Close(GameObject panel)
        {
            if (panel == null)
                return;
            panel.SetActive(false);
            _stack.Remove(panel);
            RefreshOverlay();
        }

        public void CloseTop()
        {
            if (_stack.Count == 0)
                return;
            var top = _stack[_stack.Count - 1];
            if (top != null && top.name == "ResultPanel")
                return;
            Close(top);
        }

        public void CloseAll()
        {
            for (int i = 0; i < _stack.Count; i++)
            {
                if (_stack[i] != null)
                    _stack[i].SetActive(false);
            }
            _stack.Clear();
            RefreshOverlay();
        }

        void CloseAllExceptResult(GameObject keep)
        {
            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                var panel = _stack[i];
                if (panel == null || panel == keep)
                    continue;
                if (panel.name == "ResultPanel")
                    continue;
                panel.SetActive(false);
                _stack.RemoveAt(i);
            }
        }

        void RefreshOverlay()
        {
            if (Overlay == null)
                return;
            bool any = false;
            for (int i = 0; i < _stack.Count; i++)
            {
                if (_stack[i] != null && _stack[i].activeSelf)
                    any = true;
            }
            Overlay.gameObject.SetActive(any);
            if (any)
                Overlay.transform.SetAsLastSibling();
            for (int i = 0; i < _stack.Count; i++)
            {
                if (_stack[i] != null && _stack[i].activeSelf)
                    _stack[i].transform.SetAsLastSibling();
            }
        }
    }
}

using System.Collections;
using UnityEngine;

namespace CatHeroes
{
    public sealed class BattleStage : MonoBehaviour
    {
        public SpriteRenderer Background;
        public SpriteRenderer Boss;
        public SpriteRenderer BossIdle;
        public SpriteRenderer BossCharge;
        public SpriteRenderer BossBasic;
        public SpriteRenderer BossHeavy;
        public SpriteRenderer BossHurt;
        public SpriteRenderer Shadow;
        public BattleConfig Config;
        public BattleSession Session;

        [Header("Shadow")]
        public Vector2 ShadowOffset = Vector2.zero;
        public Vector2 ShadowSize = new Vector2(2.4f, 0.36f);
        [Range(0f, 1f)] public float ShadowOpacity = 0.25f;

        public string CurrentPose { get; private set; } = "Idle";

        int _token;
        Coroutine _poseRoutine;
        bool _charging;
        Vector3 _shadowBaseScale = Vector3.one;

        void Awake()
        {
            BindPoses();
            EnsureShadow();
        }

        void Start()
        {
            if (Config == null)
                Config = GameSession.Config;
            if (Session == null)
                Session = FindFirstObjectByType<BattleSession>();
            if (Config != null && Background != null && Config.Background != null)
                Background.sprite = Config.Background;
            BindPoses();
            EnsureShadow();
            ShowRestPose(true);
            if (Session != null)
            {
                Session.EventPlayed += OnEvent;
                Session.StateChanged += OnState;
                Session.Engine.Changed += OnState;
            }
        }

        void OnDestroy()
        {
            if (Session == null) return;
            Session.EventPlayed -= OnEvent;
            Session.StateChanged -= OnState;
            if (Session.Engine != null)
                Session.Engine.Changed -= OnState;
        }

        public void BindPoses()
        {
            if (BossIdle == null) BossIdle = FindPose("Boss-Idle");
            if (BossCharge == null) BossCharge = FindPose("Boss-Charge");
            if (BossBasic == null) BossBasic = FindPose("Boss-Basic");
            if (BossHeavy == null) BossHeavy = FindPose("Boss-Heavy");
            if (BossHurt == null) BossHurt = FindPose("Boss-Hurt");
            if (Background == null)
            {
                var bg = transform.Find("Background");
                if (bg != null) Background = bg.GetComponent<SpriteRenderer>();
            }
            if (Boss == null)
                Boss = BossIdle;
        }

        public bool HitBoss(Vector2 screen)
        {
            var renderer = VisibleRenderer();
            if (renderer == null || Camera.main == null)
                return screen.x > Screen.width * 0.42f && screen.y > Screen.height * 0.22f;
            var bounds = renderer.bounds;
            var min = Camera.main.WorldToScreenPoint(bounds.min);
            var max = Camera.main.WorldToScreenPoint(bounds.max);
            var rect = Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
            rect.xMin -= 24f;
            rect.xMax += 24f;
            rect.yMin -= 24f;
            rect.yMax += 24f;
            return rect.Contains(screen);
        }

        public void ClearPresentation()
        {
            _token++;
            if (_poseRoutine != null)
            {
                StopCoroutine(_poseRoutine);
                _poseRoutine = null;
            }
            _charging = false;
            ShowRestPose(true);
            ResetShadow();
        }

        void OnState()
        {
            if (Session == null || Session.Engine == null)
                return;
            if (Session.Engine.Outcome != BattleOutcome.None)
            {
                ShowPose(Session.Engine.BossHp <= 0 ? "Hurt" : RestName(), false);
                return;
            }
            var intent = Session.Engine.CurrentIntent();
            _charging = intent.Action == BossActionKind.Charge || (intent.Action == BossActionKind.Heavy && Session.Engine.BossCharged);
            if (_poseRoutine == null)
                ShowRestPose(false);
        }

        void OnEvent(BattleEvent ev)
        {
            if (ev == null) return;
            if (ev.Kind == "charge")
            {
                _charging = true;
                PlayTimed("Charge", 0.9f, false);
            }
            else if (ev.Kind == "basic")
                PlayTimed("Basic", 0.55f, true);
            else if (ev.Kind == "heavy")
                PlayTimed("Heavy", 0.7f, true);
            else if (ev.Kind == "damage")
                PlayTimed("Hurt", 0.62f, true);
        }

        void PlayTimed(string pose, float seconds, bool restore)
        {
            _token++;
            int token = _token;
            if (_poseRoutine != null)
                StopCoroutine(_poseRoutine);
            _poseRoutine = StartCoroutine(HoldPose(pose, seconds, restore, token));
        }

        IEnumerator HoldPose(string pose, float seconds, bool restore, int token)
        {
            ShowPose(pose, pose == "Heavy");
            float wait = seconds / Mathf.Max(0.5f, Session != null ? Session.Speed : 1f);
            yield return new WaitForSeconds(wait);
            if (token != _token)
                yield break;
            _poseRoutine = null;
            if (restore)
                ShowRestPose(false);
            else
                ShowPose(pose, false);
        }

        void ShowRestPose(bool force)
        {
            if (!force && _poseRoutine != null)
                return;
            var intent = Session != null && Session.Engine != null ? Session.Engine.CurrentIntent() : null;
            bool charge = intent != null && (intent.Action == BossActionKind.Charge || (intent.Action == BossActionKind.Heavy && Session.Engine.BossCharged));
            _charging = charge;
            ShowPose(charge ? "Charge" : "Idle", false);
        }

        string RestName()
        {
            return _charging ? "Charge" : "Idle";
        }

        void ShowPose(string pose, bool heavyShadow)
        {
            CurrentPose = pose;
            SetActive(BossIdle, pose == "Idle");
            SetActive(BossCharge, pose == "Charge");
            SetActive(BossBasic, pose == "Basic");
            SetActive(BossHeavy, pose == "Heavy");
            SetActive(BossHurt, pose == "Hurt");
            Boss = VisibleRenderer();
            if (heavyShadow) SquashShadow();
            else ResetShadow();
        }

        SpriteRenderer VisibleRenderer()
        {
            if (BossIdle != null && BossIdle.gameObject.activeSelf) return BossIdle;
            if (BossCharge != null && BossCharge.gameObject.activeSelf) return BossCharge;
            if (BossBasic != null && BossBasic.gameObject.activeSelf) return BossBasic;
            if (BossHeavy != null && BossHeavy.gameObject.activeSelf) return BossHeavy;
            if (BossHurt != null && BossHurt.gameObject.activeSelf) return BossHurt;
            return BossIdle;
        }

        static void SetActive(SpriteRenderer renderer, bool on)
        {
            if (renderer != null)
                renderer.gameObject.SetActive(on);
        }

        SpriteRenderer FindPose(string name)
        {
            var t = transform.Find(name);
            return t != null ? t.GetComponent<SpriteRenderer>() : null;
        }

        void EnsureShadow()
        {
            if (Shadow == null)
            {
                var existing = transform.Find("Boss-Shadow");
                if (existing != null)
                    Shadow = existing.GetComponent<SpriteRenderer>();
            }
            if (Shadow == null)
            {
                var go = new GameObject("Boss-Shadow");
                go.transform.SetParent(transform, false);
                Shadow = go.AddComponent<SpriteRenderer>();
                Shadow.sprite = BuildShadowSprite();
                Shadow.sortingOrder = -5;
                if (Background != null)
                    go.transform.SetSiblingIndex(Background.transform.GetSiblingIndex() + 1);
            }
            if (Shadow.sprite == null)
                Shadow.sprite = BuildShadowSprite();
            PlaceShadow();
        }

        void PlaceShadow()
        {
            if (Shadow == null)
                return;
            Vector3 center = new Vector3(0.15f, -3.35f, 0f);
            if (BossIdle != null)
            {
                var b = BossIdle.bounds;
                center = new Vector3(b.center.x, b.min.y + 0.08f, 0f);
            }
            Shadow.transform.position = center + (Vector3)ShadowOffset;
            float width = ShadowSize.x;
            float height = ShadowSize.y;
            if (BossIdle != null)
            {
                width = Mathf.Max(0.4f, BossIdle.bounds.size.x * 0.65f);
                height = Mathf.Max(0.08f, width * 0.15f);
            }
            Shadow.transform.localScale = new Vector3(width, height, 1f);
            _shadowBaseScale = Shadow.transform.localScale;
            var c = Color.black;
            c.a = ShadowOpacity;
            Shadow.color = c;
            Shadow.sortingOrder = -5;
        }

        void SquashShadow()
        {
            if (Shadow == null) return;
            Shadow.transform.localScale = new Vector3(_shadowBaseScale.x * 1.12f, _shadowBaseScale.y * 0.9f, 1f);
        }

        void ResetShadow()
        {
            if (Shadow == null) return;
            Shadow.transform.localScale = _shadowBaseScale;
        }

        static Sprite BuildShadowSprite()
        {
            const int w = 128;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / cx;
                    float ny = (y - cy) / cy;
                    float d = nx * nx + ny * ny;
                    float a = Mathf.Clamp01(1f - d);
                    a *= a;
                    pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}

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
        public Camera WorldCamera;

        [Header("Shadow")]
        public Vector2 ShadowOffset = Vector2.zero;
        public Vector2 ShadowSize = new Vector2(2.4f, 0.36f);
        [Range(0f, 1f)] public float ShadowOpacity = 0.25f;

        [Header("Basic 1x")]
        public float BasicHitTime = 1.10f;
        public float BasicHold = 1.46f;
        public float BasicMinHold = 0.55f;
        public float BasicIdleGap = 0.22f;

        [Header("Charge 1x")]
        public float ChargeHold = 2.52f;

        [Header("Hurt 1x")]
        public float HurtHold = 0.38f;

        [Header("Heavy 1x")]
        public float HeavyHitTime = 0.34f;
        public float HeavyHold = 1.82f;
        public float HeavyMinHold = 0.60f;
        public float HeavyIdleGap = 0.20f;

        [Header("Shake 720p")]
        public float BasicShakePixels = 3f;
        public float BasicShakeTime = 0.10f;
        public float HeavyShakePixels = 7f;
        public float HeavyShakeTime = 0.17f;
        public float ShakeEdgePad = 0.08f;

        public string CurrentPose { get; private set; } = "Idle";
        public bool IsPresenting { get; private set; }

        int _token;
        Coroutine _poseRoutine;
        Coroutine _shakeRoutine;
        Vector3 _shadowBaseScale = Vector3.one;
        Vector3 _cameraHome;
        Vector3 _viewHome;
        bool _cameraHomeSet;
        float _cameraHomeSize;
        Vector3 _backgroundHomeScale = Vector3.one;
        bool _backgroundHomeSet;

        void Awake()
        {
            BindPoses();
            EnsureShadow();
            CacheCamera();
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
            CacheCamera();
            CoverBackground();
            ShowRestPose(true);
            if (Session != null)
            {
                Session.EventPlayed += OnEvent;
                Session.StateChanged += OnState;
            }
        }

        void OnDestroy()
        {
            if (Session == null) return;
            Session.EventPlayed -= OnEvent;
            Session.StateChanged -= OnState;
        }

        void LateUpdate()
        {
            ApplyViewport();
            if (!GameSession.ScreenShake)
                ResetCamera();
            CoverBackground();
        }

        public void ApplyViewport()
        {
            CacheCamera();
            if (WorldCamera == null || !_cameraHomeSet)
                return;
            if (BattleLayout.IsPortrait)
            {
                float stage = Mathf.Max(120f, BattleLayout.StageHeight);
                float screenH = Mathf.Max(1f, Screen.height);
                bool tipOpen = CardTooltip.PortraitOpen;
                bool charge = CurrentPose == "Charge";
                float zoom = tipOpen ? (charge ? 0.70f : 0.70f) : 0.90f;
                if (tipOpen && stage < 180f)
                    zoom = charge ? 0.58f : 0.60f;
                float size = _cameraHomeSize * (screenH / stage) * zoom;
                WorldCamera.orthographicSize = size;
                float stageCenter = BattleLayout.StageCenterFromBottom;
                float pixelOffset = stageCenter - screenH * 0.5f;
                float worldPerPixel = (size * 2f) / screenH;
                // 竖屏详情在战场上沿。详情打开时再缩小并下移，露出脸和举锤。
                float lift;
                if (tipOpen)
                {
                    lift = charge ? 1.46f : 1.30f;
                    if (stage < 180f)
                        lift = charge ? 1.54f : 1.38f;
                }
                else
                    lift = charge ? 1.20f : 0.58f;
                _viewHome = _cameraHome + new Vector3(0.15f, -pixelOffset * worldPerPixel + lift, 0f);
                if (_shakeRoutine == null)
                    WorldCamera.transform.localPosition = _viewHome;
            }
            else
            {
                WorldCamera.orthographicSize = _cameraHomeSize;
                _viewHome = _cameraHome;
                if (_shakeRoutine == null)
                    WorldCamera.transform.localPosition = _cameraHome;
            }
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
            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                _shakeRoutine = null;
            }
            IsPresenting = false;
            ResetCamera();
            AudioDirector.Ensure().StopBoss();
            ShowRestPose(true);
            ResetShadow();
        }

        void OnState()
        {
            if (Session == null || Session.Engine == null)
                return;
            if (Session.Engine.Outcome != BattleOutcome.None)
            {
                if (_poseRoutine == null)
                    ShowPose(Session.Engine.BossHp <= 0 ? "Hurt" : RestName(), false);
                return;
            }
            if (Session.Busy)
                return;
            if (_poseRoutine == null)
                ShowRestPose(false);
        }

        void OnEvent(BattleEvent ev)
        {
            if (ev == null) return;
            if (Session != null && Session.Engine != null && Session.Engine.Outcome != BattleOutcome.None && ev.Kind != "damage" && ev.Kind != "burn")
            {
                if (Session.Engine.BossHp <= 0)
                    PlayTimed("Hurt", HurtHold, true, null, 0f, false, 0f);
                return;
            }
            if (ev.Kind == "charge")
                PlayCharge();
            else if (ev.Kind == "basic")
                PlayBasic();
            else if (ev.Kind == "heavy")
                PlayHeavy();
            else if (ev.Kind == "damage" && ev.Actor >= 0 && ev.Target < 0)
                PlayHurt();
        }

        void PlayBasic()
        {
            float speed = Speed();
            float hold = Mathf.Max(BasicMinHold, BasicHold) / speed;
            float hit = BasicHitTime / speed;
            float gap = BasicIdleGap / speed;
            AudioDirector.Ensure().PlayBoss(AudioEventId.BossBasic, speed);
            PlayTimed("Basic", hold, true, "basic-hit", hit, true, gap);
        }

        void PlayHeavy()
        {
            float speed = Speed();
            float hit = HeavyHitTime / speed;
            float hold = Mathf.Max(HeavyMinHold, HeavyHold) / speed;
            float gap = HeavyIdleGap / speed;
            AudioDirector.Ensure().PlayBoss(AudioEventId.BossHeavy, speed);
            PlayHeavyRoutine(hit, hold, gap);
        }

        void PlayCharge()
        {
            float speed = Speed();
            AudioDirector.Ensure().PlayBoss(AudioEventId.BossCharge, speed);
            PlayTimed("Charge", ChargeHold / speed, false, null, 0f, false, 0f);
        }

        void PlayHurt()
        {
            PlayTimed("Hurt", HurtHold / Speed(), true, null, 0f, false, 0f);
        }

        void PlayHeavyRoutine(float hit, float hold, float gap)
        {
            _token++;
            int token = _token;
            if (_poseRoutine != null)
                StopCoroutine(_poseRoutine);
            _poseRoutine = StartCoroutine(HeavyRoutine(hit, hold, gap, token));
        }

        IEnumerator HeavyRoutine(float hit, float hold, float gap, int token)
        {
            IsPresenting = true;
            ShowPose(CurrentPose == "Charge" ? "Charge" : "Idle", false);
            if (hit > 0f)
                yield return new WaitForSeconds(hit);
            if (token != _token) yield break;
            ShowPose("Heavy", true);
            Shake(false);
            NotifyHit();
            yield return new WaitForSeconds(hold);
            if (token != _token) yield break;
            ShowRestPose(true);
            if (gap > 0f)
                yield return new WaitForSeconds(gap);
            if (token != _token) yield break;
            _poseRoutine = null;
            IsPresenting = false;
        }

        void PlayTimed(string pose, float seconds, bool restore, string hitCue, float hitAt, bool shakeBasic, float idleGap)
        {
            _token++;
            int token = _token;
            if (_poseRoutine != null)
                StopCoroutine(_poseRoutine);
            _poseRoutine = StartCoroutine(HoldPose(pose, seconds, restore, hitCue, hitAt, shakeBasic, idleGap, token));
        }

        IEnumerator HoldPose(string pose, float seconds, bool restore, string hitCue, float hitAt, bool shakeBasic, float idleGap, int token)
        {
            IsPresenting = true;
            ShowPose(pose, pose == "Heavy");
            float elapsed = 0f;
            bool hitDone = hitCue == null;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                if (!hitDone && elapsed >= hitAt)
                {
                    hitDone = true;
                    if (shakeBasic)
                        Shake(true);
                    NotifyHit();
                }
                yield return null;
            }
            if (!hitDone)
                NotifyHit();
            if (token != _token)
                yield break;
            if (restore)
                ShowRestPose(true);
            else
                ShowPose(pose, false);
            if (idleGap > 0f)
                yield return new WaitForSeconds(idleGap);
            if (token != _token)
                yield break;
            _poseRoutine = null;
            IsPresenting = false;
        }

        void NotifyHit()
        {
            var hud = FindFirstObjectByType<BattleHud>();
            if (hud != null)
                hud.ApplyPendingHit();
            var fx = FindFirstObjectByType<BattleFx>();
            if (fx != null)
                fx.ApplyBossHit();
        }

        void ShowRestPose(bool force)
        {
            if (!force && _poseRoutine != null)
                return;
            ShowPose(RestName(), false);
        }

        string RestName()
        {
            bool charged = Session != null && Session.Engine != null && Session.Engine.BossCharged;
            return charged ? "Charge" : "Idle";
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
            if (BattleLayout.IsPortrait)
                ApplyViewport();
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

        float Speed()
        {
            return Mathf.Max(0.5f, Session != null ? Session.Speed : 1f);
        }

        void CoverBackground()
        {
            if (Background == null)
                return;
            if (!_backgroundHomeSet)
            {
                _backgroundHomeScale = Background.transform.localScale;
                _backgroundHomeSet = true;
            }
            Background.transform.localScale = _backgroundHomeScale;
            CacheCamera();
            if (WorldCamera == null || !WorldCamera.orthographic)
                return;
            var bounds = Background.bounds;
            float viewH = WorldCamera.orthographicSize * 2f;
            float viewW = viewH * WorldCamera.aspect;
            float sx = bounds.size.x > 0.01f ? viewW / bounds.size.x : 1f;
            float sy = bounds.size.y > 0.01f ? viewH / bounds.size.y : 1f;
            float cover = Mathf.Max(1f, sx, sy);
            if (cover > 1.001f)
                Background.transform.localScale = _backgroundHomeScale * cover;
        }

        void CacheCamera()
        {
            if (WorldCamera == null)
                WorldCamera = Camera.main;
            if (WorldCamera == null)
                return;
            if (!_cameraHomeSet)
            {
                _cameraHome = WorldCamera.transform.localPosition;
                _viewHome = _cameraHome;
                _cameraHomeSize = WorldCamera.orthographicSize;
                _cameraHomeSet = true;
            }
        }

        void Shake(bool basic)
        {
            if (!GameSession.ScreenShake)
            {
                ResetCamera();
                return;
            }
            CacheCamera();
            if (WorldCamera == null)
                return;
            if (_shakeRoutine != null)
                StopCoroutine(_shakeRoutine);
            float pixels = basic ? BasicShakePixels : HeavyShakePixels;
            float time = (basic ? BasicShakeTime : HeavyShakeTime) / Speed();
            _shakeRoutine = StartCoroutine(ShakeRoutine(basic, pixels, time));
        }

        IEnumerator ShakeRoutine(bool horizontal, float pixels, float duration)
        {
            if (WorldCamera.orthographic)
                WorldCamera.orthographicSize = _cameraHomeSize * (1f - ShakeEdgePad);
            float world = pixels * (WorldCamera.orthographicSize * 2f) / Mathf.Max(1f, Screen.height);
            float t = 0f;
            Vector3 home = _viewHome;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
                float wave = Mathf.Sin(t * 70f) * world * k;
                Vector3 offset = horizontal ? new Vector3(wave, 0f, 0f) : new Vector3(0f, wave, 0f);
                WorldCamera.transform.localPosition = home + offset;
                yield return null;
            }
            ResetCamera();
            _shakeRoutine = null;
        }

        void ResetCamera()
        {
            if (WorldCamera == null || !_cameraHomeSet)
                return;
            WorldCamera.transform.localPosition = BattleLayout.IsPortrait ? _viewHome : _cameraHome;
            if (WorldCamera.orthographic && _cameraHomeSet && !BattleLayout.IsPortrait)
                WorldCamera.orthographicSize = _cameraHomeSize;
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
                return;
            if (Shadow.sprite == null)
                Shadow.sprite = BuildShadowSprite();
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

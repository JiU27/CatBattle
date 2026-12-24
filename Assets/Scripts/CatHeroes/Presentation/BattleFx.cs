using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatHeroes
{
    public sealed class BattleFx : MonoBehaviour
    {
        public BattleSession Session;
        public BattleConfig Config;
        public TMP_FontAsset BoldFont;
        public RectTransform OverlayRoot;
        public Image CutWarrior;
        public Image CutAssassin;
        public Image CutPriest;
        public GameObject CutRoot;
        public Sprite Slash;
        public Sprite Flare;
        public Sprite Drop;
        public Sprite Leaf;
        public Sprite Steam;
        public Sprite Spark;
        public Sprite Halo;
        public Sprite Dust;
        public Sprite Divine;
        public Image FxImage;
        public Sprite WarAligned;
        public Sprite RogAligned;
        public Sprite PriAligned;
        public Sprite WarTight;
        public Sprite RogTight;
        public Sprite PriTight;

        string _lastPlayedCard;
        BattleEvent _pendingBossHit;

        void Start()
        {
            if (Session == null)
                Session = FindFirstObjectByType<BattleSession>();
            if (Config == null)
                Config = GameSession.Config;
            if (Session != null)
                Session.EventPlayed += OnEvent;
            if (CutRoot != null)
                CutRoot.SetActive(false);
            if (FxImage != null)
                FxImage.enabled = false;
        }

        void OnDestroy()
        {
            if (Session != null)
                Session.EventPlayed -= OnEvent;
            StopAllCoroutines();
        }

        public void Clear()
        {
            StopAllCoroutines();
            _lastPlayedCard = null;
            _pendingBossHit = null;
            if (CutRoot != null) CutRoot.SetActive(false);
            if (FxImage != null) FxImage.enabled = false;
            ClearFloats();
        }

        void ClearFloats()
        {
            if (OverlayRoot == null)
                return;
            for (int i = OverlayRoot.childCount - 1; i >= 0; i--)
            {
                var child = OverlayRoot.GetChild(i);
                if (child != null && child.name == "Float")
                    Destroy(child.gameObject);
            }
        }

        void OnEvent(BattleEvent ev)
        {
            if (ev == null)
                return;
            var audio = AudioDirector.Ensure();
            if (ev.Kind == "submit")
            {
                _lastPlayedCard = ev.Text;
            }
            else if (ev.Kind == "team")
            {
                audio.Play(AudioEventId.TeamSummon);
                StartCoroutine(PlayCutIn());
            }
            else if (ev.Kind == "damage")
                PlayAttackAudio(ev, audio);
            else if (ev.Kind == "burn")
                audio.Play(AudioEventId.Burn);
            else if (ev.Kind == "heal")
                audio.Play(AudioEventId.Heal);
            else if (ev.Kind == "shield")
                audio.Play(_lastPlayedCard == "水幕" ? AudioEventId.WaterCurtain : AudioEventId.IronTail);
            else if (ev.Kind == "taunt")
                audio.Play(AudioEventId.Taunt);
            else if (ev.Kind == "charge" || ev.Kind == "basic" || ev.Kind == "heavy")
            {
                // Boss action audio is owned by BattleStage so pose timing can follow the clip.
            }

            if (ev.Kind == "basic" || ev.Kind == "heavy")
            {
                _pendingBossHit = ev;
                return;
            }

            Sprite fx = null;
            if (ev.Kind == "heal") fx = Leaf;
            else if (ev.Kind == "shield") fx = Halo;
            else if (ev.Kind == "charge") fx = Steam;
            if (fx != null)
                StartCoroutine(Flash(fx, false));
            if (!GameSession.DamageNumbers)
                return;
            if (ev.Kind == "damage" || ev.Kind == "heal" || ev.Kind == "shield")
                SpawnNumber(ev);
        }

        public void ApplyBossHit()
        {
            var ev = _pendingBossHit;
            _pendingBossHit = null;
            if (ev == null)
                return;
            if (!GameSession.DamageNumbers)
                return;
            SpawnNumber(ev);
        }

        void PlayAttackAudio(BattleEvent ev, AudioDirector audio)
        {
            if (ev.Actor < 0)
            {
                audio.Play(AudioEventId.TeamHit);
                return;
            }
            if (_lastPlayedCard == "火焰爪") audio.Play(AudioEventId.FlameClaw);
            else if (_lastPlayedCard == "风刃") audio.Play(AudioEventId.WindBlade);
            else if (_lastPlayedCard == "爪击·水") audio.Play(AudioEventId.WaterClaw);
            else if (ev.Actor == (int)HeroId.Assassin) audio.Play(AudioEventId.ClawAssassin);
            else if (ev.Actor == (int)HeroId.Priest) audio.Play(AudioEventId.WaterClaw);
            else audio.Play(AudioEventId.ClawWarrior);
        }

        IEnumerator Flash(Sprite sprite, bool onBoss)
        {
            if (FxImage == null) yield break;
            FxImage.sprite = sprite;
            FxImage.enabled = true;
            if (BattleLayout.IsPortrait)
            {
                float y = BattleLayout.StageCenterFromBottom - BattleLayout.CanvasHeight * 0.5f;
                FxImage.rectTransform.anchoredPosition = onBoss ? new Vector2(0f, y) : new Vector2(0f, y - 80f);
            }
            else
                FxImage.rectTransform.anchoredPosition = onBoss ? new Vector2(220, 40) : new Vector2(-520, 80);
            float wait = 0.28f / Mathf.Max(0.5f, Session != null ? Session.Speed : 1f);
            yield return new WaitForSeconds(wait);
            FxImage.enabled = false;
        }

        IEnumerator PlayCutIn()
        {
            if (CutRoot == null || Session == null || Session.Engine == null)
                yield break;
            int alive = Session.Engine.AliveCount();
            BindCut(CutWarrior, 0, alive);
            BindCut(CutAssassin, 1, alive);
            BindCut(CutPriest, 2, alive);
            CutRoot.SetActive(true);
            float wait = 0.7f / Mathf.Max(0.5f, Session.Speed);
            yield return new WaitForSeconds(wait);
            CutRoot.SetActive(false);
        }

        void BindCut(Image image, int hero, int alive)
        {
            if (image == null)
                return;
            bool living = Session.Engine.IsAlive(hero);
            image.enabled = living;
            if (!living)
                return;
            Sprite sprite = null;
            if (alive >= 3)
                sprite = hero == 0 ? WarAligned : hero == 1 ? RogAligned : PriAligned;
            else
                sprite = hero == 0 ? WarTight : hero == 1 ? RogTight : PriTight;
            if (sprite == null && Config != null && Config.Heroes != null && hero < Config.Heroes.Length && Config.Heroes[hero] != null && Config.Heroes[hero].Visual != null)
                sprite = Config.Heroes[hero].Visual.CutIn;
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        void SpawnNumber(BattleEvent ev)
        {
            if (OverlayRoot == null)
                return;
            var go = new GameObject("Float", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(OverlayRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(160, 56);
            bool heroHit = ev.Kind == "basic" || ev.Kind == "heavy";
            if (BattleLayout.IsPortrait)
            {
                float y = BattleLayout.StageCenterFromBottom - BattleLayout.CanvasHeight * 0.5f;
                rt.anchoredPosition = ev.Kind == "damage" ? new Vector2(0f, y + 20f) : new Vector2(-80f + Mathf.Max(0, ev.Target) * 80f, y - 40f);
            }
            else
                rt.anchoredPosition = ev.Kind == "damage" ? new Vector2(220, 60) : heroHit ? new Vector2(-520, 180 - Mathf.Max(0, ev.Target) * 110) : new Vector2(-620, 180 - ev.Target * 110);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = BoldFont;
            tmp.fontSize = 36;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            tmp.color = ev.Kind == "heal" ? new Color(0.45f, 0.95f, 0.55f) : ev.Kind == "shield" ? new Color(0.55f, 0.8f, 1f) : new Color(1f, 0.85f, 0.3f);
            tmp.text = (ev.Kind == "heal" ? "+" : ev.Kind == "shield" ? "盾+" : "-") + ev.Amount;
            StartCoroutine(FloatAndDestroy(rt, tmp));
        }

        IEnumerator FloatAndDestroy(RectTransform rt, TextMeshProUGUI tmp)
        {
            float t = 0f;
            float dur = 0.55f / Mathf.Max(0.5f, Session != null ? Session.Speed : 1f);
            Vector2 start = rt.anchoredPosition;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = t / dur;
                rt.anchoredPosition = start + new Vector2(0, 40f * k);
                var c = tmp.color;
                c.a = 1f - k;
                tmp.color = c;
                yield return null;
            }
            Destroy(rt.gameObject);
        }
    }
}

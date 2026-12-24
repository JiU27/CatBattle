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
            if (CutRoot != null) CutRoot.SetActive(false);
            if (FxImage != null) FxImage.enabled = false;
        }

        void OnEvent(BattleEvent ev)
        {
            if (ev == null)
                return;
            if (ev.Kind == "team")
                StartCoroutine(PlayCutIn());
            Sprite fx = null;
            if (ev.Kind == "damage") fx = Slash;
            else if (ev.Kind == "heal") fx = Leaf;
            else if (ev.Kind == "shield") fx = Halo;
            else if (ev.Kind == "heavy") fx = Dust;
            else if (ev.Kind == "charge") fx = Steam;
            if (fx != null)
                StartCoroutine(Flash(fx, ev.Kind == "damage" || ev.Kind == "heavy"));
            if (!GameSession.DamageNumbers)
                return;
            if (ev.Kind == "damage" || ev.Kind == "heal" || ev.Kind == "shield")
                SpawnNumber(ev);
        }

        IEnumerator Flash(Sprite sprite, bool onBoss)
        {
            if (FxImage == null) yield break;
            FxImage.sprite = sprite;
            FxImage.enabled = true;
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
                sprite = hero == 0 ? _warA : hero == 1 ? _rogA : _priA;
            else
                sprite = hero == 0 ? _warT : hero == 1 ? _rogT : _priT;
            if (sprite == null && Config != null && Config.Heroes != null && hero < Config.Heroes.Length && Config.Heroes[hero] != null && Config.Heroes[hero].Visual != null)
                sprite = Config.Heroes[hero].Visual.CutIn;
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        public Sprite WarAligned;
        public Sprite RogAligned;
        public Sprite PriAligned;
        public Sprite WarTight;
        public Sprite RogTight;
        public Sprite PriTight;

        Sprite _warA { get { return WarAligned; } }
        Sprite _rogA { get { return RogAligned; } }
        Sprite _priA { get { return PriAligned; } }
        Sprite _warT { get { return WarTight; } }
        Sprite _rogT { get { return RogTight; } }
        Sprite _priT { get { return PriTight; } }

        void SpawnNumber(BattleEvent ev)
        {
            if (OverlayRoot == null)
                return;
            var go = new GameObject("Float", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(OverlayRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(160, 48);
            rt.anchoredPosition = ev.Kind == "damage" ? new Vector2(220, 60) : new Vector2(-620, 180 - ev.Target * 110);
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

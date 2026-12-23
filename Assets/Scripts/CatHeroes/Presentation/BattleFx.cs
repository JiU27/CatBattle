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
        }

        void OnDestroy()
        {
            if (Session != null)
                Session.EventPlayed -= OnEvent;
        }

        void OnEvent(BattleEvent ev)
        {
            if (ev == null)
                return;
            if (ev.Kind == "team")
                StartCoroutine(PlayCutIn());
            if (!GameSession.DamageNumbers)
                return;
            if (ev.Kind == "damage" || ev.Kind == "heal" || ev.Kind == "shield")
                SpawnNumber(ev);
        }

        IEnumerator PlayCutIn()
        {
            if (CutRoot == null || Session == null || Session.Engine == null)
                yield break;
            BindCut(CutWarrior, 0);
            BindCut(CutAssassin, 1);
            BindCut(CutPriest, 2);
            CutRoot.SetActive(true);
            float wait = 0.55f / Mathf.Max(0.5f, Session.Speed);
            yield return new WaitForSeconds(wait);
            CutRoot.SetActive(false);
        }

        void BindCut(Image image, int hero)
        {
            if (image == null)
                return;
            bool alive = Session.Engine.IsAlive(hero);
            image.enabled = alive;
            if (!alive || Config == null || Config.Heroes == null || hero >= Config.Heroes.Length)
                return;
            var vis = Config.Heroes[hero] != null ? Config.Heroes[hero].Visual : null;
            if (vis != null && vis.CutIn != null)
                image.sprite = vis.CutIn;
            image.preserveAspect = true;
        }

        void SpawnNumber(BattleEvent ev)
        {
            if (OverlayRoot == null)
                return;
            var go = new GameObject("Float", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(OverlayRoot, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(160, 48);
            rt.anchoredPosition = ev.Kind == "damage" ? new Vector2(180, 80) : new Vector2(-520 + ev.Target * 20, 180 - ev.Target * 120);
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

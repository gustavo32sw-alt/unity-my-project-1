using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Eldren.UI
{
    /// Números de dano. O Health não informa o valor do golpe, então a queda de vida é medida a cada quadro.
    public class DamageNumberPool : MonoBehaviour
    {
        const float Life = 0.9f;

        [SerializeField] AnimeUITheme theme;
        [SerializeField] TextMeshPro prefab;

        class Number { public TextMeshPro text; public float born; public Vector3 from; }

        readonly List<Number> live = new List<Number>();
        readonly Stack<Number> free = new Stack<Number>();
        readonly Dictionary<Health, float> last = new Dictionary<Health, float>();
        Health[] watched = new Health[0];

        /// Último alvo atingido, para o Target Frame.
        public Health LastHit { get; private set; }
        public float LastHitTime { get; private set; } = -99;

        void Start() => watched = FindObjectsByType<Health>();

        void LateUpdate()
        {
            foreach (var h in watched)
            {
                if (!h) continue;
                float now = h.Current;
                if (last.TryGetValue(h, out float before) && now < before)
                {
                    bool me = h == Game.I.PlayerHealth;
                    Spawn(h.transform.position + Vector3.up * 1.9f, before - now, me ? theme.danger : theme.pearl);
                    if (!me) { LastHit = h; LastHitTime = Time.time; }
                }
                last[h] = now;
            }
            var cam = Camera.main;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var n = live[i];
                float t = (Time.time - n.born) / Life;
                if (t >= 1 || !cam)
                {
                    n.text.gameObject.SetActive(false);
                    free.Push(n);
                    live.RemoveAt(i);
                    continue;
                }
                n.text.transform.SetPositionAndRotation(n.from + Vector3.up * (1 - (1 - t) * (1 - t)), cam.transform.rotation);
                n.text.alpha = 1 - t * t;
            }
        }

        void Spawn(Vector3 at, float amount, Color color)
        {
            var n = free.Count > 0 ? free.Pop() : new Number { text = Instantiate(prefab, transform) };
            n.text.gameObject.SetActive(true);
            n.text.text = Mathf.RoundToInt(amount).ToString();
            n.text.color = color;
            n.born = Time.time;
            n.from = at + Random.insideUnitSphere * 0.25f;
            live.Add(n);
        }

        public static TextMeshPro CreatePrefab(AnimeUITheme t)
        {
            var x = new GameObject("PF_DamageNumber").AddComponent<TextMeshPro>();
            x.font = t.font;
            x.fontSharedMaterial = t.fontMaterial;
            x.fontSize = 5;
            x.fontStyle = FontStyles.Bold;
            x.alignment = TextAlignmentOptions.Center;
            x.rectTransform.sizeDelta = new Vector2(3, 1);
            x.text = "12";
            return x;
        }

        public void Build(AnimeUITheme t, TextMeshPro numberPrefab) { theme = t; prefab = numberPrefab; }
    }
}

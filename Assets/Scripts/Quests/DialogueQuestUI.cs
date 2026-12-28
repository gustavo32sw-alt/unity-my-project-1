using System.Linq;
using Eldren.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Eldren.Quests
{
    /// Caixa de diálogo: primeiro as falas do NPC, depois entrega ou oferta de missão regional.
    /// E / Espaço / clique avançam; na oferta, F aceita ou entrega e E dispensa.
    public class DialogueQuestUI : MonoBehaviour
    {
        const float CharsPerSecond = 55;

        [SerializeField] UIPanelTransition panel;
        [SerializeField] TextMeshProUGUI speaker, body, hint, rewards;
        [SerializeField] GameObject buttons, card;
        [SerializeField] Button primary, secondary;

        string[] lines;
        string npc;
        int line, openedFrame;
        float shown;
        QuestDefinition offer, turnIn;

        public bool IsOpen { get; private set; }
        bool Choosing => offer || turnIn;

        void Start()
        {
            primary.onClick.AddListener(Confirm);
            secondary.onClick.AddListener(Close);
        }

        public void Open(string who, string[] what)
        {
            var target = Interactable.All.OfType<Npc>().FirstOrDefault(n => n.dialogue.displayName == who);
            npc = target ? target.dialogue.npc : "";
            speaker.text = who;
            lines = what ?? new string[0];
            line = 0;
            offer = turnIn = null;
            openedFrame = Time.frameCount;
            IsOpen = true;
            HudController.I.MarkChange();
            Game.I.PlayerHealth.Invulnerable = true; // ninguém apanha lendo
            panel.Show(true);
            if (npc != "") QuestManager.I.Report(ObjectiveType.TalkToNpc, npc);
            if (lines.Length > 0) ShowLine(lines[0]);
            else NextStage();
        }

        void ShowLine(string text)
        {
            buttons.SetActive(false);
            card.SetActive(false);
            Type(text);
        }

        void Type(string text)
        {
            body.text = text;
            body.maxVisibleCharacters = 0;
            body.ForceMeshUpdate();
            shown = 0;
        }

        bool Typing => body.maxVisibleCharacters < body.textInfo.characterCount;

        void Update()
        {
            if (!IsOpen) return;
            if (Typing)
            {
                shown += Time.unscaledDeltaTime * CharsPerSecond;
                body.maxVisibleCharacters = Mathf.FloorToInt(shown);
            }
            hint.text = Choosing ? "" : $"[E] {(Typing ? "mostrar tudo" : "continuar")}   {line + 1}/{Mathf.Max(1, lines.Length)}";
            if (Time.frameCount <= openedFrame) return; // a tecla que abriu não pode pular a primeira fala

            var k = Keyboard.current;
            var m = Mouse.current;
            var g = Gamepad.current;
            bool e = k != null && k.eKey.wasPressedThisFrame;
            if (Choosing)
            {
                if ((k != null && k.fKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame)) Confirm();
                else if (e || (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame)) Close();
            }
            else if (e || (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                || (m != null && m.leftButton.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame)) Advance();
        }

        public void Advance()
        {
            if (!IsOpen) return;
            if (Typing) { body.maxVisibleCharacters = int.MaxValue; return; }
            if (Choosing) { Close(); return; }
            if (++line < lines.Length) ShowLine(lines[line]);
            else NextStage();
        }

        /// Depois das falas: entrega tem prioridade sobre oferta; sem nenhuma, fecha.
        void NextStage()
        {
            offer = turnIn = null;
            if (npc != "") turnIn = QuestManager.I.ReadyFor(npc);
            if (npc != "" && !turnIn) offer = QuestManager.I.OfferFrom(npc);
            var q = turnIn ? turnIn : offer;
            if (!q) { Close(); return; }
            Type($"<color=#EBD28C>{q.title}</color>\n{(turnIn ? q.turnInText : q.offerText)}");
            rewards.text = $"<color=#EBD28C>Recompensas</color>\n{QuestGameBridge.RewardText(q.rewards)}";
            primary.Label(turnIn ? "[F] Entregar" : "[F] Aceitar Missão");
            secondary.Label(turnIn ? "[E] Fechar" : "[E] Agora não");
            buttons.SetActive(true);
            card.SetActive(true);
        }

        void Confirm()
        {
            if (turnIn)
            {
                QuestManager.I.TurnIn(turnIn.questId);
                NextStage(); // o mesmo NPC pode ter a próxima
            }
            else if (offer)
            {
                QuestManager.I.Accept(offer.questId);
                Close();
            }
        }

        void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            offer = turnIn = null;
            Game.I.PlayerHealth.Invulnerable = false;
            HudController.I.MarkChange();
            panel.Show(false);
        }

        public void Build(AnimeUITheme t)
        {
            var p = UIFactory.Panel("Diálogo", transform, t, AnimeUITheme.Alpha(t.gold, 0.72f)).Place(0.5f, 0, 0, 42, 1180, 224);
            panel = UIPanelTransition.Add(p, t, Vector2.down);

            // Placa de nome elevada estilo Genshin Impact com estrela dourada
            var badge = UIFactory.Panel("Nome", p.transform, t, t.gold).Place(0, 1, 42, 22, 280, 46);
            badge.color = AnimeUITheme.Alpha(t.glass, 0.96f);
            UIFactory.Img("Estrela", badge.transform, t.star4 ? t.star4 : t.diamond, t.gold).Place(0, 0.5f, 14, 0, 14, 14);
            speaker = UIFactory.Text("Texto", badge.transform, t, "Mira", 24, t.gold, TextAlignmentOptions.Center).Stretch(32, 0, 14, 0);

            body = UIFactory.Text("Fala", p.transform, t, "", 25, t.pearl, TextAlignmentOptions.TopLeft).Stretch(48, 44, 48, 38);
            hint = UIFactory.Text("Dica", p.transform, t, "", 16, AnimeUITheme.Alpha(t.textSecondary, 0.9f), TextAlignmentOptions.Right).Place(1, 0, -34, 14, 420, 24);

            var c = UIFactory.Panel("Recompensas", p.transform, t, AnimeUITheme.Alpha(t.gold, 0.65f)).Place(0, 0, 0, 240, 540, 84);
            card = c.gameObject;
            rewards = UIFactory.Text("Texto", c.transform, t, "", 19, t.pearl).Stretch(24, 6, 24, 6);

            var row = UIFactory.Rect("Botões", p.transform).Place(1, 0, 0, 240, 560, 54);
            buttons = row.gameObject;
            primary = UIFactory.Pill("Principal", row, t, "Aceitar Missão", true).Place(1, 0, 0, 0, 280, 54);
            secondary = UIFactory.Pill("Secundário", row, t, "Agora não").Place(1, 0, -296, 0, 240, 54);
            buttons.SetActive(false);
            card.SetActive(false);
        }
    }
}

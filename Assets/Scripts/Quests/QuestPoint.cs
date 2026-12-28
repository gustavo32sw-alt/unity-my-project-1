using UnityEngine;

namespace Eldren.Quests
{
    /// Ponto de missão sem modelo 3D: chegar perto (ReachRegion) ou interagir (Collect).
    /// Usa o Interactable do jogo, então a tecla e o aviso de interação já funcionam.
    public class QuestPoint : Interactable
    {
        public ObjectiveType type = ObjectiveType.ReachRegion;
        public string targetId;
        public string verb = "Investigar";
        [TextArea] public string message;
        [Tooltip("Visível só enquanto a missão pede este ponto")]
        public GameObject visual;

        bool used;
        float nextCheck;

        public bool Needed { get; private set; }
        public override string Verb => verb;
        public override bool Available => Needed && type != ObjectiveType.ReachRegion;

        void Update()
        {
            if (Time.time < nextCheck || !QuestManager.I) return;
            nextCheck = Time.time + 0.2f;
            bool wanted = QuestManager.I.Needs(type, targetId);
            if (!wanted) used = false; // missão abandonada ou refeita: o ponto volta a valer
            Needed = wanted && !used;
            if (visual && visual.activeSelf != Needed) visual.SetActive(Needed);
            if (!Needed || type != ObjectiveType.ReachRegion) return;
            var d = Game.I.player.transform.position - transform.position;
            d.y = 0;
            if (d.magnitude < range) Interact();
        }

        public override void Interact()
        {
            used = true;
            Needed = false;
            if (visual) visual.SetActive(false);
            if (!string.IsNullOrEmpty(message)) Game.I.hud.Toast(message);
            QuestManager.I.Report(type, targetId);
        }
    }
}

using UnityEngine;
using UnityEngine.InputSystem;

namespace Eldren.UI
{
    /// Hotbar 1–5 e Q: custo, recarga e aviso. As ações chamam só a API pública já existente do combate.
    [DefaultExecutionOrder(-40)] // depois de ClassWeapon, antes de a HUD ler os ícones
    public class SkillBar : MonoBehaviour
    {
        public SkillDefinition[] skills = new SkillDefinition[0];
        [Tooltip("Ocupa a tecla 1 de quem usa o cajado")] public SkillDefinition mageAttack;

        static readonly Key[] Keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Q };
        float[] readyAt;

        void Awake() => readyAt = new float[skills.Length];

        void Start()
        {
            if (mageAttack && Game.I.player.GetComponent<PlayerCombat>().Staff) skills[0] = mageAttack;
        }

        public float Remaining(int i) => Mathf.Max(0, readyAt[i] - Time.time);

        void Update()
        {
            if (Keyboard.current == null || HudController.I.Blocking) return;
            for (int i = 0; i < skills.Length && i < Keys.Length; i++)
                if (Keyboard.current[Keys[i]].wasPressedThisFrame) Use(i);
        }

        public bool Use(int i)
        {
            var s = skills[i];
            var hp = Game.I.PlayerHealth;
            if (Remaining(i) > 0 || hp.Current <= 0) return false;
            if (s.effect == SkillEffect.Unavailable) return Refuse(s.displayName, "Ainda não disponível no combate");
            var combat = Game.I.player.GetComponent<PlayerCombat>();
            if (Locked(s)) return Refuse(s.displayName, "Só o Arcanista, com o cajado, usa esta magia");
            if (s.effect == SkillEffect.Heal && hp.Current >= hp.max) return Refuse("Vida cheia", "");
            if (s.effect == SkillEffect.Dodge && !Game.I.player.Grounded) return false;
            if (!PlayerStats.I.Spend(s.manaCost)) return Refuse("Mana insuficiente", $"{s.displayName}: {s.manaCost:0}");
            readyAt[i] = Time.time + s.cooldown;
            if (s.effect == SkillEffect.Attack) combat.Attack();
            else if (s.effect == SkillEffect.Dodge) combat.Dodge();
            else if (s.effect == SkillEffect.Bolt) combat.Bolt(s.amount, 1.8f);
            else if (s.effect == SkillEffect.Shield) combat.Shield();
            else hp.Restore(hp.Current + s.amount);
            return true;
        }

        /// Magia na mão de quem não carrega o cajado.
        public static bool Locked(SkillDefinition s) => s.effect is SkillEffect.Bolt or SkillEffect.Shield && !Game.I.player.GetComponent<PlayerCombat>().Staff;

        static bool Refuse(string title, string sub)
        {
            HudController.I.Toast(title, sub);
            return false;
        }
    }
}

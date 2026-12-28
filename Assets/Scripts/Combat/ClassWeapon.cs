using Eldren.UI;
using UnityEngine;

namespace Eldren.Combat
{
    /// Uma arma e um traje por vez: Arcanista, Espadachim (e quem não criou personagem) ou a armadura das outras classes.
    [DefaultExecutionOrder(-50)] // a barra de habilidades pergunta pelo cajado no Start
    public class ClassWeapon : MonoBehaviour
    {
        public GameObject staff, sword, shield; // o escudo de cavaleiro tapava as poses de magia
        public RuntimeAnimatorController mageAnimations;
        public GameObject outfit; // traje do Arcanista
        public GameObject[] knightArmor; // roupa e armadura das outras classes
        public GameObject[] swordsman; // traje, braços à mostra, luvas e espada do Espadachim

        RuntimeAnimatorController knightAnimations;

        void Start() // depois de PlayerStats.Awake, que lê a classe do save
        {
            // na tela de criação não há PlayerStats: quem veste é CharacterCreationUI
            if (PlayerStats.I) Dress(PlayerStats.I.Class ? PlayerStats.I.Class.classId : "espadachim");
        }

        public void Dress(string classId)
        {
            bool mage = classId == "arcanista", armored = classId is "guardiao" or "patrulheiro";
            var anim = GetComponentInChildren<Animator>();
            if (!knightAnimations) knightAnimations = anim.runtimeAnimatorController;
            staff.SetActive(mage);
            sword.SetActive(armored);
            if (shield) shield.SetActive(armored);
            if (outfit)
            {
                outfit.SetActive(mage);
                foreach (var piece in knightArmor) piece.SetActive(armored);
                foreach (var piece in swordsman) piece.SetActive(!mage && !armored);
            }
            var wanted = mage && mageAnimations ? mageAnimations : knightAnimations;
            if (anim.runtimeAnimatorController != wanted) anim.runtimeAnimatorController = wanted;
            anim.SetBool("Grounded", true); // parado no pedestal, senão entra na pose de queda
        }
    }
}

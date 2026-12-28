using UnityEngine;

namespace Eldren.Quests
{
    /// Nome e id de um inimigo para a UI e as missões. Não altera vida, dano nem comportamento.
    public class EnemyTag : MonoBehaviour
    {
        public string targetId, displayName;
    }
}

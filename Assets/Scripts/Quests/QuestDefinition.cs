using System;
using UnityEngine;

namespace Eldren.Quests
{
    public enum ObjectiveType { Kill, Collect, TalkToNpc, ReachRegion }

    [Serializable]
    public class QuestObjective
    {
        public ObjectiveType type;
        public string text;
        [Tooltip("Kill: EnemyTag (vazio = qualquer inimigo). Collect: item ou QuestPoint. TalkToNpc: id do NPC. ReachRegion: LocationAnchor ou QuestPoint.")]
        public string targetId;
        [Min(1)] public int count = 1;
    }

    [Serializable]
    public class QuestRewardItem
    {
        public string displayName;
        [Tooltip("Opcional: id de um ItemDef. Vazio = só texto, nada entra na bolsa.")]
        public string itemId;
        [Min(1)] public int count = 1;
        public Sprite icon;
    }

    [Serializable]
    public class QuestRewards
    {
        public int xp, gold;
        public QuestRewardItem[] items = new QuestRewardItem[0];
    }

    /// Missão regional: aceita e entregue com um NPC. A história principal continua em QuestDef/QuestLog.
    [CreateAssetMenu(menuName = "Eldren/Missão regional")]
    public class QuestDefinition : ScriptableObject
    {
        public string questId, title, regionName;
        [TextArea] public string summary;
        [Min(1)] public int recommendedLevel = 1;
        public string prerequisiteQuestId;

        [Header("NPC que oferece e recebe")]
        public string giverNpcId;
        [TextArea] public string offerText, turnInText;

        public QuestObjective[] objectives = new QuestObjective[0];
        public QuestRewards rewards = new QuestRewards();
    }
}

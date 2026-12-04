#nullable enable
using System;

namespace Yggdrasil.Rules
{
    /// <summary>
    /// Faction decks for the battle screen. The Unity client keeps a ScriptableObject
    /// with this field layout and loads it through <c>Resources</c>. Headless hosts
    /// read <c>Content~/Assets/Godwoven/Resources/Battle/BattleCardCatalog.asset</c>.
    /// </summary>
    public sealed class BattleCardCatalog
    {
        public const string ResourcePath = "Battle/BattleCardCatalog";

        public Faction[] factions = Array.Empty<Faction>();

        [Serializable]
        public sealed class Faction
        {
            public string id = "GREEK";
            public string displayName = "Greek";
            public CardDefinition[] cards = Array.Empty<CardDefinition>();
        }
    }
}

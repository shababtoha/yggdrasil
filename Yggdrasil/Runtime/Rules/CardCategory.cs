#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;

namespace Yggdrasil.Rules
{
    public enum CardCategory { Mortal, Hero, God }

    // Visual identity derives from combat class, never from cost, level or faction.
    public static class CardCategories
    {
        public static CardCategory FromClass(string classTag)
        {
            if (string.Equals(classTag, "God", StringComparison.OrdinalIgnoreCase)) return CardCategory.God;
            if (string.Equals(classTag, "Hero", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(classTag, "Demigod", StringComparison.OrdinalIgnoreCase)) return CardCategory.Hero;
            return CardCategory.Mortal;
        }

        public static string Label(CardCategory category) => category == CardCategory.God ? "GODS" :
            category == CardCategory.Hero ? "HEROES / DEMIGODS" : "MORTALS";
        public static string ShortLabel(CardCategory category) => category == CardCategory.God ? "GOD" :
            category == CardCategory.Hero ? "HERO" : "MORTAL";
        public static CardTint Metal(CardCategory category) => category == CardCategory.God ? new CardTint(.96f,.75f,.32f) :
            category == CardCategory.Hero ? new CardTint(.77f,.86f,.94f) : new CardTint(.67f,.43f,.26f);
    }
}

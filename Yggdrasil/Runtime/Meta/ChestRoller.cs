#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;

namespace Yggdrasil.Meta
{
    /// <summary>Seedable source of non-negative ints. <see cref="State"/> is persisted with the mock profile.</summary>
    public interface IRandomSource
    {
        int NextInt(int exclusiveUpperBound);
        ulong State { get; }
    }

    /// <summary>SplitMix64 stream. The same seed yields the same sequence.</summary>
    public sealed class SeededRng : IRandomSource
    {
        ulong state;

        public SeededRng(int seed)
        {
            state = (ulong)(uint)seed + 0x9E3779B97F4A7C15UL;
        }

        public static SeededRng FromState(ulong state)
        {
            return new SeededRng(state);
        }

        SeededRng(ulong state)
        {
            this.state = state;
        }

        public ulong State { get { return state; } }

        public int NextInt(int exclusiveUpperBound)
        {
            if (exclusiveUpperBound <= 0)
                throw new ArgumentOutOfRangeException(nameof(exclusiveUpperBound));

            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return (int)(z % (uint)exclusiveUpperBound);
        }
    }

    /// <summary>Rolls one chest from the shared odds, chest floors, and pity counters.</summary>
    public static class ChestRoller
    {
        public static Rarity RollSlotRarity(IRandomSource rng)
        {
            int roll = rng.NextInt(MetaEconomy.WeightTotal);
            if (roll < MetaEconomy.CommonWeight) return Rarity.Common;
            if (roll < MetaEconomy.CommonWeight + MetaEconomy.RareWeight) return Rarity.Rare;
            if (roll < MetaEconomy.CommonWeight + MetaEconomy.RareWeight + MetaEconomy.EpicWeight) return Rarity.Epic;
            return Rarity.Legendary;
        }

        public static List<CardCatalogEntry> Roll(ChestDefinition definition, int chestsSinceEpic,
            int chestsSinceLegendary, IRandomSource rng)
        {
            // A streak of 9 dry chests means this open is the 10th without that rarity.
            bool forceLegendary = chestsSinceLegendary >= MetaEconomy.LegendaryPityChests - 1;
            bool forceEpic = chestsSinceEpic >= MetaEconomy.EpicPityChests - 1;
            Rarity? floor = definition.MinimumRarity;
            if (forceLegendary) floor = Rarity.Legendary;
            else if (forceEpic) floor = Raise(floor, Rarity.Epic);

            var cards = new List<CardCatalogEntry>(definition.CardCount);
            for (int i = 0; i < definition.CardCount; i++)
                cards.Add(CardCatalog.Pick(RollSlotRarity(rng), rng));

            if (floor.HasValue && !Meets(cards, floor.Value))
                cards[0] = CardCatalog.Pick(RollAtLeast(floor.Value, rng), rng);

            return cards;
        }

        static Rarity Raise(Rarity? current, Rarity minimum)
        {
            if (!current.HasValue || minimum > current.Value) return minimum;
            return current.Value;
        }

        static bool Meets(List<CardCatalogEntry> cards, Rarity floor)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].Rarity >= floor) return true;
            }
            return false;
        }

        static Rarity RollAtLeast(Rarity floor, IRandomSource rng)
        {
            if (floor == Rarity.Legendary) return Rarity.Legendary;
            if (floor == Rarity.Epic)
            {
                int roll = rng.NextInt(MetaEconomy.EpicWeight + MetaEconomy.LegendaryWeight);
                return roll < MetaEconomy.EpicWeight ? Rarity.Epic : Rarity.Legendary;
            }

            if (floor == Rarity.Rare)
            {
                int total = MetaEconomy.RareWeight + MetaEconomy.EpicWeight + MetaEconomy.LegendaryWeight;
                int roll = rng.NextInt(total);
                if (roll < MetaEconomy.RareWeight) return Rarity.Rare;
                if (roll < MetaEconomy.RareWeight + MetaEconomy.EpicWeight) return Rarity.Epic;
                return Rarity.Legendary;
            }

            return RollSlotRarity(rng);
        }
    }
}

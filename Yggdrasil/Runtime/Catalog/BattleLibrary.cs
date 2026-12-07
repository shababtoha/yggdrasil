#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Yggdrasil.Rules;

namespace Yggdrasil.Catalog
{
    /// <summary>
    /// The Unity battle deck. Grain Farmer, King Agamemnon, Loki, and Legionary stay out,
    /// matching the client. A card whose ability the headless rules cannot build is omitted too.
    /// </summary>
    public static class BattleLibrary
    {
        public const string Id = "battle-catalog";

        public static readonly string[] KeptOutOfBattleDeck = { "GR05", "GR08", "NO17", "RO01" };

        static readonly Lazy<Loaded> Cache = new Lazy<Loaded>(Load);

        public static Loaded Current => Cache.Value;

        public sealed class Faction
        {
            public Faction(string id, string displayName, IReadOnlyList<CardRules> deck)
            {
                Id = id;
                DisplayName = displayName;
                Deck = deck;
            }

            public string Id { get; }
            public string DisplayName { get; }
            public IReadOnlyList<CardRules> Deck { get; }
        }

        public sealed class Omission
        {
            public Omission(string cardId, string name, string reason)
            {
                CardId = cardId;
                Name = name;
                Reason = reason;
            }

            public string CardId { get; }
            public string Name { get; }
            public string Reason { get; }
        }

        public sealed class Loaded
        {
            public Loaded(IReadOnlyList<Faction> factions, IReadOnlyList<Omission> omitted)
            {
                Factions = factions;
                Omitted = omitted;
            }

            public IReadOnlyList<Faction> Factions { get; }
            public IReadOnlyList<Omission> Omitted { get; }
        }

        public static List<CardRules> CopyDeck(Faction faction)
        {
            return faction.Deck.ToList();
        }

        static Loaded Load()
        {
            BattleCardCatalog catalog = CardAssetLoader.LoadCatalog();
            var factions = new List<Faction>();
            var omitted = new List<Omission>();
            var included = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (BattleCardCatalog.Faction faction in catalog.factions ?? Array.Empty<BattleCardCatalog.Faction>())
            {
                if (faction == null) continue;
                if (faction.cards != null && faction.cards.Any(card => card == null))
                    throw new InvalidOperationException(faction.id + " has a card reference whose asset did not resolve.");
                var deck = new List<CardRules>();
                foreach (CardDefinition card in faction.cards ?? Array.Empty<CardDefinition>())
                {
                    if (card == null || string.IsNullOrWhiteSpace(card.cardId)) continue;
                    if (IsKeptOut(card.cardId))
                    {
                        omitted.Add(new Omission(card.cardId, card.displayName ?? card.cardId, ExclusionReason(card.cardId)));
                        continue;
                    }
                    try
                    {
                        deck.Add(card.CreateRules());
                        included.Add(card.cardId);
                    }
                    catch (Exception ex)
                    {
                        omitted.Add(new Omission(card.cardId, card.displayName ?? card.cardId,
                            "The headless rules slice cannot build this card: " + ex.Message));
                    }
                }
                if (deck.Count > 0)
                    factions.Add(new Faction(faction.id ?? "", faction.displayName ?? "", deck));
            }

            foreach (string path in CardAssetLoader.CardAssetPaths())
            {
                (string Id, string Name)? identity = ReadIdentity(path);
                if (identity == null || included.Contains(identity.Value.Id) || omitted.Any(item => item.CardId.Equals(identity.Value.Id, StringComparison.OrdinalIgnoreCase)))
                    continue;
                omitted.Add(new Omission(identity.Value.Id, identity.Value.Name,
                    IsKeptOut(identity.Value.Id) ? ExclusionReason(identity.Value.Id) : "Authored on disk, but not part of the Unity battle catalog."));
            }

            if (factions.Count == 0)
                throw new InvalidOperationException("The battle catalog produced no playable cards.");
            return new Loaded(factions, omitted);
        }

        static bool IsKeptOut(string cardId)
        {
            return KeptOutOfBattleDeck.Any(id => id.Equals(cardId, StringComparison.OrdinalIgnoreCase));
        }

        static string ExclusionReason(string cardId)
        {
            switch (cardId.ToUpperInvariant())
            {
                case "GR05": return "Excluded from the battle deck, same as the Unity client (Grain Farmer).";
                case "GR08": return "Excluded from the battle deck, same as the Unity client (King Agamemnon).";
                case "NO17": return "Excluded from the battle deck, same as the Unity client (Loki).";
                case "RO01": return "Excluded from the battle deck, same as the Unity client (Legionary).";
                default: return "Excluded from the battle deck, same as the Unity client.";
            }
        }

        static (string Id, string Name)? ReadIdentity(string path)
        {
            string? id = null;
            string? name = null;
            foreach (string line in File.ReadLines(path))
            {
                if (id == null && line.StartsWith("  cardId:", StringComparison.Ordinal))
                    id = line.Substring("  cardId:".Length).Trim();
                else if (name == null && line.StartsWith("  displayName:", StringComparison.Ordinal))
                    name = line.Substring("  displayName:".Length).Trim().Trim('\'', '"');
                if (id != null && name != null) break;
            }
            if (id == null) return null;
            return (id, name ?? id);
        }
    }
}

#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    /// <summary>
    /// The God system's switches and numbers. A match keeps the copy in its <see cref="MythicSetup"/>,
    /// so replays and forks use the same values. Defaults are the balance team's tuned values.
    /// </summary>
    public sealed class MythicGodRules
    {
        /// <summary>An ability used from the Offense lane that picks enemies may pick them in either lane.</summary>
        public bool OffenseReach = true;
        /// <summary>Divine Favour: the loser of a round takes a random God from its pantheon into hand, at most this many a match. 0 turns it off.</summary>
        public int DivineFavourMax = 2;

        public int ZeusMinPower = 3, ZeusDamage = 1, ZeusBoostedBonus = 1;
        /// <summary>Zeus deals this much more again when the target's Boost is at least ZeusHighBoost.</summary>
        public int ZeusHighBoost = 2, ZeusHighBoostBonus = 1;
        public int PoseidonEveryRounds = 3, PoseidonDamage = 1;
        public int HadesBoost = 1;
        public int AthenaReduction = 1;
        public int ApolloHeal = 3;
        public int ArtemisBonus = 2;
        public int OdinHeroBoost = 3;
        public int ThorDamage = 1, ThorMaxHits = 3;
        public int TyrReduction = 1;
        public int FreyjaBoost = 2, FreyjaPerAlly = 2;
        public int HelDamage = 2;
        public int LokiMaxIllusions = 3;
        public int JupiterBoost = 1;
        public int MarsBonus = 1;
        /// <summary>Mars Ultor: when a Roman in his lane falls, Boost your strongest Roman there this much.</summary>
        public int MarsUltorBoost = 1;
        public int MinervaDamage = 1;
        public int NeptuneBoost = 1, NeptunePerRoman = 2;
        public int VestaHeal = 3;
        /// <summary>Janus's Beginnings: every JanusEveryRounds rounds, Boost the weakest non-God ally in his lane; each ally at most JanusPerAlly times.</summary>
        public int JanusEveryRounds = 3, JanusBoost = 1, JanusPerAlly = 1;

        public static MythicGodRules Default => new MythicGodRules();
    }

    // Patron Gods: each seat places two Gods of its faction, one in the Offense lane and one in the Defense lane.
    // A patron is not a unit: it has no Power and can't be targeted. Its passive works in its lane all match.
    // The faction's other Gods form the pantheon; Divine Favour brings them into hand. A God played from hand
    // is a normal unit, and its passive also works in the lane where it stands while it is not Silenced.
    public sealed partial class MythicMatch
    {
        public const string Zeus = "GR15", Poseidon = "GR16", Athena = "GR17", Hades = "GR18", Apollo = "GR19", Artemis = "GR20";
        public const string Odin = "NO15", Thor = "NO16", Loki = "NO17", Freyja = "NO18", Tyr = "NO19", Hel = "NO20", Baldr = "NO21";
        public const string Jupiter = "RO15", Neptune = "RO16", Mars = "RO17", Minerva = "RO18", Janus = "RO19", Vesta = "RO20";

        public MythicGodRules GodRules => Setup.GodRules ?? defaultRules;
        static readonly MythicGodRules defaultRules = MythicGodRules.Default;

        readonly HashSet<string> oncePerRound = new HashSet<string>();
        readonly Dictionary<string, int> passiveGains = new Dictionary<string, int>();

        /// <summary>Returns an error for a patron pick, or null: two different Gods of one faction, Offense first.</summary>
        public static string ValidatePatrons(IList<string> patrons)
        {
            if (patrons == null || patrons.Count != 2) return "Pick two patron Gods: one for the Offense lane and one for the Defense lane.";
            if (patrons[0] == patrons[1]) return "Pick two different patron Gods.";
            foreach (string id in patrons)
                if (!MythicCatalog.TryGet(id, out MythicCard god) || !god.IsGod) return id + " is not a God.";
            if (MythicCatalog.Get(patrons[0]).Faction != MythicCatalog.Get(patrons[1]).Faction) return "Both patron Gods must be of one faction.";
            return null;
        }

        /// <summary>Checks the Gods a deck holds for Divine Favour: Gods of the patrons' faction, each once, not a patron. Null is allowed.</summary>
        public static string ValidateDeckGods(IList<string> patrons, IList<string> deckGods)
        {
            if (deckGods == null) return null;
            string faction = patrons != null && patrons.Count > 0 && MythicCatalog.TryGet(patrons[0], out MythicCard patron) ? patron.Faction : null;
            var seen = new HashSet<string>();
            foreach (string id in deckGods)
            {
                if (!MythicCatalog.TryGet(id, out MythicCard god) || !god.IsGod) return id + " is not a God.";
                if (god.Faction != faction) return god.Name + " is not of the patrons' faction.";
                if (patrons.Contains(id)) return god.Name + " is already a patron.";
                if (!seen.Add(id)) return "A deck holds each God at most once.";
            }
            return null;
        }

        void SetUpPatrons(MythicSeat seat, MythicSeatSetup setup)
        {
            seat.Patrons[0] = setup.Gods[0];
            seat.Patrons[1] = setup.Gods[1];
            string faction = MythicCatalog.Get(setup.Gods[0]).Faction;
            if (setup.DeckGods == null)
                seat.Pantheon.AddRange(MythicCatalog.Gods(faction).Where(g => !setup.Gods.Contains(g.Id)));
            else
                seat.Pantheon.AddRange(setup.DeckGods.Select(MythicCatalog.Get));
        }

        /// <summary>Is this God's passive working for that seat in that lane: as its patron, or as an unsilenced unit standing there.</summary>
        public bool PassiveIn(int seat, int lane, string godId)
        {
            if (seat < 0 || seat > 1 || lane < 0 || lane >= Lanes) return false;
            if (Seats[seat].Patrons[lane] == godId) return true;
            return Units.Exists(u => u.OnBoard && u.Seat == seat && u.Lane == lane && u.CardId == godId && !u.IsSilenced);
        }

        /// <summary>The lane decides the mode for every card.</summary>
        public bool StanceAllowed(int seat, int lane, PlayStance stance) =>
            stance == LaneStance(lane) || AnyStanceForTest;

        bool OncePerRound(string key) => oncePerRound.Add(key + "@" + Round);

        bool UnderCap(string passive, MythicUnit unit, int cap)
        {
            passiveGains.TryGetValue(passive + "#" + unit.Id, out int n);
            return n < cap;
        }

        void CountGain(string passive, MythicUnit unit)
        {
            string key = passive + "#" + unit.Id;
            passiveGains.TryGetValue(key, out int n);
            passiveGains[key] = n + 1;
        }

        void PassiveFired(int seat, int lane, string godId, string text, int amount = 0, int targetUnitId = -1)
        {
            MythicCard god = MythicCatalog.Get(godId);
            Emit(new MythicEvent
            {
                Kind = MythicEventKind.PatronPassive, Seat = seat, Lane = lane, CardId = godId, Ability = god.PatronName, Amount = amount,
                TargetUnitId = targetUnitId, Status = Seats[seat].Patrons[lane] == godId ? "Patron" : "Unit",
                Text = god.Name + "'s " + god.PatronName + ": " + text
            });
        }

        // ------------------------------------------------------------ Divine Favour

        void DivineFavour(MythicSeat seat)
        {
            MythicGodRules rules = GodRules;
            if (!seat.Rally || rules.DivineFavourMax <= 0 || seat.FavoursReceived >= rules.DivineFavourMax || seat.Pantheon.Count == 0) return;
            MythicCard god = seat.Pantheon[random.Next(seat.Pantheon.Count)];
            seat.Pantheon.Remove(god);
            seat.FavoursReceived++;
            var card = new MythicHandCard(nextId++, god);
            seat.Hand.Add(card);
            Emit(new MythicEvent
            {
                Kind = MythicEventKind.DivineFavour, Seat = seat.Index, Amount = rules.DivineFavourMax - seat.FavoursReceived,
                CardId = god.Id, CardInstanceId = card.InstanceId, CardOwner = seat.Index,
                Text = god.Name + " answers " + seat.Name + "'s call (Divine Favour).",
                PublicText = "A God answers " + seat.Name + "'s call (Divine Favour).",
            });
        }

        // ------------------------------------------------------------ hooks

        /// <summary>After a played card enters the board, before its ability.</summary>
        void PatronsOnPlay(MythicUnit unit)
        {
            if (!unit.OnBoard) return;
            MythicGodRules rules = GodRules;
            int s = unit.Seat, lane = unit.Lane, foe = 1 - s;
            if (unit.IsHero && PassiveIn(s, lane, Odin))
            {
                PassiveFired(s, lane, Odin, unit.Name + " is Boosted " + rules.OdinHeroBoost + ".", rules.OdinHeroBoost, unit.Id);
                Boost(unit, null, rules.OdinHeroBoost, "Valhalla");
            }
            if (unit.IsRoman && !unit.Card.IsGod && PassiveIn(s, lane, Jupiter) && OncePerRound("jupiter" + s + lane))
            {
                PassiveFired(s, lane, Jupiter, unit.Name + " is Boosted " + rules.JupiterBoost + ".", rules.JupiterBoost, unit.Id);
                Boost(unit, null, rules.JupiterBoost, "Optimus Maximus");
            }
            if (PassiveIn(s, lane, Baldr) && OncePerRound("baldr" + s + lane))
            {
                PassiveFired(s, lane, Baldr, unit.Name + " gains Ward.", 0, unit.Id);
                GiveWard(unit, null, "Beloved");
            }
            if (PassiveIn(foe, lane, Minerva) && OncePerRound("minerva" + foe + lane))
            {
                PassiveFired(foe, lane, Minerva, unit.Name + " is Silenced and takes " + rules.MinervaDamage + " Arcane.", rules.MinervaDamage, unit.Id);
                SilenceUnit(unit, null, "Owl of Minerva");
                DealDamage(null, foe, unit, rules.MinervaDamage, DamageKind.Arcane, DamageFlags.None, "Owl of Minerva");
            }
        }

        /// <summary>Extra damage from the source's lane: Artemis against wounded enemies, Mars for Romans.</summary>
        int PatronDamageBonus(MythicUnit source, int sourceSeat, MythicUnit target)
        {
            if (source == null || sourceSeat < 0) return 0;
            MythicGodRules rules = GodRules;
            int bonus = 0;
            if (target.Wounded && PassiveIn(sourceSeat, source.Lane, Artemis))
            {
                PassiveFired(sourceSeat, source.Lane, Artemis, source.Name + " deals " + rules.ArtemisBonus + " more to the wounded " + target.Name + ".", rules.ArtemisBonus, target.Id);
                bonus += rules.ArtemisBonus;
            }
            if (source.IsRoman && PassiveIn(sourceSeat, source.Lane, Mars))
            {
                PassiveFired(sourceSeat, source.Lane, Mars, source.Name + " deals " + rules.MarsBonus + " more.", rules.MarsBonus, target.Id);
                bonus += rules.MarsBonus;
            }
            return bonus;
        }

        /// <summary>Reduction for the target's lane: Athena's first hit each round (not spent on a hit Ward will block), Tyr every hit.</summary>
        int PatronDamageReduction(MythicUnit target, int remaining, bool wardBlocks)
        {
            if (remaining <= 0) return 0;
            MythicGodRules rules = GodRules;
            int s = target.Seat, lane = target.Lane, reduction = 0;
            if (!wardBlocks && PassiveIn(s, lane, Athena) && OncePerRound("athena" + s + lane))
            {
                PassiveFired(s, lane, Athena, "the hit on " + target.Name + " is reduced by " + rules.AthenaReduction + ".", rules.AthenaReduction, target.Id);
                reduction += rules.AthenaReduction;
            }
            // Tyr applies to every hit, even one Ward would block, so a hit he cancels doesn't strip Ward.
            if (PassiveIn(s, lane, Tyr))
            {
                PassiveFired(s, lane, Tyr, "the hit on " + target.Name + " is reduced by " + rules.TyrReduction + ".", rules.TyrReduction, target.Id);
                reduction += rules.TyrReduction;
            }
            return reduction;
        }

        /// <summary>Hades: an enemy unit defeated in his lane by his side is Banished.</summary>
        bool PatronBanishes(MythicUnit unit, int killerSeat) =>
            killerSeat >= 0 && killerSeat != unit.Seat && !unit.IsToken && PassiveIn(killerSeat, unit.Lane, Hades);

        /// <summary>After a unit left the board and went to Fallen or Banished.</summary>
        void PatronsAfterDefeat(MythicUnit unit, int killerSeat, bool banished)
        {
            if (unit.IsToken) return;
            MythicGodRules rules = GodRules;
            int s = unit.Seat, lane = unit.Lane;
            if (banished && killerSeat >= 0 && killerSeat != s && PassiveIn(killerSeat, lane, Hades) && OncePerRound("hades" + killerSeat + lane))
            {
                MythicUnit ally = UnitsIn(killerSeat, lane).Where(u => u.OnBoard && !u.Card.IsGod).OrderBy(u => u.Power).ThenBy(u => u.Id).FirstOrDefault();
                if (ally != null)
                {
                    PassiveFired(killerSeat, lane, Hades, ally.Name + " is Boosted " + rules.HadesBoost + ".", rules.HadesBoost, ally.Id);
                    Boost(ally, null, rules.HadesBoost, "Realm of the Dead");
                }
            }
            if (unit.IsMortal)
                for (int fs = 0; fs < 2; fs++)
                {
                    if (!PassiveIn(fs, lane, Freyja)) continue;
                    MythicUnit ally = UnitsIn(fs, lane).Where(u => u.OnBoard && !u.Card.IsGod && UnderCap(Freyja, u, rules.FreyjaPerAlly))
                        .OrderByDescending(u => u.Power).ThenBy(u => u.Id).FirstOrDefault();
                    if (ally == null) continue;
                    PassiveFired(fs, lane, Freyja, ally.Name + " is Boosted " + rules.FreyjaBoost + ".", rules.FreyjaBoost, ally.Id);
                    if (Boost(ally, null, rules.FreyjaBoost, "Half the Slain") > 0) CountGain(Freyja, ally);
                }
            if (unit.IsRoman && rules.MarsUltorBoost > 0 && PassiveIn(s, lane, Mars))
            {
                MythicUnit roman = UnitsIn(s, lane).Where(u => u.OnBoard && u.IsRoman && !u.Card.IsGod).OrderByDescending(u => u.Power).ThenBy(u => u.Id).FirstOrDefault();
                if (roman != null)
                {
                    PassiveFired(s, lane, Mars, unit.Name + " fell; Mars Ultor Boosts " + roman.Name + " " + rules.MarsUltorBoost + ".", rules.MarsUltorBoost, roman.Id);
                    Boost(roman, null, rules.MarsUltorBoost, "Mars Ultor");
                }
            }
            MythicSeat seat = Seats[s];
            if (!banished && unit.IsHero && seat.Fallen.Contains(unit) && PassiveIn(s, lane, Odin) && OncePerRound("odin" + s + lane))
            {
                seat.Fallen.Remove(unit);
                var card = new MythicHandCard(nextId++, unit.Card);
                seat.Hand.Add(card);
                Emit(new MythicEvent
                {
                    Kind = MythicEventKind.PatronPassive, Seat = s, Lane = lane, CardId = Odin, Ability = "Valhalla", TargetUnitId = unit.Id,
                    CardInstanceIds = new List<int> { card.InstanceId }, CardIds = new List<string> { unit.CardId },
                    Status = seat.Patrons[lane] == Odin ? "Patron" : "Unit",
                    Text = "Odin's Valhalla: " + unit.Name + " is carried to Valhalla and returns to " + seat.Name + "'s hand."
                });
            }
        }

        void PatronsAtRoundStart()
        {
            MythicGodRules rules = GodRules;
            oncePerRound.RemoveWhere(k => !k.EndsWith("@" + Round, StringComparison.Ordinal));
            for (int s = 0; s < 2; s++)
                for (int lane = 0; lane < Lanes; lane++)
                {
                    if (PassiveIn(s, lane, Loki) && UnitsIn(s, lane).Count(u => u.CardId == MythicCatalog.IllusionTokenId) < rules.LokiMaxIllusions && LaneHasRoom(s, lane))
                    {
                        PassiveFired(s, lane, Loki, "an Illusion appears.");
                        Summon(MythicCatalog.IllusionTokenId, s, lane, null, "Trickery");
                    }
                    if (rules.PoseidonEveryRounds > 0 && Round % rules.PoseidonEveryRounds == 0 && PassiveIn(s, lane, Poseidon))
                    {
                        List<MythicUnit> enemies = UnitsIn(1 - s, lane).Where(u => u.OnBoard).ToList();
                        if (enemies.Count > 0)
                        {
                            PassiveFired(s, lane, Poseidon, "the earth shakes under every enemy here.", rules.PoseidonDamage);
                            foreach (MythicUnit v in enemies) DealDamage(null, s, v, rules.PoseidonDamage, DamageKind.Water, DamageFlags.None, "Earthshaker");
                        }
                    }
                    if (rules.JanusEveryRounds > 0 && Round % rules.JanusEveryRounds == 0 && PassiveIn(s, lane, Janus))
                    {
                        MythicUnit t = UnitsIn(s, lane).Where(u => u.OnBoard && !u.Card.IsGod && !u.IsPetrified && !u.IsUnchanging && UnderCap(Janus, u, rules.JanusPerAlly))
                            .OrderBy(u => u.Power).ThenBy(u => u.Id).FirstOrDefault();
                        if (t != null)
                        {
                            PassiveFired(s, lane, Janus, t.Name + " is Boosted " + rules.JanusBoost + ".", rules.JanusBoost, t.Id);
                            if (Boost(t, null, rules.JanusBoost, "Beginnings") > 0) CountGain(Janus, t);
                        }
                    }
                }
        }

        void PatronsAtRoundEnd()
        {
            MythicGodRules rules = GodRules;
            for (int s = 0; s < 2; s++)
                for (int lane = 0; lane < Lanes; lane++)
                {
                    int foe = 1 - s;
                    if (PassiveIn(s, lane, Zeus))
                    {
                        MythicUnit t = Highest(foe, lane);
                        if (t != null && t.Power >= rules.ZeusMinPower)
                        {
                            int amount = rules.ZeusDamage + (t.Boost > 0 ? rules.ZeusBoostedBonus : 0) + (t.Boost >= rules.ZeusHighBoost ? rules.ZeusHighBoostBonus : 0);
                            PassiveFired(s, lane, Zeus, "a bolt strikes " + t.Name + ".", amount, t.Id);
                            DealDamage(null, s, t, amount, DamageKind.Lightning, DamageFlags.None, "Thunder of Olympus");
                        }
                    }
                    if (PassiveIn(s, lane, Thor))
                        for (int hit = 0; hit < rules.ThorMaxHits; hit++)
                        {
                            MythicUnit t = Highest(foe, lane);
                            if (t == null) break;
                            PassiveFired(s, lane, Thor, hit == 0 ? "the hammer strikes " + t.Name + "." : "the hammer returns and strikes " + t.Name + ".", rules.ThorDamage, t.Id);
                            DealDamage(null, s, t, rules.ThorDamage, DamageKind.Lightning, DamageFlags.None, "Mjolnir");
                            if (t.OnBoard) break;
                        }
                    if (PassiveIn(s, lane, Hel))
                    {
                        List<MythicUnit> wounded = UnitsIn(foe, lane).Where(u => u.OnBoard && u.Wounded).ToList();
                        if (wounded.Count > 0)
                        {
                            PassiveFired(s, lane, Hel, "every wounded enemy here takes " + rules.HelDamage + " Arcane.", rules.HelDamage);
                            foreach (MythicUnit t in wounded) DealDamage(null, s, t, rules.HelDamage, DamageKind.Arcane, DamageFlags.None, "Hel's Grip");
                        }
                    }
                    if (PassiveIn(s, lane, Apollo))
                    {
                        MythicUnit t = UnitsIn(s, lane).Where(u => u.OnBoard && (u.Wounded || u.IsSilenced)).OrderByDescending(u => u.Damage).ThenBy(u => u.Id).FirstOrDefault();
                        if (t != null)
                        {
                            PassiveFired(s, lane, Apollo, t.Name + " is Cleansed and healed " + rules.ApolloHeal + ".", rules.ApolloHeal, t.Id);
                            Cleanse(t, null, "Healer");
                            Heal(t, null, rules.ApolloHeal, "Healer");
                        }
                    }
                    if (PassiveIn(s, lane, Vesta))
                    {
                        List<MythicUnit> wounded = UnitsIn(s, lane).Where(u => u.OnBoard && u.Wounded).ToList();
                        if (wounded.Count > 0)
                        {
                            PassiveFired(s, lane, Vesta, "every wounded ally here heals " + rules.VestaHeal + ".", rules.VestaHeal);
                            foreach (MythicUnit t in wounded) Heal(t, null, rules.VestaHeal, "Sacred Hearth");
                        }
                    }
                    if (PassiveIn(s, lane, Neptune))
                    {
                        MythicUnit t = UnitsIn(s, lane).Where(u => u.OnBoard && u.IsRoman && !u.Card.IsGod && UnderCap(Neptune, u, rules.NeptunePerRoman))
                            .OrderBy(u => u.Power).ThenBy(u => u.Id).FirstOrDefault();
                        if (t != null)
                        {
                            PassiveFired(s, lane, Neptune, t.Name + " is Boosted " + rules.NeptuneBoost + ".", rules.NeptuneBoost, t.Id);
                            if (Boost(t, null, rules.NeptuneBoost, "Fair Winds") > 0) CountGain(Neptune, t);
                        }
                    }
                }
        }

        MythicUnit Highest(int seat, int lane) =>
            UnitsIn(seat, lane).Where(u => u.OnBoard).OrderByDescending(u => u.Power).ThenBy(u => u.Id).FirstOrDefault();
    }
}

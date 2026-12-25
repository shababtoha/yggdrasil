#nullable disable
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    public static partial class MythicAbilities
    {
        static void Greek()
        {
            // Hoplite
            Add("GR01", HopliteO, HopliteD);
            // Peltast
            Add("GR02", PeltastO, PeltastD);
            // Cretan Archer
            Add("GR03", c => DamageOnce(c, 2, eitherLane: true), c => WardOne(c, "Give an ally here Ward."));
            // Asclepiad Healer
            Add("GR04", c => BoostOne(c, "Boost another mortal here 1.", u => u.IsMortal, 1, includeSelf: false), c => CleanseHeal(c, 3, null));
            // Demeter's Farmer
            Add("GR05", c => BoostOne(c, "Boost another Human here 2.", u => u.IsHuman, 2, includeSelf: false), FarmerD);
            // Temple Priest
            Add("GR06", PriestO, c => CleanseHeal(c, 0, null));
            // Aegean Sailor
            Add("GR07", SailorO, SailorD);
            // King Agamemnon
            Add("GR08", AgamemnonO, AgamemnonD);
            // Achilles
            Add("GR10", c => DamageOnce(c, 4), AchillesD);
            // Heracles
            Add("GR09", HeraclesO, HeraclesD);
            // Perseus
            Add("GR11", PerseusO, c => WardOne(c, "Give an ally here Ward."));
            // Theseus
            Add("GR12", TheseusO, TheseusD);
            // Odysseus
            Add("GR13", OdysseusO, OdysseusD);
            // Atalanta
            Add("GR14", c => DamageOnce(c, 2, eitherLane: true, flags: DamageFlags.IgnoreArmor), AtalantaD);
            // Zeus
            Add("GR15", c => Highest(c, true, t => c.Hit(t, 5, DamageKind.Lightning)), ZeusD);
            // Poseidon
            Add("GR16", PoseidonO, PoseidonD);
            // Hades
            Add("GR18", HadesO, HadesD);
            // Athena
            Add("GR17", AthenaO, AthenaD);
            // Apollo
            Add("GR19", ApolloO, ApolloD);
            // Artemis
            Add("GR20", ArtemisO, ArtemisD);
        }

        // ------------------------------------------------------------ shared Greek shapes

        static IEnumerable<ChoiceRequest> DamageOnce(AbilityContext c, int amount, bool eitherLane = false, DamageFlags flags = DamageFlags.None, DamageKind kind = DamageKind.Physical)
        {
            yield return c.AskDamage(eitherLane: eitherLane);
            foreach (MythicUnit t in c.Picked) c.Hit(t, amount, kind, flags);
        }

        static IEnumerable<ChoiceRequest> WardOne(AbilityContext c, string prompt, System.Func<MythicUnit, bool> filter = null, bool includeSelf = true)
        {
            yield return c.AskAlly(prompt, "Ward", filter, includeSelf: includeSelf);
            foreach (MythicUnit u in c.Picked) c.M.GiveWard(u, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> BoostOne(AbilityContext c, string prompt, System.Func<MythicUnit, bool> filter, int amount, bool includeSelf, int max = 1)
        {
            yield return c.AskAlly(prompt, "Boost", filter, max: max, includeSelf: includeSelf);
            foreach (MythicUnit u in c.Picked) c.M.Boost(u, c.Me, amount, c.Ability);
        }

        static IEnumerable<ChoiceRequest> CleanseHeal(AbilityContext c, int heal, System.Func<MythicUnit, bool> filter, int max = 1, bool anyLane = false)
        {
            string prompt = (max > 1 ? "Choose up to " + max + " allies" : "Choose an ally" + (anyLane ? "" : " here")) + " to Cleanse" + (heal > 0 ? " and heal " + heal : "") + ".";
            yield return c.AskAlly(prompt, "Cleanse", filter, max: max, pool: anyLane ? c.M.Units.Where(u => u.Seat == c.Seat) : null);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.Cleanse(u, c.Me, c.Ability);
                c.M.Heal(u, c.Me, heal, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> ArmorAnchor(AbilityContext c, string prompt, System.Func<MythicUnit, bool> filter, int max, int armor = 1)
        {
            yield return c.AskAlly(prompt, "Armor", filter, max: max);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.GiveArmor(u, c.Me, armor, c.Ability);
                c.M.GiveAnchor(u, c.Me, false, c.Ability);
            }
        }

        // ------------------------------------------------------------ Greek cards

        static IEnumerable<ChoiceRequest> HopliteO(AbilityContext c) => DamageOnce(c, 1);

        static IEnumerable<ChoiceRequest> HopliteD(AbilityContext c)
        {
            int armor = c.Rally ? 2 : 1;
            yield return c.AskAlly("Give an allied Human here Armor " + armor + ".", "Armor", u => u.IsHuman);
            if (c.Rally && c.Picked.Count > 0)
                c.M.Emit(new MythicEvent { Kind = MythicEventKind.Rally, Seat = c.Seat, SourceUnitId = c.Me.Id, CardId = c.Me.CardId, Ability = c.Ability, Text = "Rally: Shield Wall gives Armor 2." });
            foreach (MythicUnit u in c.Picked) c.M.GiveArmor(u, c.Me, armor, c.Ability);
        }

        static IEnumerable<ChoiceRequest> PeltastO(AbilityContext c)
        {
            yield return c.AskDamage(max: 2);
            foreach (MythicUnit t in c.Picked) c.Hit(t, 1);
        }

        static IEnumerable<ChoiceRequest> PeltastD(AbilityContext c)
        {
            yield return c.AskAlly("Move another allied Human here to your other lane (Boost 1).", "Move", u => u.IsHuman && c.CanMoveToOther(u), includeSelf: false);
            foreach (MythicUnit u in c.Picked)
                if (c.M.Move(u, 1 - u.Lane, c.Me, c.Ability)) c.M.Boost(u, c.Me, 1, c.Ability);
        }

        static IEnumerable<ChoiceRequest> FarmerD(AbilityContext c)
        {
            yield return c.AskAlly("Heal a Human here 2.", "Heal", u => u.IsHuman);
            foreach (MythicUnit u in c.Picked) c.M.Heal(u, c.Me, 2, c.Ability);
        }

        static IEnumerable<ChoiceRequest> PriestO(AbilityContext c)
        {
            yield return c.AskEnemy("Remove Ward and Armor from an enemy mortal here, then deal 1 to it.", "Strip", u => u.IsMortal);
            foreach (MythicUnit u in c.Picked) { c.M.StripProtection(u, c.Me, c.Ability); c.Hit(u, 1); }
        }

        static IEnumerable<ChoiceRequest> SailorO(AbilityContext c)
        {
            yield return c.AskAlly("Move another allied mortal here to your other lane (Boost 1).", "Move", u => u.IsMortal && c.CanMoveToOther(u), includeSelf: false);
            foreach (MythicUnit u in c.Picked)
                if (c.M.Move(u, 1 - u.Lane, c.Me, c.Ability)) c.M.Boost(u, c.Me, 1, c.Ability);
        }

        static IEnumerable<ChoiceRequest> SailorD(AbilityContext c)
        {
            yield return c.AskAlly("Two allies here get Water Resistance 2 and heal 1.", "WaterResistance", max: 2);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.GiveWaterResistance(u, c.Me, 2, c.Ability);
                c.M.Heal(u, c.Me, 1, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> AgamemnonO(AbilityContext c) =>
            BoostOne(c, "Boost two other Greek Humans here 1.", u => u.IsHuman && u.Card.Faction == MythicCatalog.Greek, 1, includeSelf: false, max: 2);

        static IEnumerable<ChoiceRequest> AgamemnonD(AbilityContext c)
        {
            yield return c.AskAlly("Give a Human here Ward and Anchor.", "Ward", u => u.IsHuman);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.GiveWard(u, c.Me, c.Ability);
                c.M.GiveAnchor(u, c.Me, false, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> AchillesD(AbilityContext c)
        {
            yield return c.AskAlly("Give another Hero here Ward and Boost 1.", "Ward", u => u.IsHero, includeSelf: false);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.GiveWard(u, c.Me, c.Ability);
                c.M.Boost(u, c.Me, 1, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> HeraclesO(AbilityContext c)
        {
            yield return c.AskDamage(prompt: "Heracles: choose an enemy (6 damage to a God or a unit with 6+ Power, else 4).");
            foreach (MythicUnit t in c.Picked) c.Hit(t, t.IsGod || t.Power >= 6 ? 6 : 4);
        }

        static IEnumerable<ChoiceRequest> HeraclesD(AbilityContext c)
        {
            foreach (MythicUnit u in c.AlliesHere) c.M.GiveArmor(u, c.Me, 1, c.Ability);
            yield break;
        }

        static IEnumerable<ChoiceRequest> PerseusO(AbilityContext c)
        {
            yield return c.AskEnemy("Petrify an enemy mortal here, then deal 2 to it.", "Petrify", u => u.IsMortal);
            foreach (MythicUnit t in c.Picked)
            {
                c.M.Petrify(t, c.Me, c.Ability);
                c.Hit(t, 2);
            }
        }

        static IEnumerable<ChoiceRequest> TheseusO(AbilityContext c)
        {
            return Highest(c, false, t =>
            {
                bool slayer = t.Power >= 6;
                DamageResult result = c.Hit(t, 3);
                if (slayer && result.Dealt > 0)
                {
                    c.M.MythMoment("Slayer of the Minotaur", c.Me, "Theseus gains 1 Power.");
                    c.M.Boost(c.Me, c.Me, 1, "Slayer of the Minotaur");
                }
            });
        }

        static IEnumerable<ChoiceRequest> TheseusD(AbilityContext c)
        {
            yield return c.AskAlly("Move an ally from your other lane here and heal it 3.", "Move", u => c.CanMoveHere(u), lane: c.OtherLane);
            foreach (MythicUnit u in c.Picked)
                if (c.M.Move(u, c.Lane, c.Me, c.Ability)) c.M.Heal(u, c.Me, 3, c.Ability);
        }

        static IEnumerable<ChoiceRequest> OdysseusO(AbilityContext c)
        {
            yield return c.AskEnemy("Trojan Horse: move an enemy here to its other lane, then deal 3 to it.", "Move");
            foreach (MythicUnit t in c.Picked)
            {
                c.M.Move(t, 1 - t.Lane, c.Me, c.Ability);
                c.Hit(t, 3);
            }
        }

        static IEnumerable<ChoiceRequest> OdysseusD(AbilityContext c)
        {
            bool canSwap = c.Allies(0).Any(u => u.OnBoard && !u.IsAnchored) && c.Allies(1).Any(u => u.OnBoard && !u.IsAnchored);
            if (canSwap) yield return c.AskAlly("\"Nobody\": choose an ally in the Offense lane to swap.", "Swap", u => !u.IsAnchored, lane: 0);
            else c.NoTarget(null, "pair of allies to swap");
            MythicUnit a = canSwap ? c.First : null;
            if (a != null)
            {
                yield return c.AskAlly("Choose an ally in the Defense lane to swap with " + a.Name + ".", "Swap", u => !u.IsAnchored, lane: 1);
                MythicUnit b = c.First;
                if (b != null)
                {
                    a.Lane = 1;
                    b.Lane = 0;
                    c.M.Emit(new MythicEvent { Kind = MythicEventKind.Moved, Seat = c.Seat, SourceUnitId = c.Me.Id, TargetUnitId = a.Id, CardId = a.CardId, Lane = 0, ToLane = 1, Ability = c.Ability, Text = a.Name + " swapped to the Defense lane." });
                    c.M.Emit(new MythicEvent { Kind = MythicEventKind.Moved, Seat = c.Seat, SourceUnitId = c.Me.Id, TargetUnitId = b.Id, CardId = b.CardId, Lane = 1, ToLane = 0, Ability = c.Ability, Text = b.Name + " swapped to the Offense lane." });
                }
            }
            if (c.Me.OnBoard) c.M.MakeUntargetable(c.Me, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> AtalantaD(AbilityContext c)
        {
            c.M.Move(c.Me, c.OtherLane, c.Me, c.Ability);
            c.M.GiveWard(c.Me, c.Me, c.Ability);
            yield break;
        }

        static IEnumerable<ChoiceRequest> ZeusD(AbilityContext c)
        {
            yield return c.AskAlly("Give two other allies here Ward.", "Ward", max: 2, includeSelf: false);
            foreach (MythicUnit u in c.Picked) c.M.GiveWard(u, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> PoseidonO(AbilityContext c)
        {
            string blocked = c.M.CannotDeal(c.Me);
            if (blocked != null) c.M.Emit(new MythicEvent { Kind = MythicEventKind.CannotDealDamage, Seat = c.Seat, SourceUnitId = c.Me.Id, Ability = c.Ability, Text = blocked });
            else foreach (MythicUnit t in c.EnemiesHere.ToList()) c.Hit(t, 1, DamageKind.Water);
            c.M.LaneEffects.RemoveAll(e => e.Kind == LaneEffectKind.Flood && e.Seat == c.Foe && e.Lane == c.Lane);
            c.M.AddLaneEffect(LaneEffectKind.Flood, c.Foe, c.Lane, c.Me, c.Round + 2,
                "Poseidon floods the enemy side of the " + MythicMatch.LaneName(c.Lane) + " for 2 rounds.", c.Round + 1, c.Round + 2);
            yield break;
        }

        static IEnumerable<ChoiceRequest> PoseidonD(AbilityContext c)
        {
            yield return c.AskAlly("Calm Seas: move up to two allies here to your other lane; each gains Ward.", "Move", u => c.CanMoveToOther(u), max: 2, min: 0);
            foreach (MythicUnit u in c.Picked)
                if (c.M.Move(u, 1 - u.Lane, c.Me, c.Ability)) c.M.GiveWard(u, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> HadesO(AbilityContext c)
        {
            yield return c.AskEnemy("Claim the Soul: Destroy an enemy mortal here and Banish it.", "Destroy", u => u.IsMortal);
            foreach (MythicUnit t in c.Picked) c.M.Destroy(c.Me, c.Seat, t, true, c.Ability);
        }

        static IEnumerable<ChoiceRequest> HadesD(AbilityContext c)
        {
            yield return c.AskFallen("Orpheus's Bargain: revive an allied mortal here at 4 Power.", u => u.IsMortal);
            foreach (MythicUnit f in c.Picked)
            {
                MythicUnit back = c.M.Revive(f, c.Lane, 4, c.Me, c.Ability);
                if (back != null)
                {
                    c.M.MythMoment("Orpheus Looks Back", back, back.Name + " gains Ward.");
                    c.M.GiveWard(back, c.Me, "Orpheus Looks Back");
                }
            }
        }

        static IEnumerable<ChoiceRequest> AthenaO(AbilityContext c)
        {
            yield return c.AskEnemy("Outmaneuver: move up to two enemies here to their other lane; deal 2 to each one moved.", "Move", u => c.CanMoveToOther(u), max: 2, min: 0);
            foreach (MythicUnit t in c.Picked) if (c.M.Move(t, 1 - t.Lane, c.Me, c.Ability)) c.Hit(t, 2);
        }

        static IEnumerable<ChoiceRequest> AthenaD(AbilityContext c) => ArmorAnchor(c, "Owl's Counsel: two allies here get Armor 1 and Anchor.", null, 2);

        static IEnumerable<ChoiceRequest> ApolloO(AbilityContext c)
        {
            string blocked = c.M.CannotDeal(c.Me);
            if (blocked != null)
            {
                c.M.Emit(new MythicEvent { Kind = MythicEventKind.CannotDealDamage, Seat = c.Seat, SourceUnitId = c.Me.Id, Ability = c.Ability, Text = blocked });
                yield break;
            }
            foreach (MythicUnit t in c.EnemiesHere.ToList()) c.Hit(t, 1);
            c.M.AddLaneEffect(LaneEffectKind.Plague, c.Foe, c.Lane, c.Me, c.Round + 1,
                "Plague Arrows will strike every enemy in the " + MythicMatch.LaneName(c.Lane) + " again next round.", c.Round + 1);
        }

        static IEnumerable<ChoiceRequest> ApolloD(AbilityContext c) => CleanseHeal(c, 3, null, max: 2, anyLane: true);

        static IEnumerable<ChoiceRequest> ArtemisO(AbilityContext c)
        {
            yield return c.AskDamage(eitherLane: true, prompt: "Hunt the Wounded: deal 3 to an enemy in either lane (Destroy a wounded mortal).");
            foreach (MythicUnit t in c.Picked)
            {
                if (t.IsMortal && t.Wounded) c.M.Destroy(c.Me, c.Seat, t, false, c.Ability);
                else c.Hit(t, 3);
            }
        }

        static IEnumerable<ChoiceRequest> ArtemisD(AbilityContext c)
        {
            for (int i = 0; i < 2; i++) c.M.Summon(MythicCatalog.HunterTokenId, c.Seat, c.Lane, c.Me, c.Ability);
            yield break;
        }
    }
}

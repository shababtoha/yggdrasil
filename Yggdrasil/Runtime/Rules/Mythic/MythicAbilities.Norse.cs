#nullable disable
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    public static partial class MythicAbilities
    {
        static void Norse()
        {
            Add("NO01", RaiderO, RaiderD);
            Add("NO02", ShieldbearerO, ShieldbearerD);
            Add("NO03", HunterO, HunterD);
            Add("NO04", c => BoostOne(c, "Saga of Deeds: Boost a Hero here 2.", u => u.IsHero, 2, includeSelf: true), SkaldD);
            Add("NO05", LongshipO, LongshipD);
            Add("NO06", RuneCarverO, c => WardOne(c, "Ward Rune: give an allied mortal here Ward.", u => u.IsMortal));
            Add("NO07", BerserkerO, BerserkerD);
            Add("NO08", JarlO, JarlD);
            Add("NO09", SigurdO, SigurdD);
            Add("NO10", SigmundO, SigmundD);
            Add("NO11", BrynhildrO, BrynhildrD);
            Add("NO12", HervorO, HervorD);
            Add("NO13", EgilO, c => CleanseHeal(c, 3, null));
            Add("NO14", VolundO, VolundD);
            Add("NO15", c => DamageOnce(c, 4, eitherLane: true, flags: DamageFlags.Unblockable), OdinD);
            Add("NO16", ThorO, ThorD);
            Add("NO19", TyrO, TyrD);
            Add("NO18", FreyjaO, FreyjaD);
            Add("NO20", HelO, HelD);
            Add("NO17", LokiO, c => WardOne(c, "Shapeshift: give an ally here Ward."));
            Add("NO21", BaldrO, BaldrD);
        }

        static bool IsNorse(MythicUnit u) => u.Card.Faction == MythicCatalog.Norse;

        static IEnumerable<ChoiceRequest> RaiderO(AbilityContext c)
        {
            yield return c.AskDamage();
            foreach (MythicUnit t in c.Picked)
                if (c.Hit(t, 1).Defeated)
                {
                    c.M.Emit(new MythicEvent { Kind = MythicEventKind.AbilityUsed, Seat = c.Seat, SourceUnitId = c.Me.Id, Ability = "Raid", Text = "Raid: " + c.Me.Name + " plunders." });
                    c.M.Boost(c.Me, c.Me, 2, "Raid");
                }
        }

        static IEnumerable<ChoiceRequest> RaiderD(AbilityContext c)
        {
            yield return c.AskAlly("Carry Off the Plunder: move a wounded ally here to your other lane and heal it 2.", "Move", u => u.Wounded && c.CanMoveToOther(u));
            foreach (MythicUnit u in c.Picked)
                if (c.M.Move(u, 1 - u.Lane, c.Me, c.Ability)) c.M.Heal(u, c.Me, 2, c.Ability);
        }

        static IEnumerable<ChoiceRequest> ShieldbearerO(AbilityContext c)
        {
            if (c.EnemiesHere.Any(u => u.IsHero || u.IsGod)) c.M.Boost(c.Me, c.Me, 2, c.Ability);
            else c.M.Emit(new MythicEvent { Kind = MythicEventKind.NoTarget, Seat = c.Seat, SourceUnitId = c.Me.Id, Ability = c.Ability, Text = "No enemy Hero or God stands opposite " + c.Me.Name + "." });
            yield break;
        }

        static IEnumerable<ChoiceRequest> ShieldbearerD(AbilityContext c)
        {
            yield return c.AskAlly("Shield Wall: give another ally here Ward and Anchor.", "Ward", includeSelf: false);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.GiveWard(u, c.Me, c.Ability);
                c.M.GiveAnchor(u, c.Me, false, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> HunterO(AbilityContext c)
        {
            yield return c.AskDamage(eitherLane: true, prompt: "Finish the Quarry: deal 1 to an enemy in either lane (3 if wounded).");
            foreach (MythicUnit t in c.Picked) c.Hit(t, t.Wounded ? 3 : 1);
        }

        static IEnumerable<ChoiceRequest> HunterD(AbilityContext c)
        {
            yield return c.AskEnemy("Snare: Anchor an enemy here and deal 1 to it.", "Anchor");
            foreach (MythicUnit t in c.Picked)
            {
                c.M.GiveAnchor(t, c.Me, true, c.Ability);
                c.Hit(t, 1);
            }
        }

        static IEnumerable<ChoiceRequest> SkaldD(AbilityContext c)
        {
            yield return c.AskAlly("Kenning of Courage: Cleanse a Hero here and give it Ward.", "Ward", u => u.IsHero);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.Cleanse(u, c.Me, c.Ability);
                c.M.GiveWard(u, c.Me, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> LongshipO(AbilityContext c)
        {
            yield return c.AskAlly("Come Ashore: move an ally from your other lane here (Boost 1, then it deals 1).", "Move", u => c.CanMoveHere(u), lane: c.OtherLane);
            MythicUnit ally = c.First;
            if (ally == null || !c.M.Move(ally, c.Lane, c.Me, c.Ability)) yield break;
            c.M.Boost(ally, c.Me, 1, c.Ability);
            yield return c.AskDamage(source: ally);
            foreach (MythicUnit t in c.Picked) c.Hit(t, 1, source: ally);
        }

        static IEnumerable<ChoiceRequest> LongshipD(AbilityContext c)
        {
            LaneEffect flood = c.M.Effect(LaneEffectKind.Flood, c.Seat, c.Lane);
            if (flood != null)
            {
                c.M.LaneEffects.Remove(flood);
                c.M.Emit(new MythicEvent { Kind = MythicEventKind.LaneEffectRemoved, Seat = c.Seat, SourceUnitId = c.Me.Id, Lane = c.Lane, Status = "Flood", Ability = c.Ability, Text = "The Flood in the " + MythicMatch.LaneName(c.Lane) + " recedes." });
            }
            yield return c.AskAlly("Ride the Storm: two allies here get Water Resistance 1.", "WaterResistance", max: 2);
            foreach (MythicUnit u in c.Picked) c.M.GiveWaterResistance(u, c.Me, 1, c.Ability);
        }

        static IEnumerable<ChoiceRequest> RuneCarverO(AbilityContext c)
        {
            yield return c.AskEnemy("Break the Rune: remove Ward and Armor from an enemy here, then deal 1 Arcane.", "Strip");
            foreach (MythicUnit t in c.Picked)
            {
                c.M.StripProtection(t, c.Me, c.Ability);
                c.Hit(t, 1, DamageKind.Arcane);
            }
        }

        static IEnumerable<ChoiceRequest> BerserkerO(AbilityContext c)
        {
            c.M.PayPower(c.Me, 1, c.Ability);
            if (!c.Me.OnBoard) yield break;
            yield return c.AskDamage(prompt: "Berserkergang: deal 3 to an enemy here.");
            foreach (MythicUnit t in c.Picked) c.Hit(t, 3);
        }

        static IEnumerable<ChoiceRequest> BerserkerD(AbilityContext c)
        {
            c.M.PayPower(c.Me, 1, c.Ability);
            if (!c.Me.OnBoard) yield break;
            c.M.GiveWard(c.Me, c.Me, c.Ability);
            yield return c.AskAlly("Bite the Shield: Boost another mortal here 1.", "Boost", u => u.IsMortal, includeSelf: false);
            foreach (MythicUnit u in c.Picked) c.M.Boost(u, c.Me, 1, c.Ability);
        }

        static IEnumerable<ChoiceRequest> JarlO(AbilityContext c)
        {
            int count = c.Rally ? 3 : 2;
            if (c.Rally) c.M.Emit(new MythicEvent { Kind = MythicEventKind.Rally, Seat = c.Seat, SourceUnitId = c.Me.Id, CardId = c.Me.CardId, Ability = c.Ability, Text = "Rally: Call the Warband rouses three Humans." });
            yield return c.AskAlly("Call the Warband: Boost up to " + count + " other Norse Humans here 1; each deals 1.", "Boost", u => u.IsHuman && IsNorse(u), max: count, includeSelf: false);
            List<MythicUnit> band = c.Picked;
            foreach (MythicUnit u in band) c.M.Boost(u, c.Me, 1, c.Ability);
            foreach (MythicUnit u in band)
            {
                if (!u.OnBoard) continue;
                yield return c.AskDamage(source: u);
                foreach (MythicUnit t in c.Picked) c.Hit(t, 1, source: u);
            }
        }

        static IEnumerable<ChoiceRequest> JarlD(AbilityContext c)
        {
            yield return c.AskAlly("Hall Feast: heal two Norse Humans here 2.", "Heal", u => u.IsHuman && IsNorse(u), max: 2);
            foreach (MythicUnit u in c.Picked) c.M.Heal(u, c.Me, 2, c.Ability);
        }

        static IEnumerable<ChoiceRequest> SigurdO(AbilityContext c)
        {
            yield return c.AskDamage(prompt: "Fafnir's Bane: deal 3 ignoring Armor (5 to a unit with 6+ Power).");
            foreach (MythicUnit t in c.Picked) c.Hit(t, t.Power >= 6 ? 5 : 3, DamageKind.Physical, DamageFlags.IgnoreArmor);
        }

        static IEnumerable<ChoiceRequest> SigurdD(AbilityContext c)
        {
            c.M.GiveWard(c.Me, c.Me, c.Ability);
            c.M.GiveArmor(c.Me, c.Me, 1, c.Ability);
            c.RevealOpponentHand(2);
            yield break;
        }

        static IEnumerable<ChoiceRequest> SigmundO(AbilityContext c)
        {
            yield return c.AskDamage(prompt: "Gram: deal 3 to an enemy here.");
            foreach (MythicUnit t in c.Picked) c.Hit(t, 3);
        }

        static IEnumerable<ChoiceRequest> SigmundD(AbilityContext c)
        {
            yield return c.AskAlly("Volsung Legacy: another Hero here gets Boost 1 and Armor 1.", "Boost", u => u.IsHero, includeSelf: false);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.Boost(u, c.Me, 1, c.Ability);
                c.M.GiveArmor(u, c.Me, 1, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> BrynhildrO(AbilityContext c)
        {
            yield return c.AskDamage();
            foreach (MythicUnit t in c.Picked) c.Hit(t, 3);
            yield return c.AskAlly("Boost another Hero here 1.", "Boost", u => u.IsHero, includeSelf: false);
            foreach (MythicUnit u in c.Picked) c.M.Boost(u, c.Me, 1, c.Ability);
        }

        static IEnumerable<ChoiceRequest> BrynhildrD(AbilityContext c)
        {
            c.M.AddLaneEffect(LaneEffectKind.ChooserOfTheSlain, c.Seat, c.Lane, c.Me, c.Round + 1,
                "Brynhildr watches the " + MythicMatch.LaneName(c.Lane) + ": the next allied Hero to fall there returns at 2 Power.");
            yield break;
        }

        static IEnumerable<ChoiceRequest> HervorO(AbilityContext c)
        {
            c.M.PayPower(c.Me, 2, c.Ability);
            if (!c.Me.OnBoard) yield break;
            yield return c.AskDamage(prompt: "Tyrfing: deal 4 ignoring Armor. If the target survives, Hervor takes 2.");
            foreach (MythicUnit t in c.Picked)
            {
                c.Hit(t, 4, DamageKind.Physical, DamageFlags.IgnoreArmor);
                if (t.OnBoard && c.Me.OnBoard)
                {
                    c.M.Emit(new MythicEvent { Kind = MythicEventKind.AbilityUsed, Seat = c.Seat, SourceUnitId = c.Me.Id, Ability = "Curse", Text = "Tyrfing's curse: " + t.Name + " survived." });
                    c.M.DealDamage(null, c.Seat, c.Me, 2, DamageKind.Physical, DamageFlags.IgnoreArmor, "Tyrfing's Curse");
                }
            }
        }

        static IEnumerable<ChoiceRequest> HervorD(AbilityContext c)
        {
            yield return c.AskFallen("Waking of Angantyr: revive an allied Norse Hero here at 2 Power.", u => u.IsHero && IsNorse(u));
            foreach (MythicUnit f in c.Picked) c.M.Revive(f, c.Lane, 2, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> EgilO(AbilityContext c)
        {
            yield return c.AskEnemy("Nithing Pole: Silence an enemy mortal here, then deal 1 Arcane.", "Silence", u => u.IsMortal);
            foreach (MythicUnit t in c.Picked)
            {
                c.M.SilenceUnit(t, c.Me, c.Ability);
                c.Hit(t, 1, DamageKind.Arcane);
            }
        }

        static IEnumerable<ChoiceRequest> VolundO(AbilityContext c)
        {
            yield return c.AskAlly("Masterwork Blade: Boost another ally here 2; it deals 1.", "Boost", includeSelf: false);
            MythicUnit ally = c.First;
            if (ally == null) yield break;
            c.M.Boost(ally, c.Me, 2, c.Ability);
            yield return c.AskDamage(source: ally);
            foreach (MythicUnit t in c.Picked) c.Hit(t, 1, source: ally);
        }

        static IEnumerable<ChoiceRequest> VolundD(AbilityContext c)
        {
            yield return c.AskAlly("Masterwork Mail: an ally here gets Armor 2.", "Armor");
            foreach (MythicUnit u in c.Picked) c.M.GiveArmor(u, c.Me, 2, c.Ability);
        }

        static IEnumerable<ChoiceRequest> OdinD(AbilityContext c)
        {
            MythicSeat seat = c.M.Seats[c.Seat];
            c.M.DrawCard(seat);
            c.M.DrawCard(seat);
            // Gods never go into the draw pile: they come only through Divine Favour.
            if (seat.Hand.Any(h => !h.Card.IsGod))
            {
                yield return c.AskHandCard("Hugin and Munin: return a Human or Hero to the bottom of your deck.", "Return", h => !h.Card.IsGod);
                foreach (int id in c.Answer)
                {
                    MythicHandCard card = seat.Hand.Find(h => h.InstanceId == id);
                    if (card == null || card.Card.IsGod) continue;
                    seat.Hand.Remove(card);
                    seat.Deck.Add(card);
                    c.M.Emit(new MythicEvent { Kind = MythicEventKind.CardReturnedToDeck, Seat = c.Seat, CardId = card.CardId, CardInstanceId = card.InstanceId, VisibleTo = c.Seat, Text = card.Card.Name + " went to the bottom of your deck." });
                    c.M.Emit(new MythicEvent { Kind = MythicEventKind.CardReturnedToDeck, Seat = c.Seat, VisibleTo = c.Foe, Text = seat.Name + " returned a card to the bottom of their deck." });
                }
            }
            c.RevealOpponentHand(-1);
        }

        static IEnumerable<ChoiceRequest> ThorO(AbilityContext c)
        {
            yield return c.AskDamage(prompt: "Mjolnir: deal 4 Lightning to an enemy here.");
            MythicUnit first = c.First;
            if (first == null) yield break;
            c.Hit(first, 4, DamageKind.Lightning);
            yield return c.AskDamage(filter: u => u != first, prompt: "The hammer returns: deal 2 Lightning to a different enemy here.");
            foreach (MythicUnit t in c.Picked) c.Hit(t, 2, DamageKind.Lightning);
        }

        static IEnumerable<ChoiceRequest> ThorD(AbilityContext c)
        {
            c.M.GiveWard(c.Me, c.Me, c.Ability);
            yield return c.AskAlly("Defender of Midgard: two allies here get Armor 1.", "Armor", max: 2);
            foreach (MythicUnit u in c.Picked) c.M.GiveArmor(u, c.Me, 1, c.Ability);
        }

        static IEnumerable<ChoiceRequest> TyrO(AbilityContext c)
        {
            c.M.PayPower(c.Me, 2, c.Ability);
            yield return c.AskEnemy("Binding of Fenrir: Silence and Anchor an enemy here; it can't deal damage through next round.", "Bind");
            foreach (MythicUnit t in c.Picked) c.M.Bind(t, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> TyrD(AbilityContext c)
        {
            yield return c.AskAlly("Oath of Tyr: two allies here get Ward and Anchor.", "Ward", max: 2);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.GiveWard(u, c.Me, c.Ability);
                c.M.GiveAnchor(u, c.Me, false, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> FreyjaO(AbilityContext c)
        {
            if (!c.M.Units.Any(u => u.OnBoard && u.Seat == c.Seat && u.Lane == c.OtherLane && u.IsHero && c.CanMoveHere(u)))
            {
                // No Hero can come: Freyja strikes herself.
                yield return c.AskDamage(prompt: "Falcon Cloak: no Hero can come, so Freyja deals 3 to an enemy in either lane.");
                foreach (MythicUnit t in c.Picked) c.Hit(t, 3);
                yield break;
            }
            yield return c.AskAlly("Falcon Cloak: move a Hero from your other lane here (Boost 1, then it deals 2).", "Move", u => u.IsHero && c.CanMoveHere(u), lane: c.OtherLane);
            MythicUnit hero = c.First;
            if (hero == null || !c.M.Move(hero, c.Lane, c.Me, c.Ability)) yield break;
            c.M.Boost(hero, c.Me, 1, c.Ability);
            yield return c.AskDamage(source: hero);
            foreach (MythicUnit t in c.Picked) c.Hit(t, 2, source: hero);
        }

        static IEnumerable<ChoiceRequest> FreyjaD(AbilityContext c)
        {
            yield return c.AskFallen("Half the Slain: revive an allied Norse mortal here at 4 Power.", u => u.IsMortal && IsNorse(u));
            foreach (MythicUnit f in c.Picked) c.M.Revive(f, c.Lane, 4, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> HelO(AbilityContext c)
        {
            yield return c.AskEnemy("Claim the Unworthy: Destroy an enemy mortal with 3 or less Power here and Banish it.", "Destroy", u => u.IsMortal && u.Power <= 3);
            foreach (MythicUnit t in c.Picked) c.M.Destroy(c.Me, c.Seat, t, true, c.Ability);
        }

        static IEnumerable<ChoiceRequest> HelD(AbilityContext c)
        {
            yield return c.AskFallen("Halls of Eljudnir: revive two allied Humans here at 2 Power.", u => u.IsHuman, max: 2);
            foreach (MythicUnit f in c.Picked) c.M.Revive(f, c.Lane, 2, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> LokiO(AbilityContext c)
        {
            yield return c.AskDamage(prompt: "Mistletoe: Destroy an enemy here that can't be damaged; otherwise deal 3.");
            foreach (MythicUnit t in c.Picked)
            {
                if (t.CannotBeDamaged)
                {
                    bool baldr = t.CardId == "NO21";
                    if (c.M.Destroy(c.Me, c.Seat, t, false, c.Ability) && baldr && c.Me.OnBoard)
                    {
                        c.M.MythMoment("The Mistletoe", c.Me, "Loki gains 1 Power.");
                        c.M.Boost(c.Me, c.Me, 1, "The Mistletoe");
                    }
                }
                else c.Hit(t, 3);
            }
        }

        static IEnumerable<ChoiceRequest> BaldrO(AbilityContext c)
        {
            c.M.AddLaneEffect(LaneEffectKind.Oath, c.Seat, c.Lane, c.Me, c.Round,
                "Oath of All Things: this round, enemy damage aimed at allies in the " + MythicMatch.LaneName(c.Lane) + " must target Baldr.");
            yield break;
        }

        static IEnumerable<ChoiceRequest> BaldrD(AbilityContext c)
        {
            foreach (MythicUnit u in c.AlliesHere.ToList()) c.M.Heal(u, c.Me, 3, c.Ability);
            yield return c.AskAlly("Light of Asgard: give Ward to two other allies here.", "Ward", max: 2, includeSelf: false);
            foreach (MythicUnit u in c.Picked) c.M.GiveWard(u, c.Me, c.Ability);
        }
    }
}

#nullable disable
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    public static partial class MythicAbilities
    {
        static void Roman()
        {
            Add("RO01", c => StrikeWith(c, c.Me, 1), c => ArmorAnchor(c, "Testudo: a Roman here gets Armor 1 and Anchor.", u => u.IsRoman, 1));
            Add("RO02", VelitesO, c => WardOne(c, "Screen: give a Roman Human here Ward.", u => u.IsRoman && u.IsHuman));
            Add("RO03", c => StrikeWith(c, c.Me, 2, eitherLane: true), c => ArmorAnchor(c, "Entrench: a Roman here gets Armor 1 and Anchor.", u => u.IsRoman, 1));
            Add("RO04", CapsariusO, c => CleanseHeal(c, 3, u => u.IsRoman));
            Add("RO05", c => Command(c, DamageKind.Physical), c => BoostOne(c, "Raise the Eagle: Boost two other Romans here 1.", u => u.IsRoman, 1, includeSelf: false, max: 2));
            Add("RO06", c => BoostOne(c, "Favorable Omen: Boost another Roman here 1.", u => u.IsRoman, 1, includeSelf: false), AugurD);
            Add("RO07", c => Command(c, DamageKind.Arcane), VestalD);
            Add("RO08", NumaO, NumaD);
            Add("RO09", AeneasO, AeneasD);
            Add("RO10", c => StrikeWith(c, c.Me, 2), c => ArmorAnchor(c, "Walls of Rome: two Romans here get Armor 1 and Anchor.", u => u.IsRoman, 2));
            Add("RO11", RemusO, RemusD);
            Add("RO12", HoratiusO, HoratiusD);
            Add("RO13", MuciusO, MuciusD);
            Add("RO14", CamillaO, CamillaD);
            Add("RO15", JupiterO, JupiterD);
            Add("RO17", MarsO, MarsD);
            Add("RO18", MinervaO, MinervaD);
            Add("RO16", NeptuneO, MoveRomansOutThenWardOne);
            Add("RO19", JanusO, MoveRomansOutThenWardOne);
            Add("RO20", c => Command(c, DamageKind.Physical, 2), VestaD);
        }

        static IEnumerable<ChoiceRequest> MayMoveSelf(AbilityContext c)
        {
            if (!c.Me.OnBoard || !c.CanMoveToOther(c.Me)) yield break;
            yield return c.AskYesNo("Move " + c.Me.Name + " to your other lane?", "Move");
            if (c.Yes) c.M.Move(c.Me, c.OtherLane, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> VelitesO(AbilityContext c)
        {
            foreach (ChoiceRequest r in StrikeWith(c, c.Me, 1)) yield return r;
            foreach (ChoiceRequest r in MayMoveSelf(c)) yield return r;
        }

        static IEnumerable<ChoiceRequest> CapsariusO(AbilityContext c)
        {
            yield return c.AskAlly("Back to the Line: a wounded Roman here makes its Strike 1.", "Command", u => u.IsRoman && u.Wounded);
            MythicUnit striker = c.First;
            if (striker == null) yield break;
            foreach (ChoiceRequest r in StrikeAtLane(c, striker, DamageKind.Physical, c.Lane)) yield return r;
        }

        static IEnumerable<ChoiceRequest> AugurD(AbilityContext c)
        {
            MythicSeat seat = c.M.Seats[c.Seat];
            List<MythicHandCard> top = seat.Deck.Take(3).ToList();
            if (top.Count == 0)
            {
                c.M.Emit(new MythicEvent { Kind = MythicEventKind.NoTarget, Seat = c.Seat, SourceUnitId = c.Me.Id, Ability = c.Ability, Text = "Your deck is empty." });
                yield break;
            }
            var order = new List<MythicHandCard>();
            var left = new List<MythicHandCard>(top);
            while (left.Count > 1)
            {
                yield return c.AskDeckCard(order.Count == 0 ? "Read the Birds: choose the card to put on top." : "Choose the next card.", left, "Reorder");
                MythicHandCard pick = left.Find(h => c.Answer.Length > 0 && h.InstanceId == c.Answer[0]) ?? left[0];
                order.Add(pick);
                left.Remove(pick);
            }
            order.AddRange(left);
            seat.Deck.RemoveRange(0, top.Count);
            seat.Deck.InsertRange(0, order);
            c.M.Emit(new MythicEvent { Kind = MythicEventKind.DeckReordered, Seat = c.Seat, VisibleTo = c.Seat, CardIds = order.Select(h => h.CardId).ToList(), CardInstanceIds = order.Select(h => h.InstanceId).ToList(), Text = "Top of your deck: " + string.Join(", ", order.Select(h => h.Card.Name)) + "." });
            c.M.Emit(new MythicEvent { Kind = MythicEventKind.DeckReordered, Seat = c.Seat, VisibleTo = c.Foe, Amount = order.Count, Text = seat.Name + " reordered the top of their deck." });
        }

        static IEnumerable<ChoiceRequest> VestalD(AbilityContext c)
        {
            yield return c.AskAlly("Vestal's Pardon: Cleanse a Roman mortal here and give it Ward.", "Ward", u => u.IsRoman && u.IsMortal);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.Cleanse(u, c.Me, c.Ability);
                c.M.GiveWard(u, c.Me, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> NumaO(AbilityContext c)
        {
            yield return c.AskAlly("The Ancile: give a Roman here Ward and Boost 1.", "Ward", u => u.IsRoman);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.GiveWard(u, c.Me, c.Ability);
                c.M.Boost(u, c.Me, 1, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> NumaD(AbilityContext c)
        {
            c.M.AddLaneEffect(LaneEffectKind.Peace, -1, c.Lane, c.Me, c.Round,
                "Pax Numae: no unit in Lane " + MythicMatch.LaneName(c.Lane) + " can deal damage for the rest of this round.");
            yield break;
        }

        static IEnumerable<ChoiceRequest> AeneasO(AbilityContext c)
        {
            yield return c.AskAlly("Carry Anchises: move a Roman from your other lane here and Boost it 1.", "Move", u => u.IsRoman && c.CanMoveHere(u), lane: c.OtherLane);
            foreach (MythicUnit u in c.Picked)
                if (c.M.Move(u, c.Lane, c.Me, c.Ability)) c.M.Boost(u, c.Me, 1, c.Ability);
        }

        static IEnumerable<ChoiceRequest> AeneasD(AbilityContext c)
        {
            c.M.GiveArmor(c.Me, c.Me, 2, c.Ability);
            yield return c.AskAlly("Shield of Vulcan: give another Roman here Ward.", "Ward", u => u.IsRoman, includeSelf: false);
            foreach (MythicUnit u in c.Picked) c.M.GiveWard(u, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> RemusO(AbilityContext c)
        {
            foreach (ChoiceRequest r in StrikeWith(c, c.Me, 2)) yield return r;
            foreach (ChoiceRequest r in MayMoveSelf(c)) yield return r;
        }

        static IEnumerable<ChoiceRequest> RemusD(AbilityContext c)
        {
            MythicUnit romulus = c.AlliesHere.FirstOrDefault(u => u.CardId == "RO10");
            if (romulus != null) c.M.Boost(romulus, c.Me, 1, c.Ability);
            c.M.Boost(c.Me, c.Me, 1, c.Ability);
            yield break;
        }

        static IEnumerable<ChoiceRequest> HoratiusO(AbilityContext c)
        {
            foreach (ChoiceRequest r in StrikeWith(c, c.Me, 1)) yield return r;
            c.M.GiveAnchor(c.Me, c.Me, false, c.Ability);
        }

        static IEnumerable<ChoiceRequest> HoratiusD(AbilityContext c)
        {
            c.M.AddLaneEffect(LaneEffectKind.Bridge, c.Seat, c.Lane, c.Me, c.Round + 1,
                "Hold the Bridge: through next round, enemy damage aimed at allies in Lane " + MythicMatch.LaneName(c.Lane) + " must target Horatius.");
            yield break;
        }

        static IEnumerable<ChoiceRequest> MuciusO(AbilityContext c)
        {
            c.M.PayPower(c.Me, 1, c.Ability);
            if (!c.Me.OnBoard) yield break;
            foreach (ChoiceRequest r in StrikeWith(c, c.Me, 2, DamageKind.Arcane)) yield return r;
        }

        static IEnumerable<ChoiceRequest> MuciusD(AbilityContext c)
        {
            yield return c.AskEnemy("Porsena's Dread: Silence an enemy mortal here.", "Silence", u => u.IsMortal);
            foreach (MythicUnit t in c.Picked) c.M.SilenceUnit(t, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> CamillaO(AbilityContext c)
        {
            foreach (ChoiceRequest r in StrikeWith(c, c.Me, 1, flags: DamageFlags.IgnoreArmor)) yield return r;
            foreach (ChoiceRequest r in MayMoveSelf(c)) yield return r;
        }

        static IEnumerable<ChoiceRequest> CamillaD(AbilityContext c)
        {
            c.M.GiveWard(c.Me, c.Me, c.Ability);
            yield return c.AskAlly("Swift as the Wind: you may move a Roman here to your other lane.", "Move", u => u.IsRoman && c.CanMoveToOther(u), min: 0);
            foreach (MythicUnit u in c.Picked) c.M.Move(u, 1 - u.Lane, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> JupiterO(AbilityContext c)
        {
            foreach (ChoiceRequest r in StrikeWith(c, c.Me, 3, DamageKind.Lightning, eitherLane: true)) yield return r;
            if (!c.Me.OnBoard) yield break;
            List<MythicUnit> others = c.RomansHere(false);
            if (others.Count > 3)
            {
                yield return c.AskAlly("Optimus Maximus: Boost three other Romans here 1.", "Boost", u => u.IsRoman, max: 3, includeSelf: false);
                others = c.Picked;
            }
            foreach (MythicUnit u in others) c.M.Boost(u, c.Me, 1, c.Ability);
        }

        static IEnumerable<ChoiceRequest> JupiterD(AbilityContext c) => WardMany(c, "Jupiter's Eagle: give two Romans here Ward.", u => u.IsRoman, 2);

        static IEnumerable<ChoiceRequest> WardMany(AbilityContext c, string prompt, System.Func<MythicUnit, bool> filter, int max)
        {
            yield return c.AskAlly(prompt, "Ward", filter, max: max);
            foreach (MythicUnit u in c.Picked) c.M.GiveWard(u, c.Me, c.Ability);
        }

        static IEnumerable<ChoiceRequest> MarsO(AbilityContext c) =>
            BoostOne(c, "Call to War: Boost three other Romans here 1.", u => u.IsRoman, 1, includeSelf: false, max: 3);

        static IEnumerable<ChoiceRequest> MarsD(AbilityContext c)
        {
            yield return c.AskAlly("Gradivus: two Romans here get Armor 1; each makes its Strike 1.", "Armor", u => u.IsRoman, max: 2);
            List<MythicUnit> chosen = c.Picked;
            foreach (MythicUnit u in chosen) c.M.GiveArmor(u, c.Me, 1, c.Ability);
            foreach (MythicUnit u in chosen)
                foreach (ChoiceRequest r in StrikeAtLane(c, u, DamageKind.Physical, c.Lane)) yield return r;
        }

        static IEnumerable<ChoiceRequest> MinervaO(AbilityContext c)
        {
            c.RevealOpponentHand(-1);
            yield return c.AskEnemy("Owl of Minerva: Silence an enemy here, then deal 1 Arcane.", "Silence");
            foreach (MythicUnit t in c.Picked)
            {
                c.M.SilenceUnit(t, c.Me, c.Ability);
                c.Hit(t, 1, DamageKind.Arcane);
            }
        }

        static IEnumerable<ChoiceRequest> MinervaD(AbilityContext c)
        {
            yield return c.AskAlly("Craftwork: Cleanse two Romans here; each gets Armor 1.", "Cleanse", u => u.IsRoman, max: 2);
            foreach (MythicUnit u in c.Picked)
            {
                c.M.Cleanse(u, c.Me, c.Ability);
                c.M.GiveArmor(u, c.Me, 1, c.Ability);
            }
        }

        static IEnumerable<ChoiceRequest> NeptuneO(AbilityContext c)
        {
            yield return c.AskDamage(max: 3, min: 1, prompt: "Storm: Strike 1 Water at up to three different enemies here.");
            foreach (MythicUnit t in c.Picked) c.StrikeAt(t, 1, DamageKind.Water);
        }

        static IEnumerable<ChoiceRequest> JanusO(AbilityContext c)
        {
            yield return c.AskAlly("Gates of War Open: move a Roman from your other lane here; it makes its Strike 1.", "Move", u => u.IsRoman && c.CanMoveHere(u), lane: c.OtherLane);
            MythicUnit roman = c.First;
            if (roman == null || !c.M.Move(roman, c.Lane, c.Me, c.Ability)) yield break;
            foreach (ChoiceRequest r in StrikeAtLane(c, roman, DamageKind.Physical, c.Lane)) yield return r;
        }

        static IEnumerable<ChoiceRequest> VestaD(AbilityContext c)
        {
            yield return c.AskAlly("Keep the Hearth: heal three Romans here 2.", "Heal", u => u.IsRoman, max: 3);
            List<MythicUnit> chosen = c.Picked;
            foreach (MythicUnit u in chosen) c.M.Heal(u, c.Me, 2, c.Ability);
            if (chosen.Count == 0) yield break;
            yield return c.AskAlly("Give one of them Ward.", "Ward", pool: chosen);
            foreach (MythicUnit u in c.Picked) c.M.GiveWard(u, c.Me, c.Ability);
        }
    }
}

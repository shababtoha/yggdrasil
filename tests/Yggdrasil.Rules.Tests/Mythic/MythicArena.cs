using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    /// <summary>
    /// A controlled board: an empty field in round 1 with seat 0 to act. Units placed here skip
    /// their abilities; cards played through <see cref="Play"/> resolve with the real rules.
    /// </summary>
    internal sealed class Arena
    {
        public readonly MythicMatch M;
        public MythicUnit Last;
        public MythicResult LastResult;

        public Arena(int seed = 7)
        {
            M = new MythicMatch(MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, seed, firstSeat: 0));
            M.ClearBoardForTest();
            M.ClearPatronsForTest(); // patron tests place their own
            M.Setup.GodRules.OffenseReach = false; // ability tests read "here" literally; MythicPatronTests cover reach
            M.AnyStanceForTest = true; // ability tests pick the mode; MythicLaneModeTests check the real rule
        }

        public MythicUnit Ally(string id, int lane = 0, PlayStance? stance = null) => M.PlaceForTest(id, 0, lane, stance);
        public MythicUnit Enemy(string id, int lane = 0, PlayStance? stance = null) => M.PlaceForTest(id, 1, lane, stance);

        /// <summary>Plays a card for a seat. Leaves any pending choice for the test to answer.</summary>
        public MythicUnit Play(string id, int lane, PlayStance stance, int seat = 0)
        {
            MythicHandCard card = M.GiveCardForTest(seat, id);
            M.PrepareTurnForTest(seat);
            LastResult = M.Play(seat, card.InstanceId, lane, stance);
            Assert.That(LastResult.Ok, Is.True, LastResult.Error);
            int unitId = LastResult.Events.First(e => e.Kind == MythicEventKind.CardPlayed).SourceUnitId;
            Last = M.Units.Concat(M.Seats[seat].Fallen).Concat(M.Seats[seat].Banished).FirstOrDefault(u => u.Id == unitId);
            return Last;
        }

        public MythicUnit O(string id, int lane = 0, int seat = 0) => Play(id, lane, PlayStance.Offense, seat);
        public MythicUnit D(string id, int lane = 0, int seat = 0) => Play(id, lane, PlayStance.Defense, seat);

        public ChoiceRequest Pending => M.Pending;

        public MythicResult Pick(params MythicUnit[] units)
        {
            Assert.That(M.Pending, Is.Not.Null, "Expected a pending choice.");
            LastResult = M.Choose(M.Pending.Seat, units.Select(u => u.Id).ToArray());
            Assert.That(LastResult.Ok, Is.True, LastResult.Error);
            return LastResult;
        }

        public MythicResult PickIds(params int[] ids)
        {
            Assert.That(M.Pending, Is.Not.Null, "Expected a pending choice.");
            LastResult = M.Choose(M.Pending.Seat, ids);
            Assert.That(LastResult.Ok, Is.True, LastResult.Error);
            return LastResult;
        }

        public void Yes() => PickIds(1);
        public void No() => PickIds(0);

        public List<int> Options => M.Pending == null ? new List<int>() : M.Pending.Options;
        public bool Offers(MythicUnit unit) => Options.Contains(unit.Id);

        public bool Has(MythicEventKind kind) => LastResult != null && LastResult.Events.Any(e => e.Kind == kind);
        public IEnumerable<MythicEvent> All(MythicEventKind kind) => M.Events.Where(e => e.Kind == kind);

        public void NextRound() => M.EndRoundForTest();
    }
}

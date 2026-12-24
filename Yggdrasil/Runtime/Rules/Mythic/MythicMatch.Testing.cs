#nullable disable

namespace Yggdrasil.Rules.Mythic
{
    // Test-only setup hooks (internal; visible to Yggdrasil.Rules.Tests). They bypass the rules
    // to arrange a board, then the real rules resolve whatever is played on it.
    public sealed partial class MythicMatch
    {
        /// <summary>Lets ability tests play either mode in either lane. Real matches always use the lane's own mode.</summary>
        internal bool AnyStanceForTest;

        internal MythicUnit PlaceForTest(string cardId, int seat, int lane, PlayStance? stance = null)
        {
            MythicUnit unit = CreateUnit(MythicCatalog.Get(cardId), seat, lane);
            unit.Stance = stance;
            unit.LastDeedArmed = stance == PlayStance.Offense && (cardId == "NO04" || cardId == "NO07");
            return unit;
        }

        internal MythicHandCard GiveCardForTest(int seat, string cardId)
        {
            var card = new MythicHandCard(nextId++, MythicCatalog.Get(cardId));
            Seats[seat].Hand.Add(card);
            return card;
        }

        internal void PrepareTurnForTest(int seat, int energy = 20)
        {
            Seats[seat].Energy = energy;
            Seats[seat].PlaysThisRound = 0;
            Seats[seat].Passed = false;
            ActiveSeat = seat;
        }

        internal void SetRallyForTest(int seat, bool rally) => Seats[seat].Rally = rally;

        internal void ClearBoardForTest()
        {
            Units.Clear();
            LaneEffects.Clear();
            for (int s = 0; s < 2; s++) { Seats[s].Fallen.Clear(); Seats[s].Banished.Clear(); }
        }

        /// <summary>Takes both seats' patrons and pantheons away, so a test sees only the cards it places.</summary>
        internal void ClearPatronsForTest()
        {
            for (int s = 0; s < 2; s++) { Seats[s].Patrons[0] = Seats[s].Patrons[1] = null; Seats[s].Pantheon.Clear(); }
        }

        internal void SetPatronForTest(int seat, int lane, string godId) => Seats[seat].Patrons[lane] = godId;

        internal void EndRoundForTest()
        {
            for (int s = 0; s < 2; s++) Seats[s].Passed = true;
            EndRound();
        }
    }
}

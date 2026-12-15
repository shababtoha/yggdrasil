#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    internal static class RomanSetChecks
    {
        internal static void Validate(IEnumerable<CardDefinition> cards)
        {
            foreach (CardDefinition card in cards)
            {
                if (card.offense.effect != CardEffectKind.RomanKit) continue;
                CardRules rules = card.CreateRules();
                foreach (int lane in new[] { 0, 1 })
                {
                    foreach (PlayMode mode in new[] { PlayMode.Offense, PlayMode.Support })
                    {
                        BoardState empty = Fresh(rules);
                        Deploy(empty, rules, lane, mode);
                        Finish(empty);
                        Check(empty.Phase == BattlePhase.Complete && empty.Units.Count == 1 &&
                            empty.Energy == 5 - rules.Cost, card.cardId + " completes an empty-lane deployment");
                    }
                    CheckCard(rules, lane);
                }
                Debug.Log("GODWOVEN: " + card.cardId + " " + card.displayName + " passed both-lane and card-specific rules checks.");
            }
        }

        internal static void ValidatePractice(CardPracticeSession session)
        {
            var mixed = Array.ConvertAll(session.cards, card => card.CreateRules());
            var norse = Array.ConvertAll(session.opponentCards, card => card.CreateRules());
            var roman = mixed.Where(card => card.Faction == "ROMAN").ToArray();
            Check(roman.Length == 20 && norse.Length == 20 && mixed.Length == 23, "Complete Roman and Norse practice pools");
            const int seeds = 48;
            int resolvedPlays = 0;
            foreach (bool romanPlayer in new[] { true, false })
            {
                CardRules[] humanPool = romanPlayer ? mixed : norse;
                CardRules[] opponentPool = romanPlayer ? norse : mixed;
                var coverage = new HashSet<string>();
                for (int seed = 0; seed < seeds; seed++)
                {
                    var random = new System.Random(seed);
                    var policy = new RandomOpponentPolicy(seed);
                    var board = new BoardState(humanPool, 2, 10, true, true, opponentPool)
                    {
                        PracticeRoundLimit = 20,
                        HandLimit = 23,
                        CountMortalsForHandLimit = false
                    };
                    while (board.Hand.Count > 0 && !board.PracticeEnded)
                    {
                        if (board.BothSidesHaveActed && board.CanAdvanceRound)
                        {
                            board.AdvanceRound();
                            for (int step = 0; board.Phase == BattlePhase.DeathChoiceTargets && step < 64; step++)
                                NorsePracticeFlowChecks.ResolveStep(board, random);
                        }
                        if (board.PracticeEnded) break;
                        var lanes = Enumerable.Range(0, 2)
                            .Where(lane => board.Units.Count(unit => unit.IsPlayer && unit.Lane == lane) < 10).ToArray();
                        if (lanes.Length == 0) break;
                        var affordable = board.Hand.FindAll(card => card.Cost <= board.Energy);
                        if (affordable.Count == 0)
                        {
                            Check(board.AdvanceRound(), "Practice can refresh after both resolutions");
                            for (int step = 0; board.Phase == BattlePhase.DeathChoiceTargets && step < 64; step++)
                                NorsePracticeFlowChecks.ResolveStep(board, random);
                            continue;
                        }

                        var selected = affordable[random.Next(affordable.Count)];
                        var mode = random.Next(2) == 0 ? PlayMode.Offense : PlayMode.Support;
                        Check(board.SelectCard(selected.CardId) && board.SelectMode(mode) &&
                            board.DeployInserted(lanes[random.Next(lanes.Length)], 0, out _), "Human practice entry");
                        if (romanPlayer && selected.Faction == "ROMAN") coverage.Add(selected.CardId + "/" + mode);
                        resolvedPlays++;
                        for (int step = 0; !board.OpponentResponsePending && step < 64; step++)
                            NorsePracticeFlowChecks.ResolveStep(board, random);
                        Check(board.OpponentResponsePending && board.BeginOpponentTurn(), "Human resolves before the opponent reply");

                        var reply = policy.ChoosePlay(board);
                        if (reply == null) board.PassOpponentTurn();
                        else
                        {
                            Check(board.SelectCard(reply.CardId) && board.SelectMode(reply.Mode) &&
                                board.DeployInserted(reply.Lane, 0, out _), "Opponent practice entry");
                            if (!romanPlayer && reply.CardId.StartsWith("RO")) coverage.Add(reply.CardId + "/" + reply.Mode);
                            resolvedPlays++;
                            for (int step = 0; !board.ActingPlayer && step < 64; step++)
                                NorsePracticeFlowChecks.ResolveStep(board, random);
                        }

                        Check(board.ActingPlayer && !board.OpponentResponsePending, "Opponent reply settles");
                        foreach (UnitState unit in board.Units)
                            Check(unit.Power > 0 && unit.Power <= unit.MaximumPower &&
                                board.At(unit.IsPlayer, unit.Lane, unit.Slot) == unit, "Live Power and unique slots");
                    }
                    board.Reset();
                    Check(board.Units.Count == 0 && board.Hand.Count == humanPool.Length &&
                        board.OpponentHand.Count == opponentPool.Length, "Complete mixed practice reset");
                }
                Check(coverage.Count == 40, "Every Roman card and mode reached in this seat");
            }

            Directory.CreateDirectory("QA");
            string result = "PASS: All 40 Roman card/mode combinations in both seats across " + (2 * seeds) +
                " seeded practice sessions and " + resolvedPlays + " deployments.";
            File.WriteAllText("QA/roman-practice-flow.txt", result + Environment.NewLine);
            Debug.Log("GODWOVEN: " + result);
        }

        private static void CheckCard(CardRules rules, int lane)
        {
            switch (rules.Id)
            {
                case "RO03": CheckScorpioCrew(rules, lane); break;
                case "RO04": CheckFieldMedic(rules, lane); break;
                case "RO05": CheckStandardBearer(rules, lane); break;
                case "RO06": CheckAugur(rules, lane); break;
                case "RO07": CheckVestalAttendant(rules, lane); break;
                case "RO08": CheckKingNumaPompilius(rules, lane); break;
                case "RO09": CheckAeneas(rules, lane); break;
                case "RO10": CheckRomulus(rules, lane); break;
                case "RO11": CheckRemus(rules, lane); break;
                case "RO12": CheckHoratiusCocles(rules, lane); break;
                case "RO13": CheckGaiusMuciusScaevola(rules, lane); break;
                case "RO14": CheckCamilla(rules, lane); break;
                case "RO15": CheckJupiter(rules, lane); break;
                case "RO16": CheckNeptune(rules, lane); break;
                case "RO17": CheckMars(rules, lane); break;
                case "RO18": CheckMinerva(rules, lane); break;
                case "RO19": CheckJanus(rules, lane); break;
                case "RO20": CheckVesta(rules, lane); break;
                default: throw new InvalidOperationException("Missing verification for " + rules.Id);
            }
        }

        private static void CheckScorpioCrew(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState legionary = Add(board, "RO01", lane);
            UnitState velites = Add(board, "RO02", lane);
            UnitState target = Add(board, "NO02", lane, ally: false);
            UnitState crew = Deploy(board, rules, lane, PlayMode.Offense);
            Check(crew.Power == 3 && Hit(board, target) == 3, "Both formation partners add one Boost and one damage");

            board = Fresh(rules);
            Add(board, "RO01", lane);
            Add(board, "RO02", 1 - lane);
            target = Add(board, "NO02", lane, ally: false);
            crew = Deploy(board, rules, lane, PlayMode.Offense);
            Check(crew.Power == 2 && Hit(board, target) == 2, "A split formation earns no Boost");

            board = Fresh(rules);
            legionary = Add(board, "RO01", lane);
            velites = Add(board, "RO02", lane);
            crew = Deploy(board, rules, lane, PlayMode.Support);
            Check(board.CanTarget(velites) && !board.CanTarget(crew), "Battery protects another Roman Human");
            Choose(board, legionary);
            Check(legionary.Armor == 1 && legionary.Anchor && legionary.Ward, "Legionary gets the Ward upgrade");
        }

        private static void CheckFieldMedic(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState legionary = Add(board, "RO01", lane);
            legionary.MaximumPower += 2;
            UnitState enemy = Add(board, "NO02", lane, ally: false, power: 3);
            Deploy(board, rules, lane, PlayMode.Offense);
            Choose(board, legionary);
            Next(board);
            Check(Hit(board, enemy) == 3 && board.Defeats[0].SourceId == legionary.Id,
                "Wounded striker uses its own Boost and receives defeat attribution");

            board = Fresh(rules);
            Add(board, "RO08", lane);
            legionary = Add(board, "RO01", lane);
            legionary.Power -= 2;
            legionary.Silence(2);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, legionary);
            Check(legionary.Power == 7 && legionary.MaximumPower == 7 && !legionary.IsSilenced,
                "Two actual healing with Numa cleanses and earns Boost");
        }

        private static void CheckStandardBearer(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState legionary = Add(board, "RO01", lane);
            Add(board, "RO02", lane);
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            Deploy(board, rules, lane, PlayMode.Offense);
            Choose(board, legionary);
            Next(board);
            Check(legionary.MaximumPower == 7 && Hit(board, enemy) == 2, "Velites qualify Legionary for Boost before the ordered strike");

            board = Fresh(rules);
            legionary = Add(board, "RO01", lane);
            Add(board, "RO02", 1 - lane);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, legionary);
            Check(legionary.Ward && legionary.MaximumPower == 6, "Ward is independent of a local Velites bond");
        }

        private static void CheckAugur(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState numa = Add(board, "RO08", lane);
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            UnitState god = Add(board, "NO15", lane, ally: false, tag: "God");
            Deploy(board, rules, lane, PlayMode.Offense);
            Check(!board.CanTarget(god) && Hit(board, enemy) == 2, "Numa boosts the local mortal-only Arcane strike");

            board = Fresh(rules);
            numa = Add(board, "RO08", lane);
            board.PlayerDeck.Add(rules);
            board.PlayerDeck.Add(rules);
            Deploy(board, rules, lane, PlayMode.Support);
            Check(board.Phase == BattlePhase.ForecastChoice && board.ForecastOptions.Count == 2, "Forecast starts before Ward");
            Check(board.ChooseForecast(0, false) && board.ChooseForecast(0, true) &&
                board.Phase == BattlePhase.SupportTarget && board.PlayerDeck.Count == 2, "Forecast resumes the Ward stage without drawing");
            Choose(board, numa);
            Check(numa.Ward, "Forecast continuation can Ward Numa");

            board = Fresh(rules);
            numa = Add(board, "RO08", lane);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, numa);
            Check(numa.Ward, "An empty deck still offers the Ward");
        }

        private static void CheckVestalAttendant(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState numa = Add(board, "RO08", lane);
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            Deploy(board, rules, lane, PlayMode.Offense);
            Choose(board, numa);
            Next(board);
            Check(numa.MaximumPower == 7 && Hit(board, enemy) == 2, "Hearth partner earns Boost before striking");

            board = Fresh(rules);
            Add(board, "RO20", lane, tag: "God");
            UnitState ally = Add(board, "RO01", lane);
            ally.Power -= 2;
            ally.Silence(2);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, ally);
            Check(ally.Power == 6 && ally.MaximumPower == 7 && !ally.IsSilenced, "Cleanse and Vesta unlock the Boost after one healing");
        }

        private static void CheckKingNumaPompilius(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState augur = Add(board, "RO06", lane);
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            Deploy(board, rules, lane, PlayMode.Offense);
            Choose(board, augur);
            Next(board);
            Check(augur.MaximumPower == 7 && Hit(board, enemy) == 2, "Numa orders the boosted Augur");

            board = Fresh(rules);
            Add(board, "RO07", lane);
            UnitState ally = Add(board, "RO01", lane);
            ally.Power--;
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, ally);
            Check(ally.Power == 6 && ally.Ward, "Vestal protects a unit that actually recovered");

            board = Fresh(rules);
            Add(board, "RO07", lane);
            ally = Add(board, "RO01", lane);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, ally);
            Check(!ally.Ward, "Healthy target earns no Ward");
        }

        private static void CheckAeneas(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState romulus = Add(board, "RO10", lane, tag: "Hero");
            Deploy(board, rules, lane, PlayMode.Offense);
            Choose(board, romulus);
            Check(romulus.Lane == 1 - lane && romulus.MaximumPower == 7, "Relocated founder gains Boost");

            board = Fresh(rules);
            UnitState first = Add(board, "RO01", lane);
            UnitState second = Add(board, "RO02", lane);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, first);
            Check(first.Ward && !board.CanTarget(second), "Without Vesta the Ward is limited to one Roman Human");

            board = Fresh(rules);
            first = Add(board, "RO01", lane);
            second = Add(board, "RO02", lane);
            Add(board, "RO20", lane, tag: "God");
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, first);
            Choose(board, second);
            Check(first.Ward && second.Ward, "Vesta qualifies the second distinct Ward");
        }

        private static void CheckRomulus(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            Add(board, "RO11", lane, tag: "Hero");
            Add(board, "RO17", lane, tag: "God");
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            UnitState romulus = Deploy(board, rules, lane, PlayMode.Offense);
            Check(romulus.Power == rules.Power + 1 && Hit(board, enemy) == 3, "Two qualifying partners still grant one Boost");

            board = Fresh(rules);
            UnitState remus = Add(board, "RO11", lane, tag: "Hero");
            romulus = Deploy(board, rules, lane, PlayMode.Support);
            Check(romulus.Power == rules.Power + 1 && remus.MaximumPower == 7 && !board.CanTarget(romulus),
                "The twins share the arrival Boost and self Ward is excluded");
            Choose(board, remus);
            Check(remus.Ward, "A different allied mortal can take the Ward");
        }

        private static void CheckRemus(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState romulus = Add(board, "RO10", lane, tag: "Hero");
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            Deploy(board, rules, lane, PlayMode.Offense);
            Check(Hit(board, enemy) == 3, "Romulus qualifies Remus for extra damage");

            board = Fresh(rules);
            romulus = Add(board, "RO10", lane, tag: "Hero");
            UnitState legionary = Add(board, "RO01", 1 - lane);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, romulus);
            Next(board);
            Choose(board, legionary);
            Check(romulus.MaximumPower == 7 && legionary.Lane == lane && legionary.MaximumPower == 6,
                "Boost and pull are independent stages");
        }

        private static void CheckHoratiusCocles(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            Add(board, "RO13", lane, tag: "Hero");
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            UnitState horatius = Deploy(board, rules, lane, PlayMode.Offense);
            Check(horatius.Armor == 1 && Hit(board, enemy) == 2 && horatius.Anchor,
                "Printed Armor, bond damage and independent Anchor resolve");

            board = Fresh(rules);
            horatius = Deploy(board, rules, lane, PlayMode.Offense);
            Check(horatius.Anchor, "Anchor resolves in an empty opposing lane");

            board = Fresh(rules);
            UnitState mucius = Add(board, "RO13", lane, tag: "Hero");
            mucius.Power--;
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, mucius);
            Check(mucius.Armor == 1 && mucius.Anchor && mucius.Ward, "Wounded Mucius gets the Ward upgrade");
        }

        private static void CheckGaiusMuciusScaevola(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            Add(board, "RO12", lane, tag: "Hero");
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            UnitState mucius = Deploy(board, rules, lane, PlayMode.Offense);
            mucius.Ward = true;
            Choose(board, mucius);
            Next(board);
            Check(mucius.Ward && mucius.Power == rules.Power && mucius.MaximumPower == rules.Power + 1 && Hit(board, enemy) == 3,
                "Voluntary payment bypasses Ward and bond adds one Boost");

            board = Fresh(rules);
            enemy = Add(board, "NO02", lane, ally: false);
            mucius = Deploy(board, rules, lane, PlayMode.Offense);
            Finish(board);
            Check(enemy.Power == 6 && mucius.Power == rules.Power, "Skipping payment skips the strike");

            board = Fresh(rules);
            UnitState ally = Add(board, "RO01", lane);
            ally.Silence(2);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, ally);
            Check(ally.Ward && !ally.IsSilenced, "Defense cleanses and Wards the same ally");
        }

        private static void CheckCamilla(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            Add(board, "RO02", lane);
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            enemy.Armor = 2;
            UnitState god = Add(board, "NO15", lane, ally: false, tag: "God");
            UnitState camilla = Deploy(board, rules, lane, PlayMode.Offense);
            Check(!board.CanTarget(god) && Hit(board, enemy) == 2 &&
                board.ChooseSelfMove(true, out bool moved) && moved && camilla.Lane == 1 - lane,
                "Mortal-only hit pierces Armor and actual damage unlocks retreat");

            board = Fresh(rules);
            UnitState velites = Add(board, "RO02", lane);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, velites);
            Check(velites.Lane == 1 - lane && velites.MaximumPower == 7, "Velites receives Boost after moving");
        }

        private static void CheckJupiter(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            Add(board, "GR09", lane, tag: "Hero");
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            UnitState jupiter = Deploy(board, rules, lane, PlayMode.Offense);
            Check(jupiter.LightningResistance == 1 && jupiter.Power == rules.Power + 1 && Hit(board, enemy) == 3,
                "Heracles grants the divine bond and boosts Lightning damage");

            board = Fresh(rules);
            Add(board, "GR09", 1 - lane, tag: "Hero");
            enemy = Add(board, "NO02", lane, ally: false);
            Deploy(board, rules, lane, PlayMode.Offense);
            Check(Hit(board, enemy) == 2, "Off-lane Heracles leaves the round-one baseline");

            board = Fresh(rules);
            UnitState heracles = Add(board, "GR09", lane, tag: "Hero");
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, heracles);
            Check(heracles.Ward && heracles.MaximumPower == 7, "Jupiter protects and boosts Greek Heracles");
        }

        private static void CheckNeptune(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            Add(board, "GR07", lane);
            Add(board, "RO19", lane, tag: "God");
            UnitState first = Add(board, "NO01", lane, ally: false);
            UnitState second = Add(board, "NO02", lane, ally: false);
            UnitState neptune = Deploy(board, rules, lane, PlayMode.Offense);
            Check(neptune.WaterImmune && neptune.MaximumPower == rules.Power + 1 && Hit(board, first) == 2,
                "Both naval partners yield one Boost before the first Water hit");
            neptune.MaximumPower++;
            Check(!board.CanTarget(first) && Hit(board, second) == 2, "Second distinct hit uses the original snapshot");

            board = Fresh(rules);
            UnitState sailor = Add(board, "GR07", lane);
            board.CreateFlood(lane, false, 300);
            board.CreateFlood(1 - lane, false, 301);
            Deploy(board, rules, lane, PlayMode.Support);
            Check(board.Floods.Count == 1 && board.Floods[0].Lane == 1 - lane, "Only the threatened friendly row is cleared");
            Choose(board, sailor);
            Check(sailor.Lane == 1 - lane && sailor.MaximumPower == 7, "Aegean Sailor gains Boost after evacuation");

            board = Fresh(rules);
            board.CreateFlood(lane, true, 300);
            Deploy(board, rules, lane, PlayMode.Support);
            Check(board.Floods.Count == 1, "An opposing-row Flood stays in play");
        }

        private static void CheckMars(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            Add(board, "RO10", lane, tag: "Hero");
            Add(board, "RO11", lane, tag: "Hero");
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            UnitState mars = Deploy(board, rules, lane, PlayMode.Offense);
            Check(mars.MaximumPower == rules.Power + 1 && Hit(board, enemy) == 3, "The twins do not stack the entry Boost");

            board = Fresh(rules);
            UnitState remus = Add(board, "RO11", lane, tag: "Hero");
            UnitState legionary = Add(board, "RO01", lane);
            Deploy(board, rules, lane, PlayMode.Support);
            Check(!board.CanTarget(legionary), "Mars targets only the founding twins");
            Choose(board, remus);
            Check(remus.MaximumPower == 7 && remus.Armor == 1 && remus.Anchor, "Chosen twin grows and is fortified");
        }

        private static void CheckMinerva(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            Add(board, "RO03", lane);
            UnitState enemy = Add(board, "NO01", lane, ally: false, power: 2);
            enemy.PassiveKind = CardPassiveKind.Berserker;
            enemy.ArcaneResistance = 2;
            UnitState god = Add(board, "NO15", lane, ally: false, tag: "God");
            Deploy(board, rules, lane, PlayMode.Offense);
            Check(!board.CanTarget(god) && Hit(board, enemy) == 2 &&
                board.Defeats[0].WasSilenced && board.Phase == BattlePhase.Complete, "Silence precedes Arcane mitigation and prevents Last Deed");

            board = Fresh(rules);
            UnitState scorpio = Add(board, "RO03", lane);
            scorpio.Silence(2);
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, scorpio);
            Check(!scorpio.IsSilenced && scorpio.Armor == 1 && scorpio.MaximumPower == 7, "Cleaning a disabled battery earns its Boost");
        }

        private static void CheckJanus(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState aeneas = Add(board, "RO09", 1 - lane, tag: "Hero");
            UnitState enemy = Add(board, "NO02", lane, ally: false, power: 2);
            Deploy(board, rules, lane, PlayMode.Offense);
            Choose(board, aeneas);
            Next(board);
            Check(aeneas.Lane == lane && aeneas.MaximumPower == 7 && Hit(board, enemy) == 2 &&
                board.Defeats[0].SourceId == aeneas.Id, "Aeneas moves, grows, and supplies the strike");

            board = Fresh(rules);
            UnitState first = Add(board, "RO01", lane);
            UnitState second = Add(board, "RO02", lane);
            UnitState bystander = Add(board, "RO05", 1 - lane);
            Add(board, "RO20", 1 - lane, tag: "God");
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, first);
            Choose(board, second);
            Next(board);
            Check(!board.CanTarget(bystander) && board.CanTarget(second), "Only actual movers can take the Ward");
            Choose(board, first);
            Check(first.Lane == 1 - lane && second.Lane == 1 - lane && first.Ward &&
                first.MaximumPower == 7 && second.MaximumPower == 6, "Vesta boosts only the chosen Ward recipient");
        }

        private static void CheckVesta(CardRules rules, int lane)
        {
            var board = Fresh(rules);
            UnitState numa = Add(board, "RO08", lane);
            UnitState enemy = Add(board, "NO02", lane, ally: false);
            Deploy(board, rules, lane, PlayMode.Offense);
            Choose(board, numa);
            Next(board);
            Check(numa.MaximumPower == 7 && Hit(board, enemy) == 2, "Vesta's partner grows before the Arcane strike");

            board = Fresh(rules);
            numa = Add(board, "RO08", lane);
            UnitState vestal = Add(board, "RO07", lane);
            numa.Power -= 3;
            Deploy(board, rules, lane, PlayMode.Support);
            Choose(board, numa);
            Choose(board, vestal);
            Next(board);
            Check(numa.Power == 5 && numa.MaximumPower == 6 && !board.CanTarget(vestal), "Heal caps at two and a healthy patient earns no Ward");
            Choose(board, numa);
            Check(numa.Ward && !vestal.Ward, "Only a chosen named patient that recovered can take the Ward");
        }

        private static BoardState Fresh(CardRules rules)
        {
            var board = new BoardState(new[] { rules }, 2, 10, true);
            board.Units.Clear();
            return board;
        }

        private static UnitState Add(BoardState board, string id, int lane, bool ally = true,
            int power = 6, string tag = "Human")
        {
            int slot = 0;
            while (board.At(ally, lane, slot) != null) slot++;
            var unit = new UnitState
            {
                Id = 200 + board.Units.Count, CardId = id, Name = id,
                Faction = id.StartsWith("RO") ? "ROMAN" : id.StartsWith("GR") ? "GREEK" : "NORSE",
                ClassTag = tag, IsPlayer = ally, Lane = lane, Slot = slot,
                Power = power, MaximumPower = power, PrintedPower = power
            };
            board.Units.Add(unit);
            return unit;
        }

        private static UnitState Deploy(BoardState board, CardRules rules, int lane, PlayMode mode)
        {
            Check(board.SelectCard(rules.Id) && board.SelectMode(mode) && board.DeployInserted(lane, 0, out _),
                rules.Id + " deploys in " + mode);
            return board.Units.Find(unit => unit.CardId == rules.Id && unit.IsPlayer && unit.Id < 200);
        }

        private static int Hit(BoardState board, UnitState target)
        {
            Check(board.ResolveStrike(target.Id, out int damage, out _), "Legal strike on " + target.CardId);
            return damage;
        }

        private static void Choose(BoardState board, UnitState target)
        {
            Check(board.ApplySupport(target.Id), "Legal support target " + target.CardId);
        }

        private static void Next(BoardState board) => Check(board.FinishAbility(), "Finish the selected stage");

        private static void Finish(BoardState board)
        {
            for (int step = 0; board.Phase != BattlePhase.Complete && step < 10; step++)
            {
                bool advanced;
                if (board.Phase == BattlePhase.SelfMoveChoice) advanced = board.ChooseSelfMove(false, out _);
                else if (board.Phase == BattlePhase.ForecastChoice) advanced = board.ChooseForecast(0, false);
                else if (board.Phase == BattlePhase.LaneChoice) advanced = board.ChooseLane(0);
                else advanced = board.FinishAbility();
                Check(advanced, "Can complete or skip " + board.Phase);
            }
            Check(board.Phase == BattlePhase.Complete, "Ability resolved within its stage count");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}

#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;

namespace Yggdrasil.Rules
{
    /// <summary>
    /// Prototype board assertions with no Unity dependency.
    /// Godwoven.Editor.PrototypeBuilder.ValidateRules and the dotnet rules suite both call this.
    /// </summary>
    public static class PrototypeRulesValidation
    {
        public static void Run(Action<bool, string> check)
        {
            BoardState state = new BoardState();
            // Rules assertions use compact fixture slots; the visible board centers its fixtures.
            Action resetState = () => {
                state.Reset();
                foreach (UnitState unit in state.Units) unit.Slot -= Math.Max(0, (state.LaneCapacity - 2) / 2);
            };
            resetState();
            check(state.Units.Count == 7 && state.Fallen.Count == 1 && state.Hand.Count == 4 && state.ZeusInHand && state.Energy == 10,"Initial two-lane practice state");
            check(state.At(true,0,0).Power == 4 && state.At(true,0,1).Power == 3 && state.At(true,1,0).Power == 5 &&
                state.CanPlayMode("EG17",PlayMode.Support,0),"Approved fixtures enable support and resurrection without extra controls");
            // Isolate older assertions from the visible practice fixture, retaining their intent.
            Action resetFixture = () => { resetState(); state.Units.RemoveAll(unit => unit.IsPlayer); state.Fallen.Clear(); };
            resetFixture();
            check(!state.DeployZeus(0,0),"Cannot play before selection");
            check(!state.Strike(1,out _,out _),"Cannot attack before deployment");
            check(state.SelectZeus() && state.Phase == BattlePhase.PlaceZeus,"Legacy Zeus selection chooses offense");
            check(!state.DeployZeus(-1,0) && !state.DeployZeus(0,4) && !state.DeployZeus(2,0),"Invalid lane and slot rejected");
            check(state.Energy == 10 && state.ZeusInHand && state.Units.Count == 4 && state.Phase == BattlePhase.PlaceZeus,"Rejected placement is atomic");
            check(state.DeployZeus(0,0) && state.Energy == 1 && !state.ZeusInHand,"Deploy and spend energy");
            check(!state.DeployZeus(0,1) && !state.SelectZeus(),"Played Zeus cannot be duplicated");
            check(!state.CanTarget(state.At(false,1,0)),"Offense is lane restricted");
            check(state.Strike(1,out int primary,out bool primaryKilled) && primary == 4 && !primaryKilled,"Primary damage");
            check(state.At(false,0,0).Power == 2 && state.Phase == BattlePhase.SecondaryTarget,"Primary state transition");
            check(!state.Strike(1,out _,out _) && !state.Strike(3,out _,out _),"Second target must differ and share lane");
            check(state.Strike(2,out int secondary,out _) && secondary == 2 && state.Phase == BattlePhase.Ready && state.Energy == 10,"Secondary damage completes play and refills practice allowance");
            check(state.Score(true,0) == 9 && state.Score(false,0) == 3,"Updated lane scores");
            check(!state.Strike(2,out _,out _),"Ability cannot repeat");
            UnitState zeus = state.At(true,0,0);
            check(zeus.ApplyDamage(5,DamageType.Lightning) == 0 && zeus.Power == 9,"Lightning immunity");
            check(zeus.ApplyDamage(2,DamageType.Physical) == 2 && zeus.Power == 7,"Immunity is type specific");

            resetFixture();
            state.Units.Add(new UnitState { Id=90, Name="ALLY", ClassTag="Human", IsPlayer=true, Lane=0, Slot=0, Power=4, MaximumPower=4 });
            check(state.SelectCard("RO15") && state.SelectMode(PlayMode.Support),"Select Jupiter support mode");
            check(!state.DeploySelected(0,4) && state.Energy == 10 && state.Hand.Exists(card => card.CardId == "RO15"),"Bad slot rejects without spending or removing card");
            check(state.DeploySelected(0,1) && state.Phase == BattlePhase.SupportTarget,"Deploy support card");
            check(state.ApplySupport(90) && state.At(true,0,0).Ward,"Jupiter grants Ward to an ally");
            check(state.ApplyDamage(90,3,DamageType.Physical,out int wardDamage,out _) && wardDamage == 0 && !state.At(true,0,0).Ward,"Ward blocks one positive damage instance");
            check(state.FinishSupport() && state.Phase == BattlePhase.Ready,"Finish support mode");

            resetFixture();
            state.Units.Add(new UnitState { Id=90, Name="ALLY", ClassTag="Human", IsPlayer=true, Lane=1, Slot=0, Power=5, MaximumPower=5 });
            check(state.SelectCard("NO16") && state.SelectMode(PlayMode.Support) && state.DeploySelected(1,1),"Thor support deployment");
            check(state.ApplySupport(90) && state.At(true,1,0).Armor == 1,"Thor grants Armor 1");
            check(state.ApplyDamage(90,3,DamageType.Physical,out int armoredDamage,out _) && armoredDamage == 2 && state.At(true,1,0).Power == 3,"Armor reduces Physical damage");

            resetFixture();
            check(state.SelectCard("RO15") && state.SelectMode(PlayMode.Offense) && state.DeploySelected(0,0),"Jupiter offense deployment");
            check(state.Strike(1,out int jupiterDamage,out _) && jupiterDamage == 3 && state.At(false,0,0).Power == 3,"Jupiter offense resolves deterministic Lightning damage");
            check(state.ApplyDamage(100,3,DamageType.Lightning,out int resisted,out _) && resisted == 1,"Lightning Resistance mitigates incoming damage");
            check(state.Phase == BattlePhase.Ready && !state.Strike(1,out _,out _),"Single-hit mode completes exactly once");

            resetFixture();
            for (int lane = 0; lane < BoardState.LaneCount; lane++)
                for (int slot = 0; slot < BoardState.SlotsPerSide; slot++)
                    if (lane != 0 || slot != 0)
                        state.Units.Add(new UnitState { Id=90+lane*BoardState.SlotsPerSide+slot, Name="ALLY", ClassTag="Human", IsPlayer=true,
                            Lane=lane, Slot=slot, Power=2, MaximumPower=2 });
            state.Fallen.Add(new UnitState { Id=98, Name="FALLEN ALLY", ClassTag="Human", IsPlayer=true, Power=2, MaximumPower=2 });
            check(state.SelectCard("EG17") && state.SelectMode(PlayMode.Support),"Select Isis support with one friendly slot free");
            check(!state.CanPlayMode("EG17",PlayMode.Support,0) && !state.DeploySelected(0,0) && state.Energy == 10 && state.Hand.Exists(card => card.CardId == "EG17"),
                "Isis support reserves space for both Isis and the revived ally");

            resetFixture();
            state.Units.Add(new UnitState { Id=90, Name="FALLEN ALLY", ClassTag="Human", IsPlayer=true, Lane=0, Slot=0, Power=2, MaximumPower=2 });
            check(state.ApplyDamage(90,6,DamageType.Physical,out _,out bool killed) && killed && state.Fallen.Count == 1,"Defeat transfers unit to fallen pile");
            check(state.SelectCard("EG17") && state.SelectMode(PlayMode.Support) && state.DeploySelected(1,0),"Isis support requires an eligible fallen unit");
            check(!state.Resurrect(999,0,0) && state.Fallen.Count == 1,"Invalid resurrection is atomic");
            check(state.Resurrect(90,0,0) && state.Fallen.Count == 0 && state.At(true,0,0).Power == 2 && state.At(true,0,0).Ward,"Isis resurrects with capped Power and Ward");

            resetFixture();
            check(state.Units.Count == 4 && state.Hand.Count == 4 && state.Score(true,0) == 0 && state.Energy == 10,"Reset restores isolated two-lane state");
            BoardState expensive = new BoardState(11);
            check(!expensive.SelectZeus(),"Cannot afford card");

            resetFixture();
            state.At(false,0,0).Power = state.At(false,0,0).MaximumPower = 8;
            check(state.SelectCard("NO16") && state.SelectMode(PlayMode.Offense) && state.DeploySelected(0,0) &&
                state.Strike(1,out int thorDamage,out _) && thorDamage == 6 && state.At(false,0,0).Power == 2,
                "Thor checks the threshold before one combined hit");
            resetFixture();
            state.At(false,0,0).LightningImmune = true;
            check(state.SelectCard("EG17") && state.SelectMode(PlayMode.Offense) && state.DeploySelected(0,0) &&
                state.Strike(1,out int arcaneDamage,out _) && arcaneDamage == 3,"Isis Arcane damage bypasses Lightning immunity");
            resetState();
            check(state.SelectCard("GR15") && state.SelectMode(PlayMode.Support) && state.DeploySelected(0,2),"Zeus support uses the approved fixture");
            check(!state.ApplySupport(92) && !state.ApplySupport(100) && state.SupportTargetsChosen == 0,"Support rejects other lane and self");
            check(state.ApplySupport(90) && !state.ApplySupport(90) && state.ApplySupport(91) && !state.ApplySupport(92),"Support caps distinct allies at two");
            check(state.FinishSupport() && !state.FinishSupport() && state.Phase == BattlePhase.Ready && state.Energy == 10,
                "Finished mode clears targeting and returns to the bounded practice session");
            resetState();
            state.Fallen[0].MaximumPower = 9; state.Fallen[0].Armor = 3;
            check(state.SelectCard("EG17") && state.SelectMode(PlayMode.Support) && state.DeploySelected(0,2) &&
                state.Resurrect(93,1,1) && state.At(true,1,1).Power == 3 && state.At(true,1,1).MaximumPower == 4 &&
                state.At(true,1,1).Armor == 0 && state.At(true,1,1).Ward && state.At(true,1,1).HasBeenResurrected,
                "Revival resets boosted maximum to printed Power and records the per-copy limit");
            state.ApplyDamage(93,99,DamageType.Physical,out _,out _); // Consume Ward.
            state.ApplyDamage(93,99,DamageType.Physical,out _,out _);
            check(!state.IsEligibleFallen(state.Fallen.Find(unit => unit.Id == 93)),"A revived copy cannot be resurrected again");
            resetState();
            check(state.SelectCard("GR15") && state.SelectMode(PlayMode.Support) && state.DeploySelected(0,2) && state.FinishSupport(),"Session play 1 resolves");
            check(state.SelectCard("RO15") && state.SelectMode(PlayMode.Support) && state.DeploySelected(0,3) && state.FinishSupport(),"Session play 2 resolves");
            check(state.SelectCard("NO16") && state.SelectMode(PlayMode.Support) && state.DeploySelected(1,1) && state.FinishSupport(),"Session play 3 resolves");
            check(state.SelectCard("EG17") && state.SelectMode(PlayMode.Support) && state.DeploySelected(1,2) && state.Resurrect(93,1,3) &&
                state.Hand.Count == 0 && state.Phase == BattlePhase.Complete && state.Energy == 10,"All four cards consume once and end the bounded session");
            check(!state.SelectCard("GR15") && !state.FinishSupport() && !state.Resurrect(93,0,0),"Completed session rejects further plays");
            resetState();
            state.Units.Add(new UnitState { Id=80, Name="FIXTURE", IsPlayer=true, ClassTag="Human", Lane=0, Slot=2, Power=1, MaximumPower=1 });
            state.Units.Add(new UnitState { Id=81, Name="FIXTURE", IsPlayer=true, ClassTag="Human", Lane=0, Slot=3, Power=1, MaximumPower=1 });
            state.Units.Add(new UnitState { Id=82, Name="FIXTURE", IsPlayer=true, ClassTag="Human", Lane=1, Slot=1, Power=1, MaximumPower=1 });
            check(state.SelectCard("EG17") && state.SelectMode(PlayMode.Support) && state.DeploySelected(1,2) && state.Resurrect(93,1,3) &&
                state.Hand.Count == 3 && state.Phase == BattlePhase.Complete,"No legal deployment space ends the session with cards remaining");
            resetState();
            check(state.Phase == BattlePhase.Ready && state.Hand.Count == 4 && state.Units.Count == 7 && state.Fallen.Count == 1,"Reset restarts completed session");
        }
    }
}

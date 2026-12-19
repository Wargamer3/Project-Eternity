using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell that affects every creature of an area, or several creatures it targets. The damage is rolled once and each creature rolls its own save against it,
    /// one after the other. A target without an area needs the flat check against its concealment.
    /// </summary>
    public sealed class EncounterSpellAreaSaves : EncounterSequence
    {
        public enum Stages { StartSave, WaitForSave }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly string SpellName;
        private readonly StrikeRoll Roll;
        private readonly SpellDamageArea DamageArea;
        private readonly Dictionary<string, int> DicDamageByType;
        private readonly List<PlayerCharacter> ListAreaTarget;
        private Stages Stage;
        private int Natural;
        private int NextTargetIndex;
        private PlayerCharacter SaveTarget;
        private DefensiveSave SpellSave;
        private int TotalDamage;

        public EncounterSpellAreaSaves(Skirmish Fight, PlayerCharacter SpellUser, string SpellName, StrikeRoll Roll, SpellDamageArea DamageArea,
            Dictionary<string, int> DicDamageByType, List<PlayerCharacter> ListAreaTarget, int Natural)
        {
            this.Fight = Fight;
            this.SpellUser = SpellUser;
            this.SpellName = SpellName;
            this.Roll = Roll;
            this.DamageArea = DamageArea;
            this.DicDamageByType = DicDamageByType;
            this.ListAreaTarget = ListAreaTarget;
            this.Natural = Natural;
            Stage = Stages.StartSave;
        }

        public override void PlayStages()
        {
            while (!IsComplete)
            {
                if (Stage == Stages.StartSave)
                {
                    StartNextSave();
                }

                if (Stage == Stages.WaitForSave)
                {
                    if (!SpellSave.HasResult())
                    {
                        return;
                    }

                    TotalDamage += Fight.Spells.ApplyAreaSpellSave(SpellUser, SaveTarget, Roll, SpellSave.GetResult(), DicDamageByType, DamageArea);
                    Stage = Stages.StartSave;
                }
            }
        }

        private void StartNextSave()
        {
            if (NextTargetIndex == 0)
            {
                // The cast first, each target's save under it.
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast ").AddAction(SpellName).AddText("."));
            }
            if (NextTargetIndex >= ListAreaTarget.Count)
            {
                Fight.LastDamage = TotalDamage;
                IsComplete = true;
                return;
            }

            SaveTarget = ListAreaTarget[NextTargetIndex];
            NextTargetIndex++;
            if (DamageArea == null && SaveTarget != SpellUser && FightRoll.FailsFlatCheck(Fight, SpellUser, SaveTarget))
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast a spell at ").AddCombatant(SaveTarget).AddText(": ").AddCondition("flat check failed").AddText("."));
                return;
            }

            SpellSave = Fight.Spells.RollSpellSave(SpellUser, SaveTarget, Roll, Natural);
            Natural = RandomHelper.Next(20) + 1;
            Stage = Stages.WaitForSave;
        }
    }
}

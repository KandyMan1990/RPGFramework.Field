namespace RPGFramework.Field.Tests.Encounters
{
    /// <summary>The meter's state, held in the fake, the rate at 1 and the danger's steps at the variables' defaults to start.</summary>
    internal sealed class FakeFieldEncounterStore : IFieldEncounterStore
    {
        internal FakeFieldEncounterStore()
        {
            Danger         = 0;
            StepFraction   = 0f;
            LastEncounter  = 0;
            Rate           = 1f;
            WalkingStep    = 2;
            RunningStep    = 5;
        }

        internal ushort Danger         { get; set; }
        internal float  StepFraction   { get; set; }
        internal ulong  LastEncounter  { get; set; }
        internal float  Rate           { get; set; }
        internal byte   WalkingStep    { get; set; }
        internal byte   RunningStep    { get; set; }

        ushort IFieldEncounterStore.Danger => Danger;

        void IFieldEncounterStore.SetDanger(ushort danger)
        {
            Danger = danger;
        }

        float IFieldEncounterStore.StepFraction => StepFraction;

        void IFieldEncounterStore.SetStepFraction(float fraction)
        {
            StepFraction = fraction;
        }

        ulong IFieldEncounterStore.LastEncounter => LastEncounter;

        void IFieldEncounterStore.SetLastEncounter(ulong encounter)
        {
            LastEncounter = encounter;
        }

        float IFieldEncounterStore.Rate => Rate;

        byte IFieldEncounterStore.DangerPerCheckWalking => WalkingStep;

        byte IFieldEncounterStore.DangerPerCheckRunning => RunningStep;
    }
}

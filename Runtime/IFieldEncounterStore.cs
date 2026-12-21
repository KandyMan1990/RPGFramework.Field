namespace RPGFramework.Field
{
    /// <summary>
    /// How near the next random battle is, kept across fields and a scripted battle but not in the save, what scales
    /// every field's rate, which is, and the game's step of danger walking and running.
    /// </summary>
    internal interface IFieldEncounterStore
    {
        /// <summary>Rises with each check the player walks into; a random battle clears it.</summary>
        ushort Danger { get; }

        /// <summary>Sets the danger.</summary>
        void SetDanger(ushort danger);

        /// <summary>How far the player has walked toward the next check, from 0 to 1.</summary>
        float StepFraction { get; }

        /// <summary>Sets how far the player has walked toward the next check.</summary>
        void SetStepFraction(float fraction);

        /// <summary>The encounter the last random battle fought, which the next does not repeat where it can help it.</summary>
        ulong LastEncounter { get; }

        /// <summary>Sets the encounter the last random battle fought.</summary>
        void SetLastEncounter(ulong encounter);

        /// <summary>Multiplies every field's rate: 1 as authored, 0.5 half as often, 0 none.</summary>
        float Rate { get; }

        /// <summary>What each check adds to the danger while the player walks.</summary>
        byte DangerPerCheckWalking { get; }

        /// <summary>What each check adds to the danger while the player runs.</summary>
        byte DangerPerCheckRunning { get; }
    }
}

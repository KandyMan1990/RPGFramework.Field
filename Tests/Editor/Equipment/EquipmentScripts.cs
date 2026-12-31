namespace RPGFramework.Field.Tests.Equipment
{
    /// <summary>
    /// What scripts do with equipment over a party of one, the Hero in record 3: so many of every piece carried, so many
    /// worn, and a database that is still loading.
    /// </summary>
    internal sealed class EquipmentScripts
    {
        internal const ulong HERO     = 0x1111;
        internal const ulong STRANGER = 0x2222;
        internal const ulong SWORD    = 0x3333;

        internal const int HERO_RECORD = 3;

        internal FakeCarriedEquipment  Carried   { get; }
        internal FakeEquipService      Worn      { get; }
        internal FakeOptimiser         Optimiser { get; }
        internal FakeEquipmentDatabase Database  { get; }
        internal IFieldEquipment       Equipment { get; }

        internal EquipmentScripts(int carried, int worn)
        {
            FakeParty party = new FakeParty(HERO, HERO_RECORD);

            Carried   = new FakeCarriedEquipment(carried);
            Worn      = new FakeEquipService(worn);
            Optimiser = new FakeOptimiser();
            Database  = new FakeEquipmentDatabase();
            Equipment = new FieldEquipment(party, Carried, Worn, Optimiser, Database);
        }
    }
}

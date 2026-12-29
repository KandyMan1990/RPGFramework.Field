using System.Collections.Generic;

namespace RPGFramework.Field
{
    internal sealed class ExportedFieldDatabase : IFieldDatabase
    {
        private readonly FieldDefinition[]                  m_Fields;
        private readonly Dictionary<ulong, FieldDefinition> m_ByNameHash;

        internal ExportedFieldDatabase(FieldDefinition[] fields)
        {
            m_Fields     = fields;
            m_ByNameHash = new Dictionary<ulong, FieldDefinition>(fields.Length);

            for (int i = 0; i < fields.Length; i++)
            {
                m_ByNameHash.Add(fields[i].Field, fields[i]);
            }
        }

        IReadOnlyList<FieldDefinition> IFieldDatabase.Fields => m_Fields;

        FieldDefinition IFieldDatabase.Get(ulong fieldNameHash)
        {
            return m_ByNameHash[fieldNameHash];
        }
    }
}

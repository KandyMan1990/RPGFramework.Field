using System.Threading.Tasks;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>Puts a field's scenery and entities in the scene, and takes them out again.</summary>
    internal interface IFieldPresentation
    {
        /// <summary>
        /// Loads the field and puts it in the scene, returning its root. Of what the last field shared, it keeps what this one
        /// uses too and lets go of the rest.
        /// </summary>
        Task<GameObject> LoadAsync(FieldDefinition asset);

        /// <summary>Takes the field loaded last out of the scene and lets go of what is its alone, keeping what it shares for the next.</summary>
        Task Unload();

        /// <summary>Lets go of what the last field shared, as no field follows it.</summary>
        Task UnloadShared();
    }
}

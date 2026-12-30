using System.Collections.Generic;
using RPGFramework.Core.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// What an entity is in the field, as a role rather than a list of components: what the engine does with it
    /// decides what it carries. Each is described in <see cref="FieldEntityBodyBuilder.Describe" />, which the Field
    /// Designer shows beside the choice.
    /// </summary>
    internal enum FieldBodyPreset
    {
        Gateway,
        Character,
        PlayerCharacter,
        Enemy,
        InteractableObject,
        ExaminePoint,
        Area,
        CameraZone,
        SavePoint,
        Plain
    }

    /// <summary>
    /// Builds what a field is made of — an entity's body with the components the engine looks for and its visuals as
    /// a prefab kept as a prefab, the scripts its role needs, a blocker, a spawn point — for the Field Designer and for
    /// the GameObject menu alike. Assembling one by hand is how a piece gets missed, which the export checks then have
    /// to catch.
    /// </summary>
    internal static class FieldEntityBodyBuilder
    {
        internal const string NEW_SCRIPT_TEXT = "RETURN";

        private const string TRIGGER_OBJECT = "Trigger";
        private const string MENU           = "GameObject/RPG Framework/Field/";
        private const int    MENU_PRIORITY  = 10;

        private const string SAVE_POINT_2D_VISUALS = "Packages/com.rpgframework.field/Runtime/Prefabs/SavePoint2D.prefab";
        private const string SAVE_POINT_3D_VISUALS = "Packages/com.rpgframework.field/Runtime/Prefabs/SavePoint3D.prefab";

        // An enemy's trigger reaches past its body, so the player walks into it before the body stops them: half a unit
        // round a character's capsule, and in a tile field onto the four tiles beside it but not the corners.
        private static readonly Vector3 m_EnemyTriggerSize3D   = new Vector3(2f, 2f, 2f);
        private static readonly Vector3 m_EnemyTriggerCentre3D = new Vector3(0f, 1f, 0f);
        private static readonly Vector3 m_EnemyTriggerSize2D   = new Vector3(1.5f, 1.5f, 0f);

        internal static FieldEntity Build(GameObject fieldRoot, FieldDimension dimension, FieldBodyPreset preset, string name, GameObject visuals)
        {
            GameObject bodyObject = new GameObject(name);
            bodyObject.transform.SetParent(fieldRoot.transform, false);

            FieldEntity entity = bodyObject.AddComponent<FieldEntity>();

            // On the body rather than its visuals, which a hop moves: whoever hops is still drawn where they stand.
            if (dimension == FieldDimension.TwoD)
            {
                bodyObject.AddComponent<SortingGroup>().sortingOrder = FieldDrawOrders.CHARACTERS;
            }

            if (visuals != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(visuals, bodyObject.transform);
                instance.transform.localPosition = Vector3.zero;

                entity.SetVisibleObject(instance);
            }

            switch (preset)
            {
                case FieldBodyPreset.Character:
                    AddMovingBody(bodyObject, dimension);
                    bodyObject.AddComponent<FieldInteractionTrigger>();
                    break;

                case FieldBodyPreset.PlayerCharacter:
                    AddMovingBody(bodyObject, dimension);
                    break;

                case FieldBodyPreset.Enemy:
                    AddMovingBody(bodyObject, dimension);
                    AddEnemyTrigger(bodyObject, dimension);
                    break;

                case FieldBodyPreset.InteractableObject:
                    AddSolid(bodyObject, dimension);
                    bodyObject.AddComponent<FieldInteractionTrigger>();
                    break;

                case FieldBodyPreset.ExaminePoint:
                    bodyObject.AddComponent<FieldInteractionTrigger>();
                    break;

                case FieldBodyPreset.Gateway:
                case FieldBodyPreset.Area:
                case FieldBodyPreset.CameraZone:
                case FieldBodyPreset.SavePoint:
                    AddTrigger(bodyObject, dimension);
                    break;
            }

            // The player going up onto a bridge or down from one inside a zone is still in it, and the view should not cut.
            if (preset == FieldBodyPreset.CameraZone)
            {
                bodyObject.GetComponentInChildren<FieldCollisionTrigger>().SetEveryLevel(true);
            }

            return entity;
        }

        /// <summary>
        /// A blocker at the field's origin, closed, with the next free id and a solid box of the field's dimension to
        /// block with, to be placed and sized in the prefab. A tilemap field swaps the box for a tilemap of the cells it
        /// closes.
        /// </summary>
        internal static FieldBlocker BuildBlocker(GameObject fieldRoot, FieldDimension dimension)
        {
            byte id = FieldBlocker.NextId(fieldRoot.transform, null);

            GameObject blockerObject = new GameObject($"Blocker{id}");
            blockerObject.transform.SetParent(fieldRoot.transform, false);

            FieldBlocker blocker = blockerObject.AddComponent<FieldBlocker>();
            blocker.SetId(id);

            AddSolid(blockerObject, dimension);

            return blocker;
        }

        /// <summary>A spawn point under the field's root, at its origin, with the next free id.</summary>
        internal static SpawnPoint BuildSpawnPoint(FieldEntities field)
        {
            int id = SpawnPoint.NextId(field.transform, null);

            GameObject spawnObject = new GameObject($"SpawnPoint{id}");
            spawnObject.transform.SetParent(field.transform, false);

            SpawnPoint spawnPoint = spawnObject.AddComponent<SpawnPoint>();
            spawnPoint.SetId(id);

            return spawnPoint;
        }

        /// <summary>
        /// An effect under the body of the entity it belongs to, with a Particle System to start from, which the author
        /// can change or swap for a VFX Graph.
        /// </summary>
        internal static FieldEffect BuildEffect(FieldEntity entity, Transform fieldRoot)
        {
            byte id = FieldEffect.NextId(fieldRoot, null);

            GameObject effectObject = new GameObject($"Effect{id}");
            effectObject.transform.SetParent(entity.transform, false);

            FieldEffect effect = effectObject.AddComponent<FieldEffect>();
            effect.SetId(id);

            effectObject.AddComponent<ParticleSystem>();

            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;

            effectObject.GetComponent<ParticleSystemRenderer>().sharedMaterial = pipeline != null ? pipeline.defaultParticleMaterial : AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");

            return effect;
        }

        /// <summary>
        /// The visuals a body of this kind starts with, which the author can replace: a placeholder save point, since a
        /// save point is something the player has to be able to see. None for anything else.
        /// </summary>
        internal static GameObject DefaultVisuals(FieldBodyPreset preset, FieldDimension dimension)
        {
            if (preset != FieldBodyPreset.SavePoint)
            {
                return null;
            }

            GameObject visuals = AssetDatabase.LoadAssetAtPath<GameObject>(dimension == FieldDimension.TwoD ? SAVE_POINT_2D_VISUALS : SAVE_POINT_3D_VISUALS);

            return visuals;
        }

        internal static string Describe(FieldBodyPreset preset)
        {
            string description = preset switch
                                 {
                                     FieldBodyPreset.Gateway            => "Walked into, and its Gateway script takes the player out of the field.",
                                     FieldBodyPreset.Character          => "Seen, moved, and talked to.",
                                     FieldBodyPreset.PlayerCharacter    => "The one the player drives: seen and moved, but nothing talks to it.",
                                     FieldBodyPreset.Enemy              => "Seen and moved, and fought when the player walks into it: its enter script starts a battle with the first encounter and arena, to pick your own, and hides it once the battle is over, until the field is entered again. A variable its init script checks keeps it gone for good.",
                                     FieldBodyPreset.InteractableObject => "Seen, talked to, and walked into rather than through: a chest, a sign, something dropped.",
                                     FieldBodyPreset.ExaminePoint       => "Talked to and nothing else: a poster, a window, a place worth examining that is part of the scenery.",
                                     FieldBodyPreset.Area               => "An area the player walks into and out of, for enter and leave scripts that are not a way out.",
                                     FieldBodyPreset.CameraZone         => "An area that changes the camera as the player walks in: its enter script names the camera, the newest one to start. Give each part of the field a zone of its own, overlapping where they meet.",
                                     FieldBodyPreset.SavePoint          => "An area where the player can save: entering it allows saving and leaving it stops it. For a game that saves only at save points.",
                                     FieldBodyPreset.Plain              => "Seen and moved by scripts, but nothing touches it: a bird overhead, a prop in a cutscene. Add colliders of your own for anything more.",
                                     _                                  => string.Empty
                                 };

            return description;
        }

        /// <summary>
        /// Kinematic, because the drivers sweep a body along its path themselves and a dynamic one would be pushed
        /// around by everything it touched.
        /// </summary>
        private static void AddMovingBody(GameObject bodyObject, FieldDimension dimension)
        {
            if (dimension == FieldDimension.TwoD)
            {
                Rigidbody2D body2D = bodyObject.AddComponent<Rigidbody2D>();
                body2D.bodyType = RigidbodyType2D.Kinematic;

                // The footprint of a character seen from above, at its feet, so it blocks only where it stands.
                CapsuleCollider2D capsule2D = bodyObject.AddComponent<CapsuleCollider2D>();
                capsule2D.direction = CapsuleDirection2D.Horizontal;
                capsule2D.size      = new Vector2(1f, 0.5f);

                return;
            }

            Rigidbody body = bodyObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity  = false;

            CapsuleCollider capsule = bodyObject.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.radius = 0.5f;
            capsule.center = new Vector3(0f, 1f, 0f);
        }

        /// <summary>
        /// Solid, with no rigidbody: it never moves itself, and the drivers sweep against a collider whether or not it
        /// has one.
        /// </summary>
        private static void AddSolid(GameObject bodyObject, FieldDimension dimension)
        {
            if (dimension == FieldDimension.TwoD)
            {
                bodyObject.AddComponent<BoxCollider2D>().size = Vector2.one;

                return;
            }

            bodyObject.AddComponent<BoxCollider>().size = Vector3.one;
        }

        private static void AddTrigger(GameObject bodyObject, FieldDimension dimension)
        {
            AddTrigger(bodyObject, dimension, Vector3.one, Vector3.zero);
        }

        private static void AddEnemyTrigger(GameObject bodyObject, FieldDimension dimension)
        {
            if (dimension == FieldDimension.TwoD)
            {
                AddTrigger(bodyObject, dimension, m_EnemyTriggerSize2D, Vector3.zero);
                return;
            }

            AddTrigger(bodyObject, dimension, m_EnemyTriggerSize3D, m_EnemyTriggerCentre3D);
        }

        private static void AddTrigger(GameObject bodyObject, FieldDimension dimension, Vector3 size, Vector3 centre)
        {
            GameObject triggerObject = new GameObject(TRIGGER_OBJECT);
            triggerObject.transform.SetParent(bodyObject.transform, false);

            if (dimension == FieldDimension.TwoD)
            {
                BoxCollider2D box2D = triggerObject.AddComponent<BoxCollider2D>();
                box2D.isTrigger = true;
                box2D.size      = size;
                box2D.offset    = centre;
            }
            else
            {
                BoxCollider box = triggerObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size      = size;
                box.center    = centre;
            }

            triggerObject.AddComponent<FieldCollisionTrigger>();
        }

        /// <summary>
        /// A new entity with the next free id and an init script that returns, named for what it is.
        /// </summary>
        internal static FieldEntityRecord CreateEntityRecord(FieldEntities field, string namePrefix)
        {
            int entityId = 0;

            List<FieldEntityRecord> records = field.Entities;

            for (int i = 0; i < records.Count; i++)
            {
                FieldEntityRecord record = records[i];

                if (record.EntityId >= entityId)
                {
                    entityId = record.EntityId + 1;
                }
            }

            FieldEntityRecord entity = new FieldEntityRecord(entityId, $"{namePrefix}{entityId}", null);
            entity.Scripts.Add(new FieldScriptRecord(FieldScriptType.Init, string.Empty, NEW_SCRIPT_TEXT));

            field.Entities.Add(entity);

            return entity;
        }

        /// <summary>
        /// The scripts a body of this kind cannot do without: a gateway's script is what takes the player out of the
        /// field, a save point is only its enter and leave scripts, a camera zone its enter script, naming the newest of
        /// the cameras under <paramref name="fieldRoot" />, and an enemy its enter script, the battle. Written only where
        /// the entity has none of that type, so nothing an author wrote is touched.
        /// </summary>
        internal static void WritePresetScripts(FieldEntityRecord entity, FieldBodyPreset preset, bool hasVisuals, Transform fieldRoot)
        {
            if (preset == FieldBodyPreset.Gateway)
            {
                AddScriptIfMissing(entity, FieldScriptType.Gateway, NEW_SCRIPT_TEXT);
            }

            if (preset == FieldBodyPreset.SavePoint)
            {
                AddScriptIfMissing(entity, FieldScriptType.OnEnter, "SAVE_ACCESSIBILITY true\n"  + NEW_SCRIPT_TEXT);
                AddScriptIfMissing(entity, FieldScriptType.OnLeave, "SAVE_ACCESSIBILITY false\n" + NEW_SCRIPT_TEXT);
            }

            // Every zone sets its own camera on the way in and none on the way out: the physics reports a step from one
            // zone into the next in either order.
            if (preset == FieldBodyPreset.CameraZone)
            {
                byte next   = FieldCamera.NextId(fieldRoot, null);
                int  newest = next > 0 ? next - 1 : 0;

                AddScriptIfMissing(entity, FieldScriptType.OnEnter, $"SET_CAMERA {newest} 0 0\n" + NEW_SCRIPT_TEXT);
            }

            if (preset == FieldBodyPreset.Enemy)
            {
                AddScriptIfMissing(entity, FieldScriptType.OnEnter, EnemyEnterScript(FirstOf(EncounterNames.Gather()), FirstOf(ArenaNames.Gather())));
            }

            WriteInitScript(entity, preset, hasVisuals);
        }

        /// <summary>
        /// The battle, then the enemy hidden, which also lets the player walk through it and stops its trigger. The script
        /// carries on after the battle, and a field entered again shows it, as every entity starts shown.
        /// </summary>
        internal static string EnemyEnterScript(string encounter, string arena)
        {
            return $"START_BATTLE {FieldScriptLine.Quote(encounter)} {FieldScriptLine.Quote(arena)} 0\nVISIBILITY false\n" + NEW_SCRIPT_TEXT;
        }

        // As a new block's names start at each picker's first choice, and are left empty with nothing to offer.
        private static string FirstOf(List<string> names)
        {
            return names.Count > 0 ? names[0] : string.Empty;
        }

        private static void AddScriptIfMissing(FieldEntityRecord entity, FieldScriptType type, string text)
        {
            if (!entity.Scripts.Exists(script => script.Type == type))
            {
                entity.Scripts.Add(new FieldScriptRecord(type, string.Empty, text));
            }
        }

        /// <summary>
        /// What a body of this kind cannot do without: the player's entity names the character it plays, the first in the
        /// project's databases until the author picks, and an entity starts hidden, so anything with visuals has to show
        /// itself. Only written into an init script still left as a new entity's, so nothing an author wrote is touched.
        /// </summary>
        private static void WriteInitScript(FieldEntityRecord entity, FieldBodyPreset preset, bool hasVisuals)
        {
            FieldScriptRecord init = entity.Scripts.Find(script => script.Type == FieldScriptType.Init);

            if (init == null || init.Text != NEW_SCRIPT_TEXT)
            {
                return;
            }

            List<string> lines = new List<string>();

            if (preset == FieldBodyPreset.PlayerCharacter)
            {
                IReadOnlyList<string> characters = ((ICharacterNames)new CharacterNames()).Names;

                lines.Add(characters.Count > 0 ? "SET_PARTY_CHARACTER " + FieldScriptLine.Quote(characters[0]) : "SET_PARTY_CHARACTER");
            }

            if (hasVisuals)
            {
                lines.Add("VISIBILITY true");
            }

            if (lines.Count == 0)
            {
                return;
            }

            lines.Add(NEW_SCRIPT_TEXT);

            init.SetText(string.Join("\n", lines));
        }

        // The GameObject menu, for a designer already in the prefab: each item makes the whole thing — an entity is its
        // record, body and scripts at once — under the object right-clicked, or the field's root, ready to be placed.

        [MenuItem(MENU + "Entity/Gateway", false, MENU_PRIORITY)]
        private static void CreateGateway(MenuCommand command) => CreateEntity(command, FieldBodyPreset.Gateway);

        [MenuItem(MENU + "Entity/Character", false, MENU_PRIORITY)]
        private static void CreateCharacter(MenuCommand command) => CreateEntity(command, FieldBodyPreset.Character);

        [MenuItem(MENU + "Entity/Player Character", false, MENU_PRIORITY)]
        private static void CreatePlayerCharacter(MenuCommand command) => CreateEntity(command, FieldBodyPreset.PlayerCharacter);

        [MenuItem(MENU + "Entity/Enemy", false, MENU_PRIORITY)]
        private static void CreateEnemy(MenuCommand command) => CreateEntity(command, FieldBodyPreset.Enemy);

        [MenuItem(MENU + "Entity/Interactable Object", false, MENU_PRIORITY)]
        private static void CreateInteractableObject(MenuCommand command) => CreateEntity(command, FieldBodyPreset.InteractableObject);

        [MenuItem(MENU + "Entity/Examine Point", false, MENU_PRIORITY)]
        private static void CreateExaminePoint(MenuCommand command) => CreateEntity(command, FieldBodyPreset.ExaminePoint);

        [MenuItem(MENU + "Entity/Area", false, MENU_PRIORITY)]
        private static void CreateArea(MenuCommand command) => CreateEntity(command, FieldBodyPreset.Area);

        [MenuItem(MENU + "Entity/Camera Zone", false, MENU_PRIORITY)]
        private static void CreateCameraZone(MenuCommand command) => CreateEntity(command, FieldBodyPreset.CameraZone);

        [MenuItem(MENU + "Entity/Save Point", false, MENU_PRIORITY)]
        private static void CreateSavePoint(MenuCommand command) => CreateEntity(command, FieldBodyPreset.SavePoint);

        [MenuItem(MENU + "Entity/Plain", false, MENU_PRIORITY)]
        private static void CreatePlain(MenuCommand command) => CreateEntity(command, FieldBodyPreset.Plain);

        [MenuItem(MENU + "Blocker", false, MENU_PRIORITY)]
        private static void CreateBlocker(MenuCommand command)
        {
            GameObject    context = command.context as GameObject;
            FieldEntities field   = FindField(context);
            FieldBlocker  blocker = BuildBlocker(field.gameObject, field.Dimension);

            Place(blocker.gameObject, context, field, "Create Blocker");
        }

        [MenuItem(MENU + "Effect", false, MENU_PRIORITY)]
        private static void CreateEffect(MenuCommand command)
        {
            GameObject    context = command.context as GameObject;
            FieldEntities field   = FindField(context);
            FieldEntity   entity  = context.GetComponentInParent<FieldEntity>(true);
            FieldEffect   effect  = BuildEffect(entity, field.transform);

            Place(effect.gameObject, entity.gameObject, field, "Create Effect");
        }

        [MenuItem(MENU + "Effect", true)]
        private static bool IsOnAnEntity()
        {
            GameObject selected = Selection.activeGameObject;

            return selected != null && FindField(selected) != null && selected.GetComponentInParent<FieldEntity>(true) != null;
        }

        [MenuItem(MENU + "Spawn Point", false, MENU_PRIORITY)]
        private static void CreateSpawnPoint(MenuCommand command)
        {
            GameObject    context    = command.context as GameObject;
            FieldEntities field      = FindField(context);
            SpawnPoint    spawnPoint = BuildSpawnPoint(field);

            Place(spawnPoint.gameObject, context, field, "Create Spawn Point");
        }

        [MenuItem(MENU + "Walkable Tilemap", false, MENU_PRIORITY)]
        private static void CreateWalkableTilemap(MenuCommand command)
        {
            GameObject    context = command.context as GameObject;
            FieldEntities field   = FindField(context);

            GameObject grid   = new GameObject("Grid", typeof(Grid));
            GameObject ground = new GameObject("Walkable Tilemap", typeof(Tilemap), typeof(TilemapRenderer), typeof(WalkableTilemap));
            ground.transform.SetParent(grid.transform, false);
            ground.GetComponent<TilemapRenderer>().sortingOrder = FieldDrawOrders.GROUND;

            Place(grid, context, field, "Create Walkable Tilemap");

            Selection.activeGameObject = ground;
        }

        /// <summary>Only a 2D field is walked tile by tile.</summary>
        [MenuItem(MENU + "Walkable Tilemap", true)]
        internal static bool IsIn2DField()
        {
            FieldEntities field = FindField(Selection.activeGameObject);

            return field != null && field.Dimension == FieldDimension.TwoD;
        }

        [MenuItem(MENU + "Walkable Surface", false, MENU_PRIORITY)]
        private static void CreateWalkableSurface(MenuCommand command)
        {
            FieldEntities         field = FindField(command.context as GameObject);
            IWalkableSurfaceBaker baker = new WalkableSurfaceBakers().First;

            if (baker == null)
            {
                EditorUtility.DisplayDialog("Walkable Surface", "Ground for a 3D field is baked by Unity's AI Navigation package. Install it in the Package Manager, then make the surface again.", "OK");
                return;
            }

            // Under the root, never inside an entity right-clicked, which would carry the ground about.
            Place(baker.Create(), null, field, "Create Walkable Surface");
        }

        /// <summary>Only a 3D field is walked on a surface, and on one.</summary>
        [MenuItem(MENU + "Walkable Surface", true)]
        private static bool IsIn3DFieldWithoutGround()
        {
            FieldEntities field = FindField(Selection.activeGameObject);

            return field != null && field.Dimension == FieldDimension.ThreeD && field.GetComponentInChildren<IWalkableSurface>(true) == null;
        }

        /// <summary>
        /// Everything here belongs to a field, so the items are offered only inside one: under a
        /// <see cref="FieldEntities" /> root, or in the prefab view of one.
        /// </summary>
        [MenuItem(MENU + "Entity/Gateway",            true)]
        [MenuItem(MENU + "Entity/Character",          true)]
        [MenuItem(MENU + "Entity/Player Character",   true)]
        [MenuItem(MENU + "Entity/Enemy",              true)]
        [MenuItem(MENU + "Entity/Interactable Object", true)]
        [MenuItem(MENU + "Entity/Examine Point",      true)]
        [MenuItem(MENU + "Entity/Area",               true)]
        [MenuItem(MENU + "Entity/Camera Zone",        true)]
        [MenuItem(MENU + "Entity/Save Point",         true)]
        [MenuItem(MENU + "Entity/Plain",              true)]
        [MenuItem(MENU + "Blocker",                   true)]
        [MenuItem(MENU + "Spawn Point",               true)]
        private static bool IsInField()
        {
            bool isInField = FindField(Selection.activeGameObject) != null;

            return isInField;
        }

        private static void CreateEntity(MenuCommand command, FieldBodyPreset preset)
        {
            GameObject    context = command.context as GameObject;
            FieldEntities field   = FindField(context);
            GameObject    visuals = DefaultVisuals(preset, field.Dimension);

            Undo.RecordObject(field, $"Create {preset}");

            FieldEntityRecord entity = CreateEntityRecord(field, preset.ToString());
            FieldEntity       body   = Build(field.gameObject, field.Dimension, preset, entity.Name, visuals);

            entity.SetBody(body);
            WritePresetScripts(entity, preset, visuals != null, field.transform);

            EditorUtility.SetDirty(field);

            Place(body.gameObject, context, field, $"Create {preset}");
        }

        internal static FieldEntities FindField(GameObject context)
        {
            FieldEntities field = context != null ? context.GetComponentInParent<FieldEntities>(true) : null;

            if (field == null)
            {
                PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
                field = stage != null ? stage.prefabContentsRoot.GetComponent<FieldEntities>() : null;
            }

            return field;
        }

        /// <summary>
        /// Under the object right-clicked if it is in this field, otherwise the field's root, at its parent's origin.
        /// </summary>
        internal static void Place(GameObject created, GameObject context, FieldEntities field, string undoName)
        {
            GameObjectUtility.SetParentAndAlign(created, ParentFor(context, field));

            Undo.RegisterCreatedObjectUndo(created, undoName);
            Selection.activeGameObject = created;
        }

        /// <summary>The object right-clicked if it is in this field, otherwise the field's root.</summary>
        internal static GameObject ParentFor(GameObject context, FieldEntities field)
        {
            return context != null && context.GetComponentInParent<FieldEntities>(true) == field ? context : field.gameObject;
        }
    }
}

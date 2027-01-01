using System;
using System.Threading.Tasks;
using RPGFramework.Core;
using RPGFramework.Core.Store;
using RPGFramework.Field.SharedTypes;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// The parties beside the one being played: formed, placed where they wait, switched between and joined again. One
    /// waiting in this field stands as it was left, its leader solid and talked to as anyone is, its followers as followers
    /// are.
    /// </summary>
    internal sealed partial class FieldModule
    {
        private const int NO_PARTY = -1;

        private readonly PartyPlaces m_PartyPlaces;

        // Whose entity stands in each slot of each party waiting in this field, Party's count of slots for each in turn.
        private readonly int[] m_WaitingEntities;

        private SpawnPoint[] m_SpawnPoints;
        private int          m_PartyToPlay;

        private static int[] NobodyWaiting(IPartyStore parties)
        {
            int[] entities = new int[parties.PartyCount * parties.PartySize];

            Array.Fill(entities, FieldEntity.NO_ENTITY);

            return entities;
        }

        private void OnRequestFormParty(int party, ulong[] characters)
        {
            m_PartyStore.SetParty(party, characters);

            RefreshParties();
        }

        private void OnRequestRejoinParties()
        {
            m_PartyStore.RejoinParties();
            m_PartyPlaces.ClearAll();

            RefreshParties();
        }

        private void OnRequestPlaceParty(int party, ulong field, int spawn)
        {
            if (party == m_PartyStore.ActiveParty)
            {
                return;
            }

            m_PartyPlaces.Set(party, new PartyPlace(field, spawn, false));

            // An init script's is found as the field is ready, with any that were waiting here already.
            if (!m_PartyBound)
            {
                return;
            }

            for (int slot = 0; slot < m_PartyStore.PartySize; slot++)
            {
                FieldEntityRuntime member = EntityInSlot(party, slot);

                if (member != null)
                {
                    PutOutOfSight(member.EntityId);
                }

                m_WaitingEntities[WaitingIndex(party, slot)] = FieldEntity.NO_ENTITY;
            }

            Arrive(party);
            RefreshWaitingParties();
        }

        private void OnRequestSwitchParty(int party)
        {
            if (party == m_PartyStore.ActiveParty || m_PartyStore.GetRecordInSlot(party, 0) < 0)
            {
                return;
            }

            m_PartyToPlay = party;
        }

        // The button a game may map: refused where the pause is, and on a ladder or in a jump.
        private void PlayNextParty()
        {
            if (!m_PartyStore.IsSwitchEnabled || IsPlayerHeldBack() || IsPlayerCarried())
            {
                return;
            }

            OnRequestSwitchParty(PartyTurn.Next(m_PartyStore));
        }

        private bool IsPartySwitching() => m_PartyToPlay != NO_PARTY;

        // A step from tile to tile is finished first, so nobody is left standing between two.
        private bool IsPlayerStepping()
        {
            return m_PlayerMovementDriver != null && !m_PlayerMovementDriver.IsMovingToTarget && m_PlayerMovementDriver.CurrentVelocity != Vector3.zero;
        }

        private void PlayOtherParty()
        {
            int party = m_PartyToPlay;

            m_PartyToPlay = NO_PARTY;

            if (m_PartyPlaces.Get(party).Field == 0)
            {
                ExchangeParties(party);
            }
            else
            {
                PlayOtherPartyAsync(party).FireAndForget();
            }
        }

        private ulong CharacterInPartySlot(int slot)
        {
            int record = m_PartyStore.GetRecordInLine(m_PartyStore.ActiveParty, slot);

            return record < 0 ? 0 : m_PartyStore.GetCharacter(record);
        }

        // -1 for a character not in the party.
        private int PartySlotOf(ulong character)
        {
            for (int slot = 0; slot < m_PartyStore.PartySize; slot++)
            {
                if (CharacterInPartySlot(slot) == character)
                {
                    return slot;
                }
            }

            return -1;
        }

        /// <summary>
        /// Plays a party that waits somewhere, the one played until now waiting where it stands. In this field everyone is
        /// put back as they stood, as after a battle, so no init script runs and the script that asked goes on; in another
        /// the field is loaded as a save made there is.
        /// </summary>
        private async Task PlayOtherPartyAsync(int party)
        {
            int        left   = m_PartyStore.ActiveParty;
            FieldArgs  args   = m_FieldArgsStore.Args;
            PartyPlace place  = m_PartyPlaces.Get(party);
            bool       isHere = IsWaitingHere(party);

            FinishGoingInside();
            StopRunning();
            WritePartyPoses();

            if (isHere)
            {
                StoreToContext();
                m_FieldContext.SetKeptSounds(Array.Empty<KeptSound>());
                m_FieldContext.SetLiveCamera(m_FieldContext.FirstCamera);
            }
            else
            {
                m_BattleTransitionRequested = false;
            }

            if (m_ExitFades)
            {
                await m_Transitions.CoverAsync(m_FieldDefinition.ExitTransition);
            }

            FieldContext context = m_FieldContext;
            bool         stood   = m_PlayerEntityId != FieldEntity.NO_ENTITY;

            await UnloadCurrentFieldAsync();

            m_PartyPlaces.Set(left, new PartyPlace(args.FieldId, args.SpawnId, stood));
            m_PartyStore.PlayParty(party);
            m_PartyPlaces.Clear(party);
            m_FieldArgsStore.Set(new FieldArgs(place.Field, place.Spawn));

            if (isHere)
            {
                m_FieldContext = context;

                await ResumeFieldAsync();
            }
            else
            {
                await LoadNewFieldAsync(place.HasArrived);
            }

            await RevealFieldAsync();
        }

        // The party being played goes out of sight, and the other, which waits nowhere, stands where it stood.
        private void ExchangeParties(int party)
        {
            FieldEntityRuntime   previous = m_FieldContext.PlayerEntity;
            FieldEntityRuntime[] leaving  = new FieldEntityRuntime[m_PartyStore.PartySize];

            for (int slot = 0; slot < leaving.Length; slot++)
            {
                leaving[slot] = EntityInSlot(slot);
            }

            m_PartyStore.PlayParty(party);

            RefreshParty(false);

            // After the party has changed, as a member that stops following is shown again by it.
            for (int i = 0; i < leaving.Length; i++)
            {
                if (leaving[i] != null)
                {
                    PutOutOfSight(leaving[i].EntityId);
                }
            }

            if (m_FieldContext.PlayerEntity != null)
            {
                if (previous != null)
                {
                    FieldEntityComponents from = m_Entities[previous.EntityId];

                    m_PlayerMovementDriver.SetPosition(from.Entity.transform.position);
                    m_PlayerMovementDriver.SetRotation(RotationOf(from));
                }

                MakeOrdinary(m_PlayerEntityId);
            }

            if (m_Followers.HasLeader)
            {
                m_FollowerDriver.Reset(m_Followers);
            }
        }

        /// <summary>Brings the field into step with who is in each party: the one being played, and those waiting here.</summary>
        private void RefreshParties()
        {
            if (!m_PartyBound)
            {
                return;
            }

            WriteWaitingPoses();
            RefreshParty(true);
            RefreshWaitingParties();
        }

        // Only those whose place has changed are moved, so a waiting leader a script is walking walks on.
        private void RefreshWaitingParties()
        {
            int[] stood = (int[])m_WaitingEntities.Clone();

            TrackWaitingParties();

            for (int i = 0; i < stood.Length; i++)
            {
                if (m_WaitingEntities[i] != stood[i] && m_WaitingEntities[i] != FieldEntity.NO_ENTITY)
                {
                    StandWaiting(i / m_PartyStore.PartySize, i % m_PartyStore.PartySize, m_WaitingEntities[i]);
                }
            }

            for (int i = 0; i < stood.Length; i++)
            {
                if (stood[i] != FieldEntity.NO_ENTITY && Array.IndexOf(m_WaitingEntities, stood[i]) < 0 && !PlaysASlot(stood[i]))
                {
                    PutOutOfSight(stood[i]);
                }
            }
        }

        /// <summary>Puts every party waiting in this field where it waits, once the field's init scripts have run.</summary>
        private void PlaceWaitingParties()
        {
            for (int party = 0; party < m_PartyStore.PartyCount; party++)
            {
                if (party != m_PartyStore.ActiveParty)
                {
                    Arrive(party);
                }
            }

            RefreshWaitingParties();
        }

        // A party on its way to this field stands at its spawn point, everyone with the leader.
        private void Arrive(int party)
        {
            PartyPlace place = m_PartyPlaces.Get(party);

            if (place.HasArrived || place.Field != m_FieldArgsStore.Args.FieldId)
            {
                return;
            }

            SpawnPoint spawn = FindSpawnPoint(place.Spawn);

            if (spawn == null)
            {
                Debug.LogError($"{nameof(FieldModule)}::{nameof(Arrive)} No spawn point with id [{place.Spawn}] in this field, so party [{party}] is not seen waiting in it");
                return;
            }

            for (int slot = 0; slot < m_PartyStore.PartySize; slot++)
            {
                m_SavedPartyPoses.Write(party, slot, spawn.Position, spawn.Rotation * m_FieldModuleMonoBehaviour.North, m_FieldModuleMonoBehaviour.Up, m_FieldModuleMonoBehaviour.North);
            }

            m_PartyPlaces.Set(party, new PartyPlace(place.Field, place.Spawn, true));
        }

        private void TrackWaitingParties()
        {
            for (int i = 0; i < m_WaitingEntities.Length; i++)
            {
                int                party  = i / m_PartyStore.PartySize;
                FieldEntityRuntime member = IsWaitingHere(party) ? EntityInSlot(party, i % m_PartyStore.PartySize) : null;

                m_WaitingEntities[i] = member == null ? FieldEntity.NO_ENTITY : member.EntityId;
            }
        }

        private void StandWaiting(int party, int slot, int entityId)
        {
            IMovementDriver driver = GetMovementDriver(entityId);

            driver.SetPosition(m_SavedPartyPoses.PositionOf(party, slot));
            driver.SetRotation(m_SavedPartyPoses.RotationOf(party, slot, m_FieldModuleMonoBehaviour.Up));

            if (slot > 0 && IsFollowing(entityId))
            {
                StartFollowing(entityId);
            }
            else
            {
                MakeOrdinary(entityId);
            }
        }

        /// <summary>
        /// The poses a save holds, party by party and slot by slot, written as the menu opens, where the player saves, before
        /// an autosave and as the field is left: a member kept inside the leader, or with no entity here, stands where the
        /// leader does.
        /// </summary>
        private void WritePartyPoses()
        {
            WriteWaitingPoses();

            if (m_PlayerEntityId == FieldEntity.NO_ENTITY)
            {
                return;
            }

            for (int slot = 0; slot < m_PartyStore.PartySize; slot++)
            {
                FieldEntityRuntime member   = EntityInSlot(slot);
                bool               isInside = member != null && m_Followers.Follows(member.EntityId) && !m_FollowerDriver.ShowsFollowers;

                WritePose(m_PartyStore.ActiveParty, slot, member == null || isInside ? m_PlayerEntityId : member.EntityId);
            }
        }

        // By who stands there, not who is in the party now, so one just put in takes the place of whoever was.
        private void WriteWaitingPoses()
        {
            for (int party = 0; party < m_PartyStore.PartyCount; party++)
            {
                int leader = m_WaitingEntities[WaitingIndex(party, 0)];

                for (int slot = 0; slot < m_PartyStore.PartySize && leader != FieldEntity.NO_ENTITY; slot++)
                {
                    int  member   = m_WaitingEntities[WaitingIndex(party, slot)];
                    bool isInside = member != leader && member != FieldEntity.NO_ENTITY && IsFollowing(member) && !m_FollowerDriver.ShowsFollowers;

                    WritePose(party, slot, member == FieldEntity.NO_ENTITY || isInside ? leader : member);
                }
            }
        }

        private void WritePose(int party, int slot, int entityId)
        {
            FieldEntityComponents entity = m_Entities[entityId];

            m_SavedPartyPoses.Write(party, slot, entity.Entity.transform.position, FacingOf(entity), m_FieldModuleMonoBehaviour.Up, m_FieldModuleMonoBehaviour.North);
        }

        // A member still walking back into the leader, or the party joining up, is there at once: what it walks to is left.
        private void FinishGoingInside()
        {
            bool inside = false;

            if (IsPartyJoining())
            {
                FinishJoining();
            }

            for (int slot = 1; slot < m_PartyStore.PartySize; slot++)
            {
                FieldEntityRuntime member = EntityInSlot(slot);

                if (member != null && m_FieldContext.EntityState(member.EntityId).Following == FollowState.GoingInside)
                {
                    OnRequestStopMovement(member.EntityId);
                    m_FieldContext.EntityState(member.EntityId).Following = FollowState.Following;

                    inside = true;
                }
            }

            if (inside)
            {
                RefreshParty(true);
                RestoreLeader();
            }
        }

        private bool IsWaitingHere(int party)
        {
            PartyPlace place = m_PartyPlaces.Get(party);

            return party != m_PartyStore.ActiveParty && place.HasArrived && place.Field == m_FieldArgsStore.Args.FieldId;
        }

        // By who stood there as the parties were last refreshed, whichever party they are in now.
        private bool StoodWaiting(int entityId) => Array.IndexOf(m_WaitingEntities, entityId) >= 0;

        private bool IsFollowing(int entityId) => m_FieldContext.EntityState(entityId).Following == FollowState.Following;

        private int WaitingIndex(int party, int slot) => party * m_PartyStore.PartySize + slot;

        private FieldEntityRuntime EntityInSlot(int party, int slot) => EntityOf(m_PartyStore.GetRecordInLine(party, slot));

        private SpawnPoint FindSpawnPoint(int id) => Array.Find(m_SpawnPoints, spawn => spawn.Id == id);

        private void PutOutOfSight(int entityId)
        {
            OnRequestSetEntityVisible(entityId, false);
            OnRequestSetEntitySolid(entityId, false);
        }
    }
}

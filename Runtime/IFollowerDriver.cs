namespace RPGFramework.Field
{
    /// <summary>
    /// How the party's other members follow the leader through a field. The field's own keeps them inside the leader or
    /// on the leader's path, as the field module's setting picks; a game binding its own in the field scene's installer
    /// replaces it. The driver says where each following member goes, and the field carries it out.
    /// </summary>
    public interface IFollowerDriver
    {
        /// <summary>
        /// Whether a following member is seen: false keeps it hidden inside the leader, stepping out when it stops
        /// following or leads.
        /// </summary>
        bool ShowsFollowers { get; }

        /// <summary>
        /// Every following member is put at once where it starts following from: as a field is entered, the leader at
        /// its spawn point and no member with a place of its own yet, and when a script resets them after moving the
        /// leader.
        /// </summary>
        void Reset(IFollowerParty party);

        /// <summary>Who follows has changed, or the field has been returned to: each member goes on from where it stands.</summary>
        void Gather(IFollowerParty party);

        /// <summary>A frame, once the leader has moved.</summary>
        void Tick(IFollowerParty party, float deltaTime);
    }
}

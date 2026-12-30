namespace RPGFramework.Field.Editor
{
    /// <summary>
    /// The orders a 2D field's pieces are drawn in, from the back to the front, all on the default sorting layer. Whoever is
    /// on <see cref="CHARACTERS" />, and everything they can walk round, is sorted by height on the screen.
    /// </summary>
    internal static class FieldDrawOrders
    {
        internal const int BACKGROUND_LAYER = -20;
        internal const int GROUND           = -10;
        internal const int WALLS            = -9;
        internal const int BRIDGE_DECK      = -1;
        internal const int CHARACTERS       = 0;
        internal const int ABOVE            = 10;
        internal const int FOREGROUND_LAYER = 20;
    }
}

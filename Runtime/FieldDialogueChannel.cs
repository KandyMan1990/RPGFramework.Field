using System.Threading;
using System.Threading.Tasks;
using RPGFramework.Core.Dialogue;
using UnityEngine;

namespace RPGFramework.Field
{
    /// <summary>
    /// One of a field's dialogue windows. A channel keeps its rectangle, style, any fixed speed and whether a press
    /// finishes its typing for every message shown on it, so a script sets them once and then only names the channel.
    /// It shows one thing at a time.
    /// </summary>
    internal sealed class FieldDialogueChannel
    {
        internal bool                HasRect;
        internal RectInt             Rect;
        internal DialogueWindowStyle Style;

        /// <summary>
        /// The speed <c>SET_MESSAGE_SPEED</c> fixed, in characters a second, or 0 for the player's message speed.
        /// </summary>
        internal float CharactersPerSecond;

        /// <summary>
        /// Whether a press finishes the typing, as <c>SET_MESSAGE_SKIP</c> last said: the game's choice until it does.
        /// </summary>
        internal MessageSkip Skip;

        /// <summary>
        /// Whether the next window on this channel is sized to its text at <see cref="FitPosition" /> rather than
        /// given <see cref="Rect" />.
        /// </summary>
        internal bool       FitsNext;
        internal Vector2Int FitPosition;

        /// <summary>
        /// The window showing on this channel, or null when it is free.
        /// </summary>
        internal IDialogueWindow Window;

        /// <summary>
        /// Cancelled to close <see cref="Window" /> early, by <c>CLOSE_DIALOGUE_WINDOW</c>.
        /// </summary>
        internal CancellationTokenSource Close;

        /// <summary>
        /// The last window's run, from opening to closed, so a field unloading waits for it.
        /// </summary>
        internal Task Running;
    }
}

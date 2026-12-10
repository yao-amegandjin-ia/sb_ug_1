using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Characters
{
    /// <summary>
    /// ONE variant of ONE layer, e.g. "Black hair", "Dark brown body", "Red shirt".
    /// It holds that variant's animation frames: the sliced sprites from its walk / idle / talk strips.
    /// </summary>
    /// <remarks>
    /// Make one with: Project window &gt; right click &gt; Create &gt; Research Frenzy &gt; NPC Part Set.
    /// Then drag the sliced sprites into Walk Frames (and Idle / Talk Frames once you have those strips).
    ///
    /// Every layer of the same animation must have the same frame size, the same pivot and (ideally) the same number
    /// of frames, so frame 5 of the hair sits exactly on frame 5 of the body.
    /// </remarks>
    [CreateAssetMenu(menuName = "Research Frenzy/NPC Part Set", fileName = "NpcPart_")]
    public class NpcPartSet : ScriptableObject
    {
        [Tooltip("Just for you, e.g. \"Black hair\". Not shown in game.")]
        [SerializeField] private string displayName = "";

        [Header("Frames (drag the sliced sprites in, in order)")]
        [Tooltip("The walk strip. Right click this component's header > Sort Frames By Name if they land out of order.")]
        [SerializeField] private Sprite[] walkFrames = Array.Empty<Sprite>();

        [Tooltip("The idle strip. Leave empty until you have it: the NPC then stands still on the library's Standing Frame of the walk.")]
        [SerializeField] private Sprite[] idleFrames = Array.Empty<Sprite>();

        [Tooltip("The talk strip. Leave empty until you have it: the NPC then uses idle instead.")]
        [SerializeField] private Sprite[] talkFrames = Array.Empty<Sprite>();

        [Header("Colour")]
        [Tooltip("Multiplied over the sprite. White = the colours as drawn. Draw a part in light grey and make several " +
                 "Part Sets with the SAME frames but different tints to get many colours from one drawing.")]
        [SerializeField] private Color tint = Color.white;

        /// <summary>The display name, or the asset name if none is set.</summary>
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        /// <summary>Color multiplied over the frames.</summary>
        public Color Tint => tint;

        /// <summary>
        /// The frames that are really used for a state, after falling back:
        /// Talk with no frames -> Idle, Idle with no frames -> Walk (but held still, see IsHeld).
        /// </summary>
        public Sprite[] FramesFor(NpcAnimState state, out bool isHeld)
        {
            isHeld = false;
            if (state == NpcAnimState.Talk && HasFrames(talkFrames)) return talkFrames;
            if (state != NpcAnimState.Walk && HasFrames(idleFrames)) return idleFrames;

            // walking, or idle/talk without their own strip: use the walk strip.
            // For idle/talk it's held on one frame so they don't walk on the spot.
            isHeld = state != NpcAnimState.Walk;
            return walkFrames;
        }

        /// <summary>How many frames this state has (after the fallback). 1 when held still.</summary>
        public int FrameCount(NpcAnimState state)
        {
            Sprite[] frames = FramesFor(state, out bool held);
            if (!HasFrames(frames)) return 0;
            return held ? 1 : frames.Length;
        }

        /// <summary>
        /// The sprite to show. "frame" can be any number, it wraps around (so a 12 frame hair strip still
        /// works on an 18 frame body). standingFrame is which walk frame to hold when there's no idle/talk strip.
        /// </summary>
        public Sprite GetFrame(NpcAnimState state, int frame, int standingFrame)
        {
            Sprite[] frames = FramesFor(state, out bool held);
            if (!HasFrames(frames)) return null;

            int index = held ? standingFrame : frame;
            index %= frames.Length;
            if (index < 0) index += frames.Length;
            return frames[index];
        }

        private static bool HasFrames(Sprite[] frames) => frames != null && frames.Length > 0;

        // Right click the component header (or the ⋮ menu) in the Inspector to run these.
        // Dragging many sprites in at once can put "_10" before "_2", this puts them back in number order.
        [ContextMenu("Sort Frames By Name")]
        private void SortFramesByName()
        {
            SortByNumber(walkFrames);
            SortByNumber(idleFrames);
            SortByNumber(talkFrames);
#if UNITY_EDITOR
            // tells Unity the asset changed, so the new order is saved to disk (editor only, so WebGL builds skip it)
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        private static void SortByNumber(Sprite[] frames)
        {
            if (frames == null) return;
            Array.Sort(frames, (a, b) => TrailingNumber(a).CompareTo(TrailingNumber(b)));
        }

        // "NPC_WalkFBlackHair_12" -> 12. Sprites without a number go first.
        private static int TrailingNumber(Sprite sprite)
        {
            if (sprite == null) return -1;
            Match m = Regex.Match(sprite.name, @"(\d+)$");
            return m.Success ? int.Parse(m.Groups[1].Value) : -1;
        }
    }
}

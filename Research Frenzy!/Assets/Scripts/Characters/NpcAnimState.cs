namespace Characters
{
    /// <summary>The three animations every NPC part can have. NpcAnimator picks one every frame.</summary>
    public enum NpcAnimState
    {
        /// <summary>
        /// standing still
        /// </summary>
        Idle,
        /// <summary>
        /// moving (worked out from how far the NPC moved since last frame)
        /// </summary>
        Walk,
        /// <summary>
        /// standing still while Client / Researcher says they're talking
        /// </summary>
        Talk
    }
}
namespace Characters
{
    /// <summary>The three animations every NPC part can have. NpcAnimator picks one every frame.</summary>
    public enum NpcAnimState
    {
        Idle,   // standing still
        Walk,   // moving (worked out from how far the NPC moved since last frame)
        Talk    // standing still while Client / Researcher says they're talking
    }
}
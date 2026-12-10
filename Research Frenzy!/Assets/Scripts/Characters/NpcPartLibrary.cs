using System;
using System.Collections.Generic;
using UnityEngine;

namespace Characters
{
    /// <summary>One body type's parts (e.g. everything drawn for the female body). Shows as a foldout in the Inspector.</summary>
    [Serializable]
    public class NpcBodyTypeParts
    {
        /// <summary>Name of this body type, shown in the Inspector.</summary>
        [Tooltip("Just for you, e.g. \"Female\" or \"Male\".")]
        public string name = "Female";

        [Tooltip("How often this body type is picked, compared with the others. 1 and 1 = half each. 0 = never random " +
                 "(starters can still use it).")]
        /// <summary>How often this body type is picked compared with the others. 0 means never at random.</summary>
        [Min(0f)] public float chance = 1f;

        /// <summary>Body (skin) options for this body type.</summary>
        [Tooltip("Skin tones for this body type. Drawn at the back.")]
        public List<NpcPartSet> bodies = new List<NpcPartSet>();
        /// <summary>Hair options for this body type.</summary>
        [Tooltip("Hairstyles drawn for this body type. Drawn at the front. An empty (None) entry = bald.")]
        public List<NpcPartSet> hair = new List<NpcPartSet>();
        /// <summary>Shirt options for this body type.</summary>
        [Tooltip("Shirts / tops drawn for this body type.")]
        public List<NpcPartSet> shirts = new List<NpcPartSet>();
        /// <summary>Pants options for this body type.</summary>
        [Tooltip("Pants with shoes drawn for this body type.")]
        public List<NpcPartSet> pants = new List<NpcPartSet>();

        /// <summary>How many different looks this body type can make.</summary>
        public int CombinationCount =>
            Mathf.Max(1, bodies.Count) * Mathf.Max(1, hair.Count) * Mathf.Max(1, shirts.Count) * Mathf.Max(1, pants.Count);
    }

    /// <summary>
    /// Every part an NPC can be made from, grouped by BODY TYPE (e.g. Female, Male), plus the animation speeds.
    /// There is ONE of these for the whole game. Clients and Researchers both use it, and so do the two generators
    /// (they pick random numbers into these lists) and every NpcAnimator (it turns the numbers back into sprites).
    /// </summary>
    /// <remarks>
    /// Make it with: Project window &gt; right click &gt; Create &gt; Research Frenzy &gt; NPC Part Library.
    ///
    /// BODY TYPES: female and male sprites are drawn differently (different shapes, frame counts, hair styles), so a
    /// female shirt won't fit a male body. Each Body Type has its OWN four lists. A look first picks a body type,
    /// then picks every part from THAT type's lists, so the parts always match the body.
    ///
    /// Adding a new hairstyle = make an NpcPartSet for it and add it to that body type's Hair list. No code changes.
    ///
    /// IMPORTANT: an NPC's look is saved as POSITIONS in these lists. Add new parts / body types to the END of a list.
    /// Re-ordering or removing entries changes how already-saved NPCs look (they won't break, just change clothes).
    /// </remarks>
    [CreateAssetMenu(menuName = "Research Frenzy/NPC Part Library", fileName = "NpcPartLibrary")]
    public class NpcPartLibrary : ScriptableObject
    {
        [Header("Body types (add new ones to the END)")]
        [Tooltip("Element 0 is body type 0 in a look, element 1 is body type 1, ... e.g. 0 = Female, 1 = Male.")]
        [SerializeField] private List<NpcBodyTypeParts> bodyTypes = new List<NpcBodyTypeParts>
        {
            new NpcBodyTypeParts { name = "Female" },
            new NpcBodyTypeParts { name = "Male" },
        };

        [Header("Animation speed (frames per second)")]
        [SerializeField, Min(1f)] private float walkFps = 12f;
        [SerializeField, Min(1f)] private float idleFps = 6f;
        [SerializeField, Min(1f)] private float talkFps = 8f;

        [Header("Until there are idle / talk strips")]
        [Tooltip("Which walk frame (0 = first) an NPC holds while standing, for parts with no Idle / Talk frames yet. " +
                 "Pick one where both feet are on the ground.")]
        [SerializeField, Min(0)] private int standingFrame = 0;

        /// <summary>The walk frame used while standing still.</summary>
        public int StandingFrame => standingFrame;
        /// <summary>Every body type and its parts.</summary>
        public IReadOnlyList<NpcBodyTypeParts> BodyTypes => bodyTypes;

        /// <summary>
        /// the parts for this look, always from the look's own body type
        /// </summary>
        public NpcPartSet GetBody(NpcLook look) { NpcBodyTypeParts t = GetBodyType(look.bodyType); return t == null ? null : Get(t.bodies, look.body); }
        /// <summary>The hair frames for this look, or null if it doesn't exist.</summary>
        public NpcPartSet GetHair(NpcLook look) { NpcBodyTypeParts t = GetBodyType(look.bodyType); return t == null ? null : Get(t.hair, look.hair); }
        /// <summary>The shirt frames for this look, or null if it doesn't exist.</summary>
        public NpcPartSet GetShirt(NpcLook look) { NpcBodyTypeParts t = GetBodyType(look.bodyType); return t == null ? null : Get(t.shirts, look.shirt); }
        /// <summary>The pants frames for this look, or null if it doesn't exist.</summary>
        public NpcPartSet GetPants(NpcLook look) { NpcBodyTypeParts t = GetBodyType(look.bodyType); return t == null ? null : Get(t.pants, look.pants); }

        /// <summary>Playback speed for an animation state.</summary>
        public float FramesPerSecond(NpcAnimState state)
        {
            switch (state)
            {
                case NpcAnimState.Walk: return walkFps;
                case NpcAnimState.Talk: return talkFps;
                default: return idleFps;
            }
        }

        /// <summary>
        /// A random look. Pass a seeded System.Random (GameSeed.CreateRandom) so the same seed always gives the same NPCs.
        /// Picks the body type first (using each type's Chance), then body, hair, shirt, pants from THAT type's lists,
        /// always in that order.
        /// </summary>
        public NpcLook RandomLook(System.Random rng)
        {
            int type = PickBodyType(rng);
            NpcBodyTypeParts t = GetBodyType(type);
            if (t == null) return new NpcLook(0, 0, 0, 0, type);

            return new NpcLook(
                rng.Next(Mathf.Max(1, t.bodies.Count)),
                rng.Next(Mathf.Max(1, t.hair.Count)),
                rng.Next(Mathf.Max(1, t.shirts.Count)),
                rng.Next(Mathf.Max(1, t.pants.Count)),
                type);
        }

        /// <summary>How many different looks the library can make, over all body types (for "avoid twins" checks).</summary>
        public int CombinationCount
        {
            get
            {
                int total = 0;
                foreach (NpcBodyTypeParts t in bodyTypes)
                    if (t != null && t.chance > 0f) total += t.CombinationCount;
                return Mathf.Max(1, total);
            }
        }

        // a weighted pick: with Female 1 and Male 1 each is picked half the time; with 3 and 1, Female 3 times in 4
        private int PickBodyType(System.Random rng)
        {
            float total = 0f;
            foreach (NpcBodyTypeParts t in bodyTypes) total += t != null ? t.chance : 0f;
            double roll = rng.NextDouble() * total;   // always drawn, so the parts' numbers don't depend on the chances
            if (total <= 0f) return 0;

            for (int i = 0; i < bodyTypes.Count; i++)
            {
                float c = bodyTypes[i] != null ? bodyTypes[i].chance : 0f;
                if (roll < c) return i;
                roll -= c;
            }
            return bodyTypes.Count - 1;
        }

        // wraps around, so an old save's number that's too big still shows something instead of nothing
        private NpcBodyTypeParts GetBodyType(int index)
        {
            if (bodyTypes == null || bodyTypes.Count == 0) return null;
            index %= bodyTypes.Count;
            if (index < 0) index += bodyTypes.Count;
            return bodyTypes[index];
        }

        private static NpcPartSet Get(List<NpcPartSet> list, int index)
        {
            if (list == null || list.Count == 0) return null;
            index %= list.Count;
            if (index < 0) index += list.Count;
            return list[index];
        }

#if UNITY_EDITOR
        // Runs in the editor whenever you change this asset. Catches the usual slicing mistakes early.
        // Frame counts are only compared WITHIN a body type (male and female animations can have different lengths).
        private void OnValidate()
        {
            foreach (NpcBodyTypeParts t in bodyTypes)
            {
                if (t == null || t.bodies.Count == 0 || t.bodies[0] == null) continue;
                NpcPartSet firstBody = t.bodies[0];
                foreach (NpcAnimState state in new[] { NpcAnimState.Walk, NpcAnimState.Idle, NpcAnimState.Talk })
                {
                    int expected = firstBody.FrameCount(state);
                    CheckList(t, t.bodies, "Bodies", state, expected);
                    CheckList(t, t.hair, "Hair", state, expected);
                    CheckList(t, t.shirts, "Shirts", state, expected);
                    CheckList(t, t.pants, "Pants", state, expected);
                }
            }
        }

        private void CheckList(NpcBodyTypeParts t, List<NpcPartSet> list, string listName, NpcAnimState state, int expected)
        {
            foreach (NpcPartSet part in list)
            {
                if (part == null) continue;
                int frames = part.FrameCount(state);
                if (state == NpcAnimState.Walk && frames == 0)
                    Debug.LogWarning($"NpcPartLibrary: {t.name} > {listName} > {part.DisplayName} has no Walk Frames.", part);
                else if (frames > 1 && expected > 1 && frames != expected)
                    Debug.LogWarning($"NpcPartLibrary: {t.name} > {listName} > {part.DisplayName} has {frames} {state} frames " +
                                     $"but {t.name}'s first body has {expected}. Layers will drift out of step.", part);
            }
        }
#endif
    }
}

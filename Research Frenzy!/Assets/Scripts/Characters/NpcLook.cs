using System;
using System.Collections.Generic;
using UnityEngine;

namespace Characters
{
    /// <summary>
    /// WHICH parts an NPC is wearing. Five numbers: the body type (Female / Male) and one per layer.
    /// bodyType picks an entry in the NpcPartLibrary's Body Types list. The other four are positions in THAT type's
    /// lists (body 0 = the first Body of that type, and so on), so a male body only ever gets male hair and clothes.
    /// </summary>
    /// <remarks>
    /// It's a struct (a value, like Vector3Int) on purpose:
    ///   - copying a researcher or client copies the look by value, so two of them never share one
    ///   - [Serializable] + public fields = it shows up in the Inspector as a foldout (Starting Researchers list)
    ///
    /// The save file stores it as the existing "skin" list of ints, in this order: [body, hair, shirt, pants, bodyType].
    /// </remarks>
    [Serializable]
    public struct NpcLook : IEquatable<NpcLook>
    {
        [Tooltip("Which Body Type in the part library: 0 = the first one (e.g. Female), 1 = the second (e.g. Male). " +
                 "The four numbers below are positions in THAT type's lists.")]
        /// <summary>Which body type in the part library (0 is the first).</summary>
        [Min(0)] public int bodyType;

        /// <summary>Position in that body type's Bodies list.</summary>
        [Tooltip("Position in the part library's Bodies list (skin tone / body shape). 0 = the first one.")]
        [Min(0)] public int body;

        /// <summary>Position in that body type's Hair list.</summary>
        [Tooltip("Position in the part library's Hair list.")]
        [Min(0)] public int hair;

        /// <summary>Position in that body type's Shirts list.</summary>
        [Tooltip("Position in the part library's Shirts list.")]
        [Min(0)] public int shirt;

        /// <summary>Position in that body type's Pants list.</summary>
        [Tooltip("Position in the part library's Pants list (pants + shoes).")]
        [Min(0)] public int pants;

        /// <summary>Creates a look from part indexes in the NpcPartLibrary.</summary>
        public NpcLook(int body, int hair, int shirt, int pants, int bodyType = 0)
        {
            this.bodyType = bodyType;
            this.body = body;
            this.hair = hair;
            this.shirt = shirt;
            this.pants = pants;
        }

        /// <summary>For the save file ("skin"): [body, hair, shirt, pants, bodyType].</summary>
        public List<int> ToList() => new List<int> { body, hair, shirt, pants, bodyType };

        /// <summary>
        /// From the save file. Missing numbers become 0, so old saves (3 or 4 numbers) and empty lists
        /// still load; an old save without a body type becomes type 0. Out-of-range numbers are fine too: the library wraps them around.
        /// </summary>
        public static NpcLook FromList(IReadOnlyList<int> skin)
        {
            int At(int i) => skin != null && i < skin.Count ? Mathf.Max(0, skin[i]) : 0;
            return new NpcLook(At(0), At(1), At(2), At(3), At(4));
        }

        /// <summary>
        /// so two looks can be compared (the ResearcherGenerator uses this to avoid twins)
        /// </summary>
        public bool Equals(NpcLook other) =>
            bodyType == other.bodyType && body == other.body && hair == other.hair && shirt == other.shirt && pants == other.pants;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is NpcLook other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(bodyType, body, hair, shirt, pants);

        /// <inheritdoc/>
        public override string ToString() => $"type {bodyType}, body {body}, hair {hair}, shirt {shirt}, pants {pants}";
    }
}

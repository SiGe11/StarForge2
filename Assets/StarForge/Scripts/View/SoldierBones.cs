// SoldierBones.cs -- the rigged soldier's body in numbers, on his prefab (SoldierRigBuilder writes it, SoldierFall reads it).
using UnityEngine;

namespace StarForge.View
{
    /// <summary>What the limp body is built from, measured off the model by SoldierRigBuilder: the bones that
    /// become bodies (parents first), where each stands in the bind pose (prefab root space) and the box of
    /// what is bound to it (bone space).</summary>
    public sealed class SoldierBones : MonoBehaviour
    {
        public string[] names;
        public int[] parents;
        public Vector3[] restPos;
        public Quaternion[] restRot;
        public Vector3[] centre, size;
        /// <summary>Order of the entries: the joints below are written for it.</summary>
        public static readonly string[] Order = { "hips", "chest", "upperleg.l", "lowerleg.l", "upperleg.r", "lowerleg.r",
                                                  "upperarm.l", "lowerarm.l", "upperarm.r", "lowerarm.r", "Gun" };
        public static readonly int[] Parents = { -1, 0, 0, 2, 0, 4, 1, 6, 1, 8, -1 };
        public const int Hips = 0, Chest = 1, Gun = 10;
    }
}

using System;
using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// Goldie's skeleton (docs/specs/31-goldie-art.md rule 3.3.2): the parts of art-source/goldenretriever/goldie.py nested by their
    /// <c>__</c> paths under the model, each joint's rest rotation kept, and a <see cref="Frame"/> of joint rotations and body offsets
    /// applied on top of the rest pose.
    /// </summary>
    public sealed class GoldieRig
    {
        public const int Body = 0, Head = 1, Jaw = 2, EarL = 3, EarR = 4, EyeL = 5, EyeR = 6, LidL = 7, LidR = 8, BrowL = 9, BrowR = 10;
        public const int LegFL = 11, LegFR = 12, LegBL = 13, LegBR = 14, PawFL = 15, PawFR = 16, PawBL = 17, PawBR = 18, Tail = 19, TailTip = 20;
        public const int Joints = 21;

        /// <summary>The joints' paths under the model, in index order.</summary>
        internal static readonly string[] Paths =
        {
            "Body", "Body/Head", "Body/Head/Jaw", "Body/Head/EarL", "Body/Head/EarR", "Body/Head/EyeL", "Body/Head/EyeR",
            "Body/Head/LidL", "Body/Head/LidR", "Body/Head/BrowL", "Body/Head/BrowR",
            "Body/LegFL", "Body/LegFR", "Body/LegBL", "Body/LegBR",
            "Body/LegFL/Paw", "Body/LegFR/Paw", "Body/LegBL/Paw", "Body/LegBR/Paw",
            "Body/Tail", "Body/Tail/Tip",
        };

        private const string PathSeparator = "__";
        private readonly Transform?[] _joints = new Transform?[Joints];
        private readonly Quaternion[] _rest = new Quaternion[Joints];
        private readonly Vector3[] _restPosition = new Vector3[Joints];

        private GoldieRig(Transform model)
        {
            Model = model;
            for (var i = 0; i < Joints; i++)
            {
                var joint = model.Find(Paths[i]);
                _joints[i] = joint;
                if (joint != null)
                {
                    _rest[i] = joint.localRotation;
                    _restPosition[i] = joint.localPosition;
                }
            }
        }

        /// <summary>The model the rig poses.</summary>
        public Transform Model { get; }

        /// <summary>True when every joint of <see cref="Paths"/> was found.</summary>
        public bool Complete => Array.TrueForAll(_joints, j => j != null);

        /// <summary>Nests the flat <c>A__B__C</c> parts of <paramref name="model"/> into their hierarchy and wraps them in a rig.</summary>
        public static GoldieRig Build(Transform model)
        {
            var flat = new System.Collections.Generic.List<Transform>();
            foreach (Transform child in model)
            {
                if (child.name.Contains(PathSeparator))
                {
                    flat.Add(child);
                }
            }

            flat.Sort((a, b) => a.name.Split(PathSeparator).Length.CompareTo(b.name.Split(PathSeparator).Length));
            foreach (var child in flat)
            {
                var parts = child.name.Split(PathSeparator);
                var parent = model.Find(string.Join("/", parts, 0, parts.Length - 1));
                if (parent != null)
                {
                    child.SetParent(parent, true);
                    child.name = parts[parts.Length - 1];
                }
            }

            return new GoldieRig(model);
        }

        /// <summary>The joint at <paramref name="index"/>, or null.</summary>
        public Transform? Joint(int index) => _joints[index];

        /// <summary>Poses every joint: rest rotation then the frame's, the body lifted and tilted, and breathing in its scale.</summary>
        public void Apply(Frame frame)
        {
            for (var i = 0; i < Joints; i++)
            {
                var joint = _joints[i];
                if (joint == null)
                {
                    continue;
                }

                joint.localRotation = _rest[i] * frame.Rotations[i];
                joint.localPosition = _restPosition[i] + frame.Offsets[i];
            }

            var body = _joints[Body];
            if (body != null)
            {
                body.localScale = new Vector3(1f + (frame.Breath * 0.5f), 1f + frame.Breath, 1f);
            }
        }

        /// <summary>One pose: a rotation and an offset per joint, and the chest's breath.</summary>
        public sealed class Frame
        {
            public readonly Quaternion[] Rotations = new Quaternion[Joints];
            public readonly Vector3[] Offsets = new Vector3[Joints];
            public float Breath;

            public Frame()
            {
                Clear();
            }

            public void Clear()
            {
                for (var i = 0; i < Joints; i++)
                {
                    Rotations[i] = Quaternion.identity;
                    Offsets[i] = Vector3.zero;
                }

                Breath = 0f;
            }

            public void Rotate(int joint, float x, float y = 0f, float z = 0f) => Rotations[joint] = Rotations[joint] * Quaternion.Euler(x, y, z);

            public void CopyFrom(Frame other)
            {
                Array.Copy(other.Rotations, Rotations, Joints);
                Array.Copy(other.Offsets, Offsets, Joints);
                Breath = other.Breath;
            }

            /// <summary>This frame moved toward <paramref name="target"/> by <paramref name="t"/>.</summary>
            public void BlendToward(Frame target, float t)
            {
                for (var i = 0; i < Joints; i++)
                {
                    Rotations[i] = Quaternion.Slerp(Rotations[i], target.Rotations[i], t);
                    Offsets[i] = Vector3.Lerp(Offsets[i], target.Offsets[i], t);
                }

                Breath = Mathf.Lerp(Breath, target.Breath, t);
            }
        }
    }
}

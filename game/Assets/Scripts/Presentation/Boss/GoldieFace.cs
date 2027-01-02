using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// Goldie's eyelids (docs/specs/31-goldie-art.md rule 3.3.5, docs/specs/20-goldie-story.md rule 4.2): the shape keys of her lids,
    /// <c>Blink</c>, <c>Happy</c>, <c>Angry</c> and <c>Sleepy</c>, driven each frame from a pose's face and her own blinking: a blink every
    /// 1.6 to 4.8 s, quick to close and slower to open, and now and then a double blink.
    /// </summary>
    public sealed class GoldieFace
    {
        private const float CloseSeconds = 0.06f;
        private const float OpenSeconds = 0.11f;
        private const float DoubleChance = 0.2f;
        private readonly SkinnedMeshRenderer?[] _lids;
        private readonly int[] _blink = new int[2];
        private readonly int[] _happy = new int[2];
        private readonly int[] _angry = new int[2];
        private readonly int[] _sleepy = new int[2];
        private float _next;
        private float _phase = -1f;
        private bool _double;

        public GoldieFace(GoldieRig rig)
        {
            _lids = new[] { Lid(rig, GoldieRig.LidL), Lid(rig, GoldieRig.LidR) };
            for (var i = 0; i < 2; i++)
            {
                var mesh = _lids[i]?.sharedMesh;
                _blink[i] = mesh == null ? -1 : mesh.GetBlendShapeIndex("Blink");
                _happy[i] = mesh == null ? -1 : mesh.GetBlendShapeIndex("Happy");
                _angry[i] = mesh == null ? -1 : mesh.GetBlendShapeIndex("Angry");
                _sleepy[i] = mesh == null ? -1 : mesh.GetBlendShapeIndex("Sleepy");
            }

            _next = Random.Range(1f, 3f);
        }

        /// <summary>True when both lids carry the four shape keys.</summary>
        public bool Shaped => _blink[0] >= 0 && _blink[1] >= 0 && _angry[0] >= 0 && _happy[0] >= 0;

        /// <summary>How closed her eyes are from blinking right now, 0 to 1.</summary>
        public float Blinking { get; private set; }

        /// <summary>Advances her blinking by <paramref name="deltaSeconds"/> and sets the lids for <paramref name="face"/>.</summary>
        public void Apply(GoldieMotion.Face face, float deltaSeconds)
        {
            _next -= deltaSeconds;
            if (_phase < 0f && _next <= 0f && face.Closure < 0.9f)
            {
                _phase = 0f;
                _double = Random.value < DoubleChance;
                _next = Random.Range(1.6f, 4.8f);
            }

            Blinking = 0f;
            if (_phase >= 0f)
            {
                _phase += deltaSeconds;
                var one = CloseSeconds + OpenSeconds;
                var t = _double && _phase > one ? _phase - one : _phase;
                Blinking = t < CloseSeconds ? t / CloseSeconds : Mathf.Clamp01(1f - ((t - CloseSeconds) / OpenSeconds));
                if (_phase >= (_double ? 2f * one : one))
                {
                    _phase = -1f;
                    Blinking = 0f;
                }
            }

            var blink = Mathf.Max(Blinking, Mathf.Clamp01((face.Closure - 0.5f) * 2f));
            var sleepy = Mathf.Clamp01(face.Closure * 2f) * (1f - blink);
            for (var i = 0; i < 2; i++)
            {
                var lid = _lids[i];
                if (lid == null)
                {
                    continue;
                }

                Set(lid, _blink[i], blink);
                Set(lid, _sleepy[i], sleepy);
                Set(lid, _happy[i], face.Happy * (1f - blink));
                Set(lid, _angry[i], face.Angry * (1f - blink));
            }
        }

        private static void Set(SkinnedMeshRenderer lid, int index, float weight)
        {
            if (index >= 0)
            {
                lid.SetBlendShapeWeight(index, Mathf.Clamp01(weight) * 100f);
            }
        }

        private static SkinnedMeshRenderer? Lid(GoldieRig rig, int joint)
        {
            var transform = rig.Joint(joint);
            return transform == null ? null : transform.GetComponent<SkinnedMeshRenderer>();
        }
    }
}

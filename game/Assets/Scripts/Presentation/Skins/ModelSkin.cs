using System;
using UnityEngine;

namespace Golden.Presentation.Skins
{
    /// <summary>Draws a Blender model in place of graybox renderers (docs/specs/26-house-art.md section 3.1).</summary>
    /// <remarks>The graybox renderers keep their materials, bounds and colliders, so gameplay, physics and tests see the graybox; only drawing moves to this object's renderers. Disabling the component draws the graybox again.</remarks>
    [ExecuteAlways]
    public sealed class ModelSkin : MonoBehaviour
    {
        [SerializeField] private Renderer[] replaced = Array.Empty<Renderer>();
        [SerializeField] private Transform? follow;

        private Renderer[] _own = Array.Empty<Renderer>();

        /// <summary>The graybox renderers this skin draws in place of.</summary>
        public Renderer[] Replaced => replaced;

        /// <summary>The moving graybox piece this skin keeps its pose on, such as a sliding door panel; null for a piece that never moves.</summary>
        public Transform? Follow => follow;

        /// <summary>True while the skin draws and the graybox does not.</summary>
        public bool IsShowing { get; private set; }

        /// <summary>Sets the replaced renderers; for Editor tooling and tests.</summary>
        internal void Configure(Renderer[] replaced)
        {
            this.replaced = replaced;
            if (isActiveAndEnabled)
            {
                Show(true);
            }
        }

        /// <summary>Sets the piece this skin keeps its pose on; for Editor tooling and tests.</summary>
        internal void ConfigureFollow(Transform? piece)
        {
            follow = piece;
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (follow != null)
            {
                transform.SetPositionAndRotation(follow.position, follow.rotation);
            }
        }

        private void OnEnable() => Show(true);

        private void OnDisable() => Show(false);

        private void Show(bool skin)
        {
            _own = GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < _own.Length; i++)
            {
                _own[i].enabled = skin;
            }

            for (var i = 0; i < replaced.Length; i++)
            {
                if (replaced[i] != null)
                {
                    replaced[i].forceRenderingOff = skin;
                }
            }

            IsShowing = skin;
        }
    }
}

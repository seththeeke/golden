using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The white baseboards and crown molding (docs/specs/26-house-art.md section 4.2).</summary>
    public static partial class HouseSkins
    {
        private const string BaseboardModel = "Assets/Art/Models/Baseboard/Baseboard.fbx";
        private const string CrownModel = "Assets/Art/Models/CrownMolding/CrownMolding.fbx";

        private static void BuildTrim(Scene scene, Transform parent)
        {
            var trim = Require(scene, "Trim").transform;
            foreach (Transform run in trim)
            {
                var renderer = run.GetComponent<Renderer>();
                if (renderer == null)
                {
                    continue;
                }

                var crown = run.name.Contains("Crown");
                var skin = SkinAt(parent, run.name, run, renderer);
                var model = AddModel(skin, crown ? CrownModel : BaseboardModel, Vector3.zero, Quaternion.identity, new Vector3(run.localScale.x, 1f, 1f));
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = ShadowCastingMode.On;
                }
            }
        }
    }
}

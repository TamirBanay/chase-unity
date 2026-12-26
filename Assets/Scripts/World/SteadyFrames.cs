using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Chase
{
    /// <summary>Draws the city at a lower resolution on phones that can't keep up (see FrameBudget). Menus and buttons stay sharp.</summary>
    public class SteadyFrames : MonoBehaviour
    {
        static readonly FrameBudget budget = new FrameBudget();
        public static float Scale => budget.Scale;

        void Update()
        {
            if (Application.isEditor || !budget.Frame(Time.unscaledDeltaTime)) return;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.renderScale = budget.Scale;
        }
    }
}

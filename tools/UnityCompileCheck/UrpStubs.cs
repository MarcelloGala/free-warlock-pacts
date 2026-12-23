// Solo per il controllo di compilazione fuori da Unity: le poche firme di URP 17 usate dal gioco (Scripts/Game/Diorama).
// In Unity ci sono quelle vere del pacchetto com.unity.render-pipelines.universal.
#pragma warning disable
namespace UnityEngine.Rendering
{
    public abstract class VolumeParameter<T> { public T value; public void Override(T x) { value = x; } }
    public class VolumeComponent : ScriptableObject { public bool active = true; }
    public sealed class VolumeProfile : ScriptableObject { public T Add<T>(bool overrides = false) where T : VolumeComponent => null; }
    public class Volume : MonoBehaviour { public bool isGlobal { get; set; } public VolumeProfile sharedProfile; }
    public class Vector4Parameter : VolumeParameter<Vector4> { }
    public class FloatParameter : VolumeParameter<float> { }
    public class MinFloatParameter : FloatParameter { }
    public class ClampedFloatParameter : FloatParameter { }
}
namespace UnityEngine.Rendering.Universal
{
    public abstract class ScriptableRendererData : ScriptableObject { }
    public class PostProcessData : ScriptableObject { }
    public class UniversalRendererData : ScriptableRendererData { public PostProcessData postProcessData; }
    public class UniversalRenderPipelineAsset : RenderPipelineAsset
    {
        public bool supportsHDR { get; set; }
        public bool supportsCameraDepthTexture { get; set; }
        public int msaaSampleCount { get; set; }
        public float shadowDistance { get; set; }
        public int shadowCascadeCount { get; set; }
        public int mainLightShadowmapResolution { get; set; }
        public override RenderPipeline CreatePipeline() => null;
    }
    public enum CameraOverrideOption { Off, On, UsePipelineSettings }
    public class UniversalAdditionalCameraData : MonoBehaviour
    {
        public bool renderPostProcessing { get; set; }
        public bool renderShadows { get; set; }
        public CameraOverrideOption requiresDepthOption { get; set; }
        public LayerMask volumeLayerMask { get; set; }
    }
    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => null; }
    public enum DepthOfFieldMode { Off, Gaussian, Bokeh }
    public sealed class DepthOfFieldModeParameter : VolumeParameter<DepthOfFieldMode> { }
    public sealed class DepthOfField : VolumeComponent { public DepthOfFieldModeParameter mode; public MinFloatParameter focusDistance; public ClampedFloatParameter aperture, focalLength; }
    public sealed class Bloom : VolumeComponent { public MinFloatParameter threshold, intensity; public ClampedFloatParameter scatter; }
    public sealed class Vignette : VolumeComponent { public ClampedFloatParameter intensity, smoothness; }
    public sealed class ColorAdjustments : VolumeComponent { public FloatParameter postExposure; public ClampedFloatParameter contrast, saturation; }
    public sealed class ShadowsMidtonesHighlights : VolumeComponent { public Vector4Parameter shadows, midtones, highlights; }
    public enum TonemappingMode { None, Neutral, ACES }
    public sealed class TonemappingModeParameter : VolumeParameter<TonemappingMode> { }
    public sealed class Tonemapping : VolumeComponent { public TonemappingModeParameter mode; }
}

using ColbyO.VNTG.CRT;
using ColbyO.VNTG.PSX;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Stores a restrained VNTG CRT profile on the game's existing URP volume asset.</summary>
[InitializeOnLoad]
public static class VhsAssetSetup
{
    private const string ProfilePath = "Assets/Settings/SampleSceneProfile.asset";

    static VhsAssetSetup()
    {
        EditorApplication.delayCall += EnsureConfigured;
    }

    [MenuItem("Tools/Don't Stare!/Configure VHS and Static Intensity")]
    private static void ConfigureFromMenu()
    {
        EnsureConfigured();
        EditorUtility.DisplayDialog("VHS Effects",
            "Temporal CRT noise, frame decay, and PSX dithering are disabled to keep the flashlight stable and the image clear. The game uses the selected LESED overlays for the recording HUD.",
            "OK");
    }

    private static void EnsureConfigured()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null) return;

        if (!profile.TryGet(out CRTSettings crt))
            crt = profile.Add<CRTSettings>(true);
        if (crt != null)
        {
            Configure(crt);
            EditorUtility.SetDirty(crt);
        }

        if (!profile.TryGet(out PSXEffectSettings psx))
            psx = profile.Add<PSXEffectSettings>(true);
        if (psx != null)
        {
            ConfigurePsx(psx);
            EditorUtility.SetDirty(psx);
        }

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssetIfDirty(profile);
    }

    private static void ConfigurePsx(PSXEffectSettings psx)
    {
        psx.Enabled.value = false;
        psx.ShowInSceneView.value = false;
        psx.AmbientColor.value = Color.black;
        psx.EnablePixelation.value = false;
        psx.EnableLetterbox.value = false;
        psx.PixelResolution.value = new Vector2(480f, 270f);
        psx.EnableColorPrecision.value = false;
        psx.ColorPrecision.value = 48f;
        psx.EnableDither.value = false;
        psx.DitherMode.value = PSXDitherMode.Additive;
        psx.DitherPattern.value = 1;
        psx.DitherDisplayMode.value = PSXDitherDisplayMode.PixelResolutionRelative;
        psx.DitherReferenceRes.value = new Vector2(480f, 270f);
        psx.DitherScale.value = 0.08f;
        psx.DitherThreshold.value = 0.045f;
        psx.EnableColorPalette.value = false;
        psx.EnableFog.value = false;
    }

    private static void Configure(CRTSettings crt)
    {
        crt.Enabled.value = false;
        crt.ShowInSceneView.value = false;

        crt.EnableScreenSettings.value = false;
        crt.ScreenResolution.value = new Vector2(480f, 270f);
        crt.UseMaxFPS.value = false;
        crt.RefreshRate.value = 60;
        crt.DecayRate.value = 1f;
        crt.EnableInterlacedRendering.value = false;

        crt.EnableScreenBend.value = false;
        crt.EnableVignette.value = false;
        crt.EnableScanlines.value = false;

        crt.EnableNoise.value = false;
        crt.NoiseScale.value = 0.24f;
        crt.NoiseRBGOffsetX.value = 0.015f;
        crt.NoiseRBGOffsetY.value = 0.015f;
        crt.NoiseSpeed.value = 0.08f;
        crt.NoiseFade.value = 0.0004f;

        crt.EnableVhs.value = false;
        // VNTG maps this setting in reverse: values near one produce the least smear.
        crt.VhsSmear.value = 0.98f;
        crt.EnableTrackerLine.value = false;
        crt.TrackingJitter.value = 0f;

        crt.EnableGlitch.value = false;
        crt.GlitchChance.value = 0f;
        crt.GlitchLength.value = 0f;

        crt.EnableSignalInterference.value = false;
        crt.InterferenceFrequency.value = 36f;
        crt.InterferenceAmplitude.value = 0.0004f;

        crt.EnableChromaticAberration.value = false;
        crt.ChromaticOffset.value = 0f;
        crt.EnableSubPixels.value = false;
        crt.EnableUnsharp.value = false;
        crt.EnableClampColor.value = false;
        crt.EnableColorAdjustment.value = false;
    }
}

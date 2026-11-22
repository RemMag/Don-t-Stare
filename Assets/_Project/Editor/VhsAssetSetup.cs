using ColbyO.VNTG.CRT;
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
            "The active VNTG CRT volume is set to subtle noise. VNTG scanlines, vignette, glitches, and heavy interference are disabled; the game uses the selected LESED overlays for those layers.",
            "OK");
    }

    private static void EnsureConfigured()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null) return;

        if (!profile.TryGet(out CRTSettings crt))
            crt = profile.Add<CRTSettings>(true);
        if (crt == null) return;

        Configure(crt);
        EditorUtility.SetDirty(crt);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssetIfDirty(profile);
    }

    private static void Configure(CRTSettings crt)
    {
        crt.Enabled.value = true;
        crt.ShowInSceneView.value = false;

        crt.EnableScreenSettings.value = true;
        crt.ScreenResolution.value = new Vector2(480f, 270f);
        crt.UseMaxFPS.value = false;
        crt.RefreshRate.value = 60;
        crt.DecayRate.value = 1f;
        crt.EnableInterlacedRendering.value = false;

        crt.EnableScreenBend.value = false;
        crt.EnableVignette.value = false;
        crt.EnableScanlines.value = false;

        crt.EnableNoise.value = true;
        crt.NoiseScale.value = 0.24f;
        crt.NoiseRBGOffsetX.value = 0.015f;
        crt.NoiseRBGOffsetY.value = 0.015f;
        crt.NoiseSpeed.value = 0.08f;
        crt.NoiseFade.value = 0.008f;

        crt.EnableVhs.value = true;
        // VNTG maps this setting in reverse: values near one produce the least smear.
        crt.VhsSmear.value = 0.98f;
        crt.EnableTrackerLine.value = false;
        crt.TrackingJitter.value = 0f;

        crt.EnableGlitch.value = false;
        crt.GlitchChance.value = 0f;
        crt.GlitchLength.value = 0f;

        crt.EnableSignalInterference.value = true;
        crt.InterferenceFrequency.value = 36f;
        crt.InterferenceAmplitude.value = 0.004f;

        crt.EnableChromaticAberration.value = false;
        crt.ChromaticOffset.value = 0f;
        crt.EnableSubPixels.value = false;
        crt.EnableUnsharp.value = false;
        crt.EnableClampColor.value = false;
        crt.EnableColorAdjustment.value = false;
    }
}

using UnityEngine;

/// <summary>
/// Single source of truth for the game's sci-fi optics laboratory art bible colors.
/// </summary>
public static class Palette
{
    // Environment & Architecture
    public static readonly Color FloorGunmetal = Hex("#2A303C");
    public static readonly Color WallSlate = Hex("#3B4454");
    public static readonly Color PlatformTeal = Hex("#1F3A4B");
    public static readonly Color ShadowAbyss = Hex("#0F172A");

    // Lighting
    public static readonly Color KeyLightCool = Hex("#DCEBFA");
    public static readonly Color AmbientSky = Hex("#4B6484");
    public static readonly Color AmbientEquator = Hex("#283447");
    public static readonly Color AmbientGround = Hex("#171C26");

    // UI Surface & Text
    public static readonly Color PanelBackdrop = new Color(0.059f, 0.090f, 0.165f, 0.88f);
    public static readonly Color PanelCard = new Color(0.118f, 0.161f, 0.231f, 0.94f);
    public static readonly Color PanelBorder = Hex("#334155");
    public static readonly Color TextPrimary = Hex("#F8FAFC");
    public static readonly Color TextSecondary = Hex("#94A3B8");

    // Semantic & Accents
    public static readonly Color AccentCyan = Hex("#38BDF8");
    public static readonly Color AccentAmber = Hex("#F59E0B");
    public static readonly Color SuccessEmerald = Hex("#22C55E");
    public static readonly Color DangerRed = Hex("#EF4444");
    public static readonly Color HazardUV = Hex("#A855F7");
    public static readonly Color HazardXR = Hex("#67E8F9");

    // Beam Colors
    public static readonly Color BeamWhite = Hex("#F8FAFC");
    public static readonly Color BeamRed = Hex("#FF3B30");
    public static readonly Color BeamGreen = Hex("#22E55E");
    public static readonly Color BeamBlue = Hex("#3B82F6");
    public static readonly Color BeamViolet = Hex("#8B5CF6");
    public static readonly Color BeamUV = Hex("#9333EA");
    public static readonly Color BeamXR = Hex("#A5F3FC");

    public static Color GetBeamColor(LightFrequency freq)
    {
        switch (freq)
        {
            case LightFrequency.White: return BeamWhite;
            case LightFrequency.Red: return BeamRed;
            case LightFrequency.Green: return BeamGreen;
            case LightFrequency.Blue: return BeamBlue;
            case LightFrequency.Violet: return BeamViolet;
            case LightFrequency.UV: return BeamUV;
            case LightFrequency.XR: return BeamXR;
            default: return BeamWhite;
        }
    }

    public static Color GetComponentBadgeColor(OpticalComponentType type)
    {
        switch (type)
        {
            case OpticalComponentType.FlatMirror: return AccentCyan;
            case OpticalComponentType.SphericalMirror: return Hex("#7DD3FC");
            case OpticalComponentType.Prism: return AccentAmber;
            case OpticalComponentType.Lens: return Hex("#34D399");
            case OpticalComponentType.RedFilter: return BeamRed;
            case OpticalComponentType.GreenFilter: return BeamGreen;
            case OpticalComponentType.BlueFilter: return BeamBlue;
            case OpticalComponentType.VioletFilter: return BeamViolet;
            case OpticalComponentType.UVFilter: return BeamUV;
            default: return AccentCyan;
        }
    }

    public static Color Hex(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
            return c;
        return Color.white;
    }
}

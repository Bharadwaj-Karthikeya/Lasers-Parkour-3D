using UnityEngine;

public enum LightFrequency
{
    White,
    Red,
    Green,
    Blue,
    Violet,
    UV,
    XR
}

public enum OpticalComponentType
{
    FlatMirror,
    SphericalMirror,
    Prism,
    Lens,
    RedFilter,
    GreenFilter,
    BlueFilter,
    VioletFilter,
    UVFilter
}

public enum LevelState
{
    Playing,
    Charging,
    Paused,
    Completed,
    Failed
}

public enum RadiationType
{
    None,
    UV,
    XR
}

public static class OpticalTypeExtensions
{
    public static string GetDisplayName(this OpticalComponentType type)
    {
        switch (type)
        {
            case OpticalComponentType.FlatMirror: return "Flat Mirror";
            case OpticalComponentType.SphericalMirror: return "Spherical Mirror";
            case OpticalComponentType.Prism: return "Prism";
            case OpticalComponentType.Lens: return "Convex Lens";
            case OpticalComponentType.RedFilter: return "Red Filter";
            case OpticalComponentType.GreenFilter: return "Green Filter";
            case OpticalComponentType.BlueFilter: return "Blue Filter";
            case OpticalComponentType.VioletFilter: return "Violet Filter";
            case OpticalComponentType.UVFilter: return "UV Filter";
            default: return type.ToString();
        }
    }

    public static string GetShortLabel(this OpticalComponentType type)
    {
        switch (type)
        {
            case OpticalComponentType.FlatMirror: return "Flat\nMirror";
            case OpticalComponentType.SphericalMirror: return "Sphere\nMirror";
            case OpticalComponentType.Prism: return "Prism";
            case OpticalComponentType.Lens: return "Convex\nLens";
            case OpticalComponentType.RedFilter: return "Red\nFilter";
            case OpticalComponentType.GreenFilter: return "Green\nFilter";
            case OpticalComponentType.BlueFilter: return "Blue\nFilter";
            case OpticalComponentType.VioletFilter: return "Violet\nFilter";
            case OpticalComponentType.UVFilter: return "UV\nFilter";
            default: return type.ToString();
        }
    }

    public static string GetPrefabResourceName(this OpticalComponentType type)
    {
        switch (type)
        {
            case OpticalComponentType.FlatMirror: return "Mirror Flat";
            case OpticalComponentType.SphericalMirror: return "Mirror Spherical";
            case OpticalComponentType.Prism: return "Prism";
            case OpticalComponentType.Lens: return "Lens";
            case OpticalComponentType.RedFilter: return "Filter - Red";
            case OpticalComponentType.GreenFilter: return "Filter - Green";
            case OpticalComponentType.BlueFilter: return "Filter - Blue";
            case OpticalComponentType.VioletFilter: return "Filter - Violet";
            case OpticalComponentType.UVFilter: return "Filter - UV";
            default: return type.ToString();
        }
    }

    public static string GetFrequencyDisplayName(this LightFrequency freq)
    {
        switch (freq)
        {
            case LightFrequency.White: return "White";
            case LightFrequency.Red: return "Red";
            case LightFrequency.Green: return "Green";
            case LightFrequency.Blue: return "Blue";
            case LightFrequency.Violet: return "Violet";
            case LightFrequency.UV: return "UV (Ultraviolet)";
            case LightFrequency.XR: return "XR (X-Ray)";
            default: return freq.ToString();
        }
    }
}

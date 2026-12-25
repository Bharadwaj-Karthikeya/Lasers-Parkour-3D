using UnityEngine;

public struct LevelMetadata
{
    public int Number;
    public string SceneName;
    public string Title;
    public string Objective;
    public string Concepts;

    public LevelMetadata(int number, string sceneName, string title, string objective, string concepts)
    {
        Number = number;
        SceneName = sceneName;
        Title = title;
        Objective = objective;
        Concepts = concepts;
    }
}

public static class LevelProgress
{
    private const string UnlockedLevelKey = "UnlockedLevel";
    public const int TotalLevels = 7;

    public static readonly LevelMetadata[] Levels = new LevelMetadata[]
    {
        new LevelMetadata(
            1,
            "Level 1",
            "First Reflection",
            "Parkour to collect a Flat Mirror, place it on a flat surface, and reflect the White beam onto the plant.",
            "Flat Mirror • Parkour Basics"
        ),
        new LevelMetadata(
            2,
            "Level 2",
            "Curved Angles",
            "Climb the platforms to gather Mirrors and route the elevated Red laser to the upper target plant.",
            "Spherical Mirror • Flat Mirror • Verticality"
        ),
        new LevelMetadata(
            3,
            "Level 3",
            "Spectrum Split",
            "Use the Prism to split White light into Red and Green beams to illuminate both target plants.",
            "Prism Dispersion • Multi-Target"
        ),
        new LevelMetadata(
            4,
            "Level 4",
            "Selective Spectrum",
            "Filter White beams using Red and Blue Filters so each plant receives its matching wavelength.",
            "Color Filters • Selective Transmission"
        ),
        new LevelMetadata(
            5,
            "Level 5",
            "Focal Point",
            "Pass the filtered Green beam through a Convex Lens to focus it onto the high-balcony plant.",
            "Convex Lens • Green Filter • Focusing"
        ),
        new LevelMetadata(
            6,
            "Level 6",
            "Invisible Threat",
            "Avoid standing in the hazardous UV beam! Parkour across platforms and route UV light to the plant.",
            "UV Radiation Hazard • UV Filter • Mirrors"
        ),
        new LevelMetadata(
            7,
            "Level 7",
            "Ionizing Finale",
            "Evade the lethal X-Ray beam while combining Prism, Lens, Violet Filter, and Mirrors for both plants.",
            "X-Ray Hazard • Full Optical Combination"
        )
    };

    public static int GetUnlockedLevel()
    {
        int unlocked = PlayerPrefs.GetInt(UnlockedLevelKey, 1);
        return Mathf.Clamp(unlocked, 1, TotalLevels);
    }

    public static void UnlockLevel(int levelNumber)
    {
        int current = GetUnlockedLevel();
        int clamped = Mathf.Clamp(levelNumber, 1, TotalLevels);
        if (clamped > current)
        {
            PlayerPrefs.SetInt(UnlockedLevelKey, clamped);
            PlayerPrefs.Save();
        }
    }

    public static bool IsLevelUnlocked(int levelNumber)
    {
        return levelNumber <= GetUnlockedLevel();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.SetInt(UnlockedLevelKey, 1);
        PlayerPrefs.Save();
    }

    public static LevelMetadata GetMetadata(int levelNumber)
    {
        int idx = Mathf.Clamp(levelNumber - 1, 0, Levels.Length - 1);
        return Levels[idx];
    }

    public static int GetLevelNumberFromSceneName(string sceneName)
    {
        for (int i = 0; i < Levels.Length; i++)
        {
            if (Levels[i].SceneName == sceneName)
                return Levels[i].Number;
        }
        return 1;
    }
}

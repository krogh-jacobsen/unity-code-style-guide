namespace UnityStarter.CoreSystems
{
    /// <summary>How the game window is presented.</summary>
    public enum WindowMode
    {
        Fullscreen,
        Borderless,
        Windowed
    }

    /// <summary>Texture detail shown to the player: Low and Medium drop two and one mip levels; High is full resolution.</summary>
    public enum TextureQuality
    {
        Low,
        Medium,
        High
    }

    /// <summary>Mirror of <see cref="UnityEngine.AnisotropicFiltering"/> as a settings option.</summary>
    public enum AnisotropicMode
    {
        Disable,
        Enable,
        ForceEnable
    }
}

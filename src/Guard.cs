namespace Trysac.UnitySceneValidator;

/// <summary>Argument checks that compile for both targets.</summary>
internal static class Guard
{
    /// <summary>Throws when a required argument is null.</summary>
    /// <param name="value">The argument.</param>
    /// <param name="name">The argument name.</param>
    public static void NotNull(object? value, string name)
    {
        if (value is null)
        {
            throw new ArgumentNullException(name);
        }
    }

    /// <summary>Throws when a required text argument is null or empty.</summary>
    /// <param name="value">The argument.</param>
    /// <param name="name">The argument name.</param>
    public static void NotNullOrEmpty(string? value, string name)
    {
        NotNull(value, name);
        if (value!.Length == 0)
        {
            throw new ArgumentException("The value cannot be an empty string.", name);
        }
    }
}

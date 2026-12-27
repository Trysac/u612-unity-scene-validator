namespace Trysac.UnitySceneValidator;

/// <summary>A custom validation rule that can inspect each GameObject.</summary>
public interface ISceneRule
{
    /// <summary>Validates a GameObject and returns any findings.</summary>
    /// <param name="gameObject">The GameObject to validate.</param>
    /// <returns>A collection of findings; may be empty.</returns>
    IEnumerable<Finding> Validate(GameObjectInfo gameObject);
}

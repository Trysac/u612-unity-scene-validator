namespace Trysac.UnitySceneValidator.Command;

/// <summary>Entry point of the <c>unity-scene-validator</c> command.</summary>
internal static class Program
{
    /// <summary>Runs the command; the logic lives in <see cref="ToolRunner"/>.</summary>
    /// <param name="args">Command line arguments.</param>
    /// <returns>The process exit code.</returns>
    private static int Main(string[] args)
    {
        // A redirected Windows console would otherwise use its own code page and break the JSON output.
        Console.OutputEncoding = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        return ToolRunner.Run(args, Console.Out, Console.Error, () => DateTimeOffset.UtcNow);
    }
}

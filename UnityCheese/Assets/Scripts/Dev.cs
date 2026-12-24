/// Words on the command line that steer tests (-level, -openall, -autotest ...). A store build does not listen: other apps can send them.
public static class Dev
{
    public static string[] Args => AdBuild.Test ? System.Environment.GetCommandLineArgs() : System.Array.Empty<string>();
}

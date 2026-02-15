namespace PrijimackyApp;

public static class Constants
{
    public const string DatabaseFilename = "prijimacky.db3";

    public static string DatabasePath =>
        Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename);
}

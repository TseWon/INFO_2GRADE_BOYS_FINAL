public static class InstallProjectNull
{
    public static string Run()
    {
        ProjectNullMonsterSceneInstaller.Install();
        return "PROJECT_NULL_INSTALLED";
    }
}

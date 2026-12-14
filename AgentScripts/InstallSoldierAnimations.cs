public static class InstallSoldierAnimations
{
    public static string Run()
    {
        CompanionSoldierAnimationInstaller.Install();
        return "SOLDIER_ANIMATIONS_INSTALLED";
    }
}

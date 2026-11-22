public static class GameFeel
{
    public static void Impact(float hitstop, float shake)
    {
        if (hitstop > 0f)
        {
            TimeManager.Instance.Hitstop(hitstop);
        }

        if (shake > 0f)
        {
            ScreenShake.Instance.Shake(shake);
        }
    }
}

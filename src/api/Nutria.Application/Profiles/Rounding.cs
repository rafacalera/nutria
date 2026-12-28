namespace Nutria.Application.Profiles;

internal static class Rounding
{
    public static int ToNearestInt(this decimal value) =>
        (int)Math.Round(value, MidpointRounding.AwayFromZero);
}

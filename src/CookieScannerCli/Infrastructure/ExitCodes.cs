namespace CookieScannerCli.Infrastructure;

public static class ExitCodes
{
    public const int Success = 0;
    public const int GenericError = 1;
    public const int InputError = 2;
    public const int DependencyError = 4;
}

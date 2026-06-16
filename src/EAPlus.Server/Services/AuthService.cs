namespace EAPlus.Server.Services;

public static class AuthService
{
    private const string SenhaAdmin = "admin123";

    public static bool Validar(string senha) => senha == SenhaAdmin;
}

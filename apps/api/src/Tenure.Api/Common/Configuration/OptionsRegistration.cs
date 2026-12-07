namespace Tenure.Api.Common.Configuration;

public static class OptionsRegistration
{
    /// <summary>
    /// Binds every <c>Tenure:*</c> section with start-up validation (05-architecture.md API-46).
    /// Console commands pass <paramref name="validateOnStart"/> false: they skip the web-only
    /// validation (API-02).
    /// </summary>
    public static IServiceCollection AddTenureOptions(
        this IServiceCollection services,
        bool validateOnStart
    )
    {
        Bind<DatabaseOptions>(services, DatabaseOptions.Section, validateOnStart);
        Bind<TenureOptions>(services, TenureOptions.Section, validateOnStart);
        Bind<SetupOptions>(services, SetupOptions.Section, validateOnStart);
        Bind<DemoOptions>(services, DemoOptions.Section, validateOnStart);
        Bind<EmailOptions>(services, EmailOptions.Section, validateOnStart);
        Bind<StorageOptions>(services, StorageOptions.Section, validateOnStart);
        Bind<ApiReferenceOptions>(services, ApiReferenceOptions.Section, validateOnStart);
        Bind<HttpOptions>(services, HttpOptions.Section, validateOnStart);
        return services;
    }

    private static void Bind<T>(IServiceCollection services, string section, bool validateOnStart)
        where T : class
    {
        var builder = services.AddOptions<T>().BindConfiguration(section).ValidateDataAnnotations();
        if (validateOnStart)
        {
            builder.ValidateOnStart();
        }
    }
}

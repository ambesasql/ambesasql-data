using Microsoft.Extensions.DependencyInjection;

namespace AmbesaSql.Data;

/// <summary>
/// Registers the provider in the dependency injection: the <see cref="AmbesaSqlDataSource"/>
/// of the connection string as a singleton, also as <see cref="DbDataSource"/>, and one closed <see cref="AmbesaSqlConnection"/> per scope,
/// also as <see cref="DbConnection"/>, which the scope disposes. The string is read here: a wrong one is InvalidConnectionStringException.
/// Without Host, the connections are of the engine the application registered with AddAmbesaSql.
/// </summary>
public static class AmbesaSqlDataSourceRegistration
{
    public static IServiceCollection AddAmbesaSqlDataSource(this IServiceCollection services, string connectionString)
    {
        AmbesaSqlDataSource.Create(connectionString);
        services.AddSingleton(provider => AmbesaSqlDataSource.Create(connectionString, provider));
        services.AddSingleton<DbDataSource>(provider => provider.GetRequiredService<AmbesaSqlDataSource>());
        services.AddScoped(provider => provider.GetRequiredService<AmbesaSqlDataSource>().CreateConnection());
        services.AddScoped<DbConnection>(provider => provider.GetRequiredService<AmbesaSqlConnection>());
        return services;
    }
}

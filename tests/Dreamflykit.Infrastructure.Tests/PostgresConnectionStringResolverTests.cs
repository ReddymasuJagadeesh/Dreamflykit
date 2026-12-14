using Dreamflykit.Infrastructure.DependencyInjection;
using Dreamflykit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Dreamflykit.Tests;

public sealed class PostgresConnectionStringResolverTests
{
    [Fact]
    public void Resolve_RenderExternalUri_ParsesHostPortDatabaseCredentialsAndRequiresSsl()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "postgresql://dreamfly_user:StrongPass123@dpg-ctxyz123-a.oregon-postgres.render.com/dreamflykit_prod"
            })
            .Build();

        var resolved = PostgresConnectionStringResolver.Resolve(config);
        var builder = new NpgsqlConnectionStringBuilder(resolved.ConnectionString);

        Assert.Equal("ConnectionStrings:DefaultConnection", resolved.SourceKey);
        Assert.Equal("dpg-ctxyz123-a.oregon-postgres.render.com", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("dreamflykit_prod", builder.Database);
        Assert.Equal("dreamfly_user", builder.Username);
        Assert.Equal("StrongPass123", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
        Assert.True(builder.Pooling);
        Assert.Equal(30, builder.Timeout);
    }

    [Fact]
    public void Resolve_RenderInternalUriWithQuotedValue_DefaultsPort5432AndPreferSsl()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "  \"postgres://render_usr:p%40ss%2Fword%2B1@dpg-internal-a/dreamfly_db\"  "
            })
            .Build();

        var resolved = PostgresConnectionStringResolver.Resolve(config);
        var builder = new NpgsqlConnectionStringBuilder(resolved.ConnectionString);

        Assert.Equal("dpg-internal-a", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("dreamfly_db", builder.Database);
        Assert.Equal("render_usr", builder.Username);
        Assert.Equal("p@ss/word+1", builder.Password);
        Assert.Equal(SslMode.Prefer, builder.SslMode);
    }

    [Fact]
    public void Resolve_UriWithExplicitQueryParameters_HonorsSslModePortTimeoutAndPooling()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "postgresql://dbuser:secret@db.example.com:6432/appdb?sslmode=verify-full&pooling=false&timeout=45&application_name=dreamflykit"
            })
            .Build();

        var resolved = PostgresConnectionStringResolver.Resolve(config);
        var builder = new NpgsqlConnectionStringBuilder(resolved.ConnectionString);

        Assert.Equal("db.example.com", builder.Host);
        Assert.Equal(6432, builder.Port);
        Assert.Equal("appdb", builder.Database);
        Assert.Equal(SslMode.VerifyFull, builder.SslMode);
        Assert.False(builder.Pooling);
        Assert.Equal(45, builder.Timeout);
        Assert.Equal("dreamflykit", builder.ApplicationName);
    }

    [Fact]
    public void Resolve_FallsBackToDatabaseUrl_WhenDefaultConnectionIsUnset()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DATABASE_URL"] = "postgresql://paas_user:paas_pass@dpg-123-a.singapore-postgres.render.com/paas_db"
            })
            .Build();

        var resolved = PostgresConnectionStringResolver.Resolve(config);
        var builder = new NpgsqlConnectionStringBuilder(resolved.ConnectionString);

        Assert.Equal("DATABASE_URL", resolved.SourceKey);
        Assert.Equal("dpg-123-a.singapore-postgres.render.com", builder.Host);
        Assert.Equal("paas_db", builder.Database);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void Resolve_StandardAdoNetKeyValue_PreservesExplicitSettingsAndHandlesLegacyTrustKeyword()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=dpg-xyz-a.oregon-postgres.render.com;Port=5432;Database=dreamflykit;Username=dfk_user;Password=secret123;Trust Server Certificate=true"
            })
            .Build();

        var resolved = PostgresConnectionStringResolver.Resolve(config);
        var builder = new NpgsqlConnectionStringBuilder(resolved.ConnectionString);

        Assert.Equal("dpg-xyz-a.oregon-postgres.render.com", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("dreamflykit", builder.Database);
        Assert.Equal("dfk_user", builder.Username);
        Assert.Equal("secret123", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void Resolve_MissingConnectionString_ThrowsHelpfulActionableException()
    {
        var config = new ConfigurationBuilder().Build();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            PostgresConnectionStringResolver.Resolve(config));

        Assert.Contains("ConnectionStrings__DefaultConnection", ex.Message);
        Assert.Contains("DATABASE_URL", ex.Message);
    }

    [Fact]
    public void ToRedactedSummary_NeverExposesPassword()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "postgresql://admin_user:TopSecretPassword99!@dpg-abc-a.oregon-postgres.render.com/dreamflykit"
            })
            .Build();

        var resolved = PostgresConnectionStringResolver.Resolve(config);
        var summary = PostgresConnectionStringResolver.ToRedactedSummary(resolved);

        Assert.DoesNotContain("TopSecretPassword99!", summary);
        Assert.Contains("dpg-abc-a.oregon-postgres.render.com", summary);
        Assert.Contains("dreamflykit", summary);
        Assert.Contains("Require", summary);
    }

    [Fact]
    public void AddInfrastructure_WithRenderPostgresUriAndRedisUri_RegistersDbContextWithoutThrowing()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "postgresql://render_user:render_pass@dpg-demo-a.oregon-postgres.render.com/dreamflykit",
                ["ConnectionStrings:Redis"] = "rediss://default:redis_secret@red-demo.oregon-redis.render.com:6379"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(config);

        using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DreamflykitDbContext>();

        Assert.NotNull(db);
        Assert.True(db.Database.IsNpgsql());
    }
}

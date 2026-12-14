using Dreamflykit.Application.Health;
using Dreamflykit.Infrastructure.Persistence;

namespace Dreamflykit.Infrastructure.Health;

public sealed class DatabaseHealthProbe : IDatabaseHealthProbe
{
    private readonly DreamflykitDbContext _dbContext;

    public DatabaseHealthProbe(DreamflykitDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default)
        => _dbContext.Database.CanConnectAsync(cancellationToken);
}

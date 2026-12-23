namespace ElRoso.Commons.Tests
{
    using ElRoso.Providers.SQL;
    using Microsoft.AspNetCore.Http;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Caching.Memory;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.Logging.Abstractions;

    public class CacheKeyTests
    {
        [Fact]
        public void KeyNameCache_ForEntitiesWithTheSameName_IsDistinct()
        {
            using var context = new TestDbContext(new DbContextOptionsBuilder<TestDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var configuration = new ConfigurationBuilder().Build();
            var accessor = new HttpContextAccessor();
            var first = new ElRosoRepositoryBase<TestEntity>(context, configuration, accessor, NullLogger.Instance, cache);
            var second = new ElRosoRepositoryBase<Other.TestEntity>(context, configuration, accessor, NullLogger.Instance, cache);

            Assert.NotEqual(first.KeyNameCache, second.KeyNameCache);
        }
    }
}

namespace ElRoso.Commons.Tests.Other
{
    internal class TestEntity : ElRoso.Domains.Entities.SQL.BaseEntity
    {
    }
}

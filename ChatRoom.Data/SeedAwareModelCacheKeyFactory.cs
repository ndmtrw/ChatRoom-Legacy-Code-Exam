using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ChatRoom.Data
{
    public class SeedAwareModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime)
            => context is ApplicationDbContext applicationContext
                ? (context.GetType(), applicationContext.SeedDb, designTime)
                : (object)(context.GetType(), designTime);
    }
}

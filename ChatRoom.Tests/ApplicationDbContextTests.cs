using System;
using System.Linq;

using ChatRoom.Data;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ApplicationDbContextTests
    {
        private static DbContextOptions<ApplicationDbContext> CreateOptions()
            => new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"ChatRoom-ModelCache-{Guid.NewGuid()}")
                .Options;

        [Test]
        public void Test_SeededAndUnseededContexts_UseSeparateModels()
        {
            using ApplicationDbContext unseeded = new ApplicationDbContext(CreateOptions(), false);
            unseeded.Database.EnsureCreated();

            using ApplicationDbContext seeded = new ApplicationDbContext(CreateOptions(), true);
            seeded.Database.EnsureCreated();

            Assert.Multiple(() =>
            {
                Assert.That(unseeded.Users.Count(), Is.Zero);
                Assert.That(seeded.Users.Select(u => u.UserName).OrderBy(n => n).ToList(), Is.EqualTo(new[] { "guest", "guest2", "maria" }));
                Assert.That(seeded.ChatRooms.Count(), Is.EqualTo(2));
            });
        }

        [Test]
        public void Test_SeedData_IsDeterministic()
        {
            ModelBuilder first = new ModelBuilder();
            ModelBuilder second = new ModelBuilder();
            ChatRoomSeed.SeedDatabase(first);
            ChatRoomSeed.SeedDatabase(second);

            string Describe(ModelBuilder builder) => string.Join(";", builder.Model
                .FindEntityType(typeof(ChatUser))!
                .GetSeedData()
                .Select(data => string.Join(",", data.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}"))));

            Assert.That(Describe(first), Is.EqualTo(Describe(second)));
        }
    }
}

using System;

using ChatRoom.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Tests.Common
{
    public class TestDb
    {
        private readonly string uniqueDbName;

        public TestDb()
        {
            this.uniqueDbName = $"ChatRoom-TestDb-{Guid.NewGuid()}";
            this.SeedDatabase();
        }

        public ChatUser GuestUser { get; private set; } = null!;

        public ChatUser GuestUserTwo { get; private set; } = null!;

        public ChatUser UserMaria { get; private set; } = null!;

        public Data.ChatRoom LondonChatRoom { get; private set; } = null!;

        public Data.ChatRoom UniChatRoom { get; private set; } = null!;

        public ApplicationDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

            optionsBuilder.UseInMemoryDatabase(this.uniqueDbName);

            return new ApplicationDbContext(optionsBuilder.Options, false);
        }

        private void SeedDatabase()
        {
            using ApplicationDbContext dbContext = this.CreateDbContext();
            PasswordHasher<ChatUser> hasher = new PasswordHasher<ChatUser>();
            UpperInvariantLookupNormalizer normalizer = new UpperInvariantLookupNormalizer();
            string suffix = DateTime.Now.Ticks.ToString().Substring(10);

            this.GuestUser = CreateUser($"guest{suffix}", "guest@mail.com");
            this.GuestUserTwo = CreateUser($"guestTwo{suffix}", "guestTwo@mail.com");
            this.UserMaria = CreateUser($"Maria{suffix}", "maria@mail.com");

            this.LondonChatRoom = new Data.ChatRoom
            {
                Id = 1,
                Name = "Our Journey to London",
                OwnerId = this.GuestUser.Id,
            };
            dbContext.Add(this.LondonChatRoom);

            this.UniChatRoom = new Data.ChatRoom
            {
                Id = 2,
                Name = "Informatics University Group",
                OwnerId = this.GuestUserTwo.Id,
            };
            dbContext.Add(this.UniChatRoom);

            dbContext.AddRange(new ChatRoomUser
            {
                ChatRoomId = this.LondonChatRoom.Id,
                ChatUserId = this.GuestUser.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.LondonChatRoom.Id,
                ChatUserId = this.GuestUserTwo.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.UniChatRoom.Id,
                ChatUserId = this.GuestUser.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.UniChatRoom.Id,
                ChatUserId = this.GuestUserTwo.Id,
            });

            dbContext.SaveChanges();

            ChatUser CreateUser(string userName, string email)
            {
                ChatUser user = new ChatUser
                {
                    UserName = userName,
                    NormalizedUserName = normalizer.NormalizeName(userName),
                    Email = email,
                    NormalizedEmail = normalizer.NormalizeEmail(email),
                    SecurityStamp = Guid.NewGuid().ToString(),
                };
                user.PasswordHash = hasher.HashPassword(user, userName);

                dbContext.Users.Add(user);

                return user;
            }
        }
    }
}

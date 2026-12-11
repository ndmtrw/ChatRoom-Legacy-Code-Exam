using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Data
{
    public class ChatRoomSeed
    {
        public static void SeedDatabase(ModelBuilder builder)
        {
            ChatUser guestUser;
            ChatUser guestTwoUser;
            ChatUser mariaUser;
            ChatRoom londonChatRoom;
            ChatRoom uniChatRoom;

            SeedUsers();
            SeedChatRooms();
            builder.Entity<ChatUser>()
                .HasData(guestUser, guestTwoUser, mariaUser);

            builder
                .Entity<ChatRoom>()
                .HasData(londonChatRoom, uniChatRoom);

            builder
                .Entity<Message>()
                .HasData(new Message
                {
                    Id = 1,
                    Content = "Hello Guest Two",
                    OwnerId = guestUser.Id,
                    ChatRoomId = londonChatRoom.Id
                },
                new Message
                {
                    Id = 2,
                    Content = "Hello Guest!",
                    OwnerId = guestTwoUser.Id,
                    ChatRoomId = londonChatRoom.Id
                },
                new Message
                {
                    Id = 3,
                    Content = "We need to finish building this app!",
                    OwnerId = guestUser.Id,
                    ChatRoomId = uniChatRoom.Id
                });

            builder.Entity<ChatRoomUser>()
                .HasData(new ChatRoomUser
                {
                    ChatRoomId = londonChatRoom.Id,
                    ChatUserId = guestUser.Id,
                },
                new ChatRoomUser
                {
                    ChatRoomId = londonChatRoom.Id,
                    ChatUserId = guestTwoUser.Id,
                },
                new ChatRoomUser
                {
                    ChatRoomId = uniChatRoom.Id,
                    ChatUserId = guestUser.Id,
                },
                new ChatRoomUser
                {
                    ChatRoomId = uniChatRoom.Id,
                    ChatUserId = guestTwoUser.Id,
                });

            void SeedUsers()
            {
                guestUser = new ChatUser
                {
                    Id = "8f6c1a52-3b8e-4d0f-9a51-6e2f0c7d1a01",
                    UserName = "guest",
                    NormalizedUserName = "GUEST",
                    Email = "guest@mail.com",
                    NormalizedEmail = "GUEST@MAIL.COM",
                    PasswordHash = "AQAAAAIAAYagAAAAEOFuyU/VDZWwUlfO6S9NgiqGwoJgLdk16IOZubtJ5VitDfIo/KS9od3jkwqkWtBwNQ==",
                    SecurityStamp = "QY3XK7T2MZP4VN6RB8DW5HJ9CF1LGE0A",
                    ConcurrencyStamp = "4b1d7e2a-9c35-4f60-8a1e-2d7b9c0f3e11",
                };

                guestTwoUser = new ChatUser
                {
                    Id = "c2d4e6f8-1a3b-4c5d-8e7f-9a0b1c2d3e02",
                    UserName = "guest2",
                    NormalizedUserName = "GUEST2",
                    Email = "guest2@mail.com",
                    NormalizedEmail = "GUEST2@MAIL.COM",
                    PasswordHash = "AQAAAAIAAYagAAAAEMUxLVQw1smK+urk3ZiCp9xsnxyjkJlDbcjlcCetrfMqGPGanmk5k80FfIeKmyljRA==",
                    SecurityStamp = "W8N2RD5KQ7HZ3JX6CV9TB4MP1LFS0GYE",
                    ConcurrencyStamp = "7e9a2c4b-6d1f-4e83-b5a0-3c8d1e2f4a22",
                };

                mariaUser = new ChatUser
                {
                    Id = "5e7a9c1b-3d5f-4a7b-9c1d-3e5f7a9b1c03",
                    UserName = "maria",
                    NormalizedUserName = "MARIA",
                    Email = "maria@mail.com",
                    NormalizedEmail = "MARIA@MAIL.COM",
                    PasswordHash = "AQAAAAIAAYagAAAAEJLg8HUdU1DpD3I7NDVOWhUTfJZQY+jhgPK3W5Tlh6f1dYTIejmGccPc0WEnJsdxHw==",
                    SecurityStamp = "T6B3HM9XK2QW7RZ5NC8DV4JP1GLE0FSA",
                    ConcurrencyStamp = "a3c5e7f9-2b4d-4f61-8a3c-5e7f9b1d3f33",
                };
            }

            void SeedChatRooms()
            {
                londonChatRoom = new ChatRoom
                {
                    Id = 1,
                    Name = "Our Journey to London",
                    OwnerId = guestUser.Id,
                };

                uniChatRoom = new ChatRoom
                {
                    Id = 2,
                    Name = "Informatics University Group",
                    OwnerId = guestTwoUser.Id,
                };
            }
        }
    }
}

using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            int londonId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.AddRange(
                new Message { Content = "First message", ChatRoomId = londonId, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second message", ChatRoomId = londonId, OwnerId = this.testDb.GuestUserTwo.Id },
                new Message { Content = "Other room message", ChatRoomId = this.testDb.UniChatRoom.Id, OwnerId = this.testDb.GuestUser.Id });
            await this.dbContext.SaveChangesAsync();

            ChatRoomViewModel details = await this.chatService.GetChatDetailsAsync(londonId, this.testDb.GuestUserTwo.Id);

            Assert.That(details, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(details.Id, Is.EqualTo(londonId));
                Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
                Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First message", "Second message" }));
                Assert.That(details.Messages.Select(m => m.Owner), Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
                Assert.That(details.Members, Is.EquivalentTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            });
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsNullForMissingRoom()
        {
            ChatRoomViewModel details = await this.chatService.GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "Weekend Plans" };
            string ownerId = this.testDb.UserMaria.Id;

            int newRoomId = await this.chatService.SaveChatRoomAsync(model, ownerId);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Data.ChatRoom savedRoom = await verifyContext.ChatRooms.SingleOrDefaultAsync(c => c.Id == newRoomId);
            int roomCount = await verifyContext.ChatRooms.CountAsync();
            var memberIds = await verifyContext.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == newRoomId)
                .Select(cu => cu.ChatUserId)
                .ToListAsync();

            Assert.That(savedRoom, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(roomCount, Is.EqualTo(3));
                Assert.That(savedRoom.Name, Is.EqualTo("Weekend Plans"));
                Assert.That(savedRoom.OwnerId, Is.EqualTo(ownerId));
                Assert.That(memberIds, Is.EqualTo(new[] { ownerId }));
            });
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            int londonId = this.testDb.LondonChatRoom.Id;
            int uniId = this.testDb.UniChatRoom.Id;
            this.dbContext.Messages.AddRange(
                new Message { Content = "London message", ChatRoomId = londonId, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Uni message", ChatRoomId = uniId, OwnerId = this.testDb.GuestUser.Id });
            await this.dbContext.SaveChangesAsync();
            this.dbContext.ChangeTracker.Clear();

            ChatRoomOperationResult deleted = await this.chatService.DeleteChatRoomAsync(londonId, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            bool londonExists = await verifyContext.ChatRooms.AnyAsync(c => c.Id == londonId);
            bool londonHasMembers = await verifyContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == londonId);
            bool londonHasMessages = await verifyContext.Messages.AnyAsync(m => m.ChatRoomId == londonId);
            bool uniExists = await verifyContext.ChatRooms.AnyAsync(c => c.Id == uniId);
            int uniMemberCount = await verifyContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == uniId);
            int uniMessageCount = await verifyContext.Messages.CountAsync(m => m.ChatRoomId == uniId);

            Assert.Multiple(() =>
            {
                Assert.That(deleted, Is.EqualTo(ChatRoomOperationResult.Success));
                Assert.That(londonExists, Is.False);
                Assert.That(londonHasMembers, Is.False);
                Assert.That(londonHasMessages, Is.False);
                Assert.That(uniExists, Is.True);
                Assert.That(uniMemberCount, Is.EqualTo(2));
                Assert.That(uniMessageCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task Test_DeleteChatRoom_ReturnsRoomNotFoundForMissingRoom()
        {
            ChatRoomOperationResult deleted = await this.chatService.DeleteChatRoomAsync(999, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            int roomCount = await verifyContext.ChatRooms.CountAsync();

            Assert.Multiple(() =>
            {
                Assert.That(deleted, Is.EqualTo(ChatRoomOperationResult.RoomNotFound));
                Assert.That(roomCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            int londonId = this.testDb.LondonChatRoom.Id;
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "Our Journey to Paris" };

            ChatRoomOperationResult edited = await this.chatService.EditChatRoomAsync(londonId, model, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Data.ChatRoom room = await verifyContext.ChatRooms.SingleAsync(c => c.Id == londonId);
            Data.ChatRoom otherRoom = await verifyContext.ChatRooms.SingleAsync(c => c.Id == this.testDb.UniChatRoom.Id);
            Assert.Multiple(() =>
            {
                Assert.That(edited, Is.EqualTo(ChatRoomOperationResult.Success));
                Assert.That(room.Name, Is.EqualTo("Our Journey to Paris"));
                Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(otherRoom.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            });
        }

        [Test]
        public async Task Test_EditChatRoom_ReturnsRoomNotFoundForMissingRoom()
        {
            ChatRoomOperationResult edited = await this.chatService.EditChatRoomAsync(999, new ChatRoomFormModel { Name = "Nothing" }, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            bool roomWithNewNameExists = await verifyContext.ChatRooms.AnyAsync(c => c.Name == "Nothing");

            Assert.Multiple(() =>
            {
                Assert.That(edited, Is.EqualTo(ChatRoomOperationResult.RoomNotFound));
                Assert.That(roomWithNewNameExists, Is.False);
            });
        }

        [Test]
        public async Task Test_EditChatRoom_RejectsNonOwner()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            ChatRoomOperationResult edited = await this.chatService
                .EditChatRoomAsync(londonId, new ChatRoomFormModel { Name = "Hijacked" }, this.testDb.GuestUserTwo.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            string name = await verifyContext.ChatRooms.Where(c => c.Id == londonId).Select(c => c.Name).SingleAsync();

            Assert.Multiple(() =>
            {
                Assert.That(edited, Is.EqualTo(ChatRoomOperationResult.Forbidden));
                Assert.That(name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            });
        }

        [Test]
        public async Task Test_DeleteChatRoom_RejectsNonOwner()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            ChatRoomOperationResult deleted = await this.chatService.DeleteChatRoomAsync(londonId, this.testDb.GuestUserTwo.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            bool londonExists = await verifyContext.ChatRooms.AnyAsync(c => c.Id == londonId);
            int londonMemberCount = await verifyContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == londonId);

            Assert.Multiple(() =>
            {
                Assert.That(deleted, Is.EqualTo(ChatRoomOperationResult.Forbidden));
                Assert.That(londonExists, Is.True);
                Assert.That(londonMemberCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsRoomWithOwnerName()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);
            ChatRoomModel missing = await this.chatService.GetChatRoomAsync(999);

            Assert.That(room, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(room.Id, Is.EqualTo(this.testDb.UniChatRoom.Id));
                Assert.That(room.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
                Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
                Assert.That(missing, Is.Null);
            });
        }

        [Test]
        public async Task Test_GetChatRoomForm_ReturnsCurrentName()
        {
            ChatRoomFormModel form = await this.chatService.GetChatRoomFormAsync(this.testDb.LondonChatRoom.Id);
            ChatRoomFormModel missing = await this.chatService.GetChatRoomFormAsync(999);

            Assert.Multiple(() =>
            {
                Assert.That(form?.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(missing, Is.Null);
            });
        }

        [Test]
        public async Task Test_ExistsIsMemberIsOwner_ReturnCorrectValues()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            bool londonExists = await this.chatService.ExistsAsync(londonId);
            bool missingExists = await this.chatService.ExistsAsync(999);
            bool guestTwoIsMember = await this.chatService.IsMemberAsync(londonId, this.testDb.GuestUserTwo.Id);
            bool mariaIsMember = await this.chatService.IsMemberAsync(londonId, this.testDb.UserMaria.Id);
            bool guestIsOwner = await this.chatService.IsOwnerAsync(londonId, this.testDb.GuestUser.Id);
            bool guestTwoIsOwner = await this.chatService.IsOwnerAsync(londonId, this.testDb.GuestUserTwo.Id);
            bool ownsMissingRoom = await this.chatService.IsOwnerAsync(999, this.testDb.GuestUser.Id);

            Assert.Multiple(() =>
            {
                Assert.That(londonExists, Is.True);
                Assert.That(missingExists, Is.False);
                Assert.That(guestTwoIsMember, Is.True);
                Assert.That(mariaIsMember, Is.False);
                Assert.That(guestIsOwner, Is.True);
                Assert.That(guestTwoIsOwner, Is.False);
                Assert.That(ownsMissingRoom, Is.False);
            });
        }
    }
}

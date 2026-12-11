using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            int londonId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUserTwo.Id;
            MessageFormModel model = new MessageFormModel { NewMessage = "See you at the airport!" };

            ChatRoomOperationResult result = await this.messageService.SaveMessageAsync(londonId, ownerId, model);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Message saved = await verifyContext.Messages.SingleOrDefaultAsync();

            Assert.That(saved, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(ChatRoomOperationResult.Success));
                Assert.That(saved.Content, Is.EqualTo("See you at the airport!"));
                Assert.That(saved.ChatRoomId, Is.EqualTo(londonId));
                Assert.That(saved.OwnerId, Is.EqualTo(ownerId));
            });
        }

        [Test]
        public async Task Test_SaveComment_RejectsNonMember()
        {
            MessageFormModel model = new MessageFormModel { NewMessage = "Let me in" };

            ChatRoomOperationResult result = await this.messageService
                .SaveMessageAsync(this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, model);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            int messageCount = await verifyContext.Messages.CountAsync();

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(ChatRoomOperationResult.Forbidden));
                Assert.That(messageCount, Is.Zero);
            });
        }

        [Test]
        public async Task Test_SaveComment_RejectsMissingRoom()
        {
            MessageFormModel model = new MessageFormModel { NewMessage = "Nowhere" };

            ChatRoomOperationResult result = await this.messageService
                .SaveMessageAsync(999, this.testDb.GuestUser.Id, model);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            int messageCount = await verifyContext.Messages.CountAsync();

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(ChatRoomOperationResult.RoomNotFound));
                Assert.That(messageCount, Is.Zero);
            });
        }
    }
}

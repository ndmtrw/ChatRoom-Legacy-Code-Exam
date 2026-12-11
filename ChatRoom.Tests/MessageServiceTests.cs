using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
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

            int messageId = await this.messageService.SaveMessageAsync(londonId, ownerId, model);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Message saved = await verifyContext.Messages.SingleOrDefaultAsync(m => m.Id == messageId);
            int messageCount = await verifyContext.Messages.CountAsync();

            Assert.That(saved, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(messageCount, Is.EqualTo(1));
                Assert.That(saved.Content, Is.EqualTo("See you at the airport!"));
                Assert.That(saved.ChatRoomId, Is.EqualTo(londonId));
                Assert.That(saved.OwnerId, Is.EqualTo(ownerId));
            });
        }
    }
}

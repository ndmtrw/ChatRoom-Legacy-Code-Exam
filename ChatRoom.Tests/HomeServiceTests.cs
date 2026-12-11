using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Home;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class HomeServiceTests : UnitTestsBase
    {
        private IHomeService homeService;

        [SetUp]
        public void SetUp()
        {
            this.homeService = new HomeService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsCorrectChatRooms()
        {
            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.GuestUser.Id);

            Assert.That(model.ChatRooms, Has.Count.EqualTo(2));
            Assert.Multiple(() =>
            {
                Assert.That(model.ChatRooms.Select(c => c.Id), Is.EqualTo(new[] { this.testDb.LondonChatRoom.Id, this.testDb.UniChatRoom.Id }));
                Assert.That(model.ChatRooms.Select(c => c.Name), Is.EqualTo(new[] { this.testDb.LondonChatRoom.Name, this.testDb.UniChatRoom.Name }));
                Assert.That(model.ChatRooms.Select(c => c.Owner), Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            });
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsOnlyRoomsWhereUserIsMember()
        {
            HomeViewModel beforeJoining = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            this.dbContext.ChatRoomsUsers.Add(new ChatRoomUser
            {
                ChatRoomId = this.testDb.UniChatRoom.Id,
                ChatUserId = this.testDb.UserMaria.Id,
            });
            await this.dbContext.SaveChangesAsync();

            HomeViewModel afterJoining = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            Assert.Multiple(() =>
            {
                Assert.That(beforeJoining.ChatRooms, Is.Empty);
                Assert.That(afterJoining.ChatRooms.Select(c => c.Id), Is.EqualTo(new[] { this.testDb.UniChatRoom.Id }));
            });
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsEmptyListForUnknownUser()
        {
            HomeViewModel model = await this.homeService.GetUserRoomsAsync("missing-user-id");

            Assert.That(model.ChatRooms, Is.Empty);
        }
    }
}

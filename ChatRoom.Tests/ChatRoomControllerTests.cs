using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;
using ChatRoom.WebApp.Controllers;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

using Moq;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatRoomControllerTests : UnitTestsBase
    {
        [Test]
        public async Task Test_AddUserPost_ByNonOwner_ReturnsUnauthorizedAndDoesNotChangeMembers()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUserTwo);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await controller.AddUser(this.testDb.UserMaria.Id, model);

            bool mariaAdded = await this.MembershipExistsAsync(this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id);
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
                Assert.That(mariaAdded, Is.False);
            });
        }

        [Test]
        public async Task Test_RemoveUserPost_ByNonOwner_ReturnsUnauthorizedAndDoesNotChangeMembers()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUserTwo);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await controller.RemoveUser(this.testDb.GuestUser.Id, model);

            bool guestStillMember = await this.MembershipExistsAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id);
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
                Assert.That(guestStillMember, Is.True);
            });
        }

        [Test]
        public async Task Test_AddUserAndRemoveUserGet_ByNonOwner_ReturnUnauthorized()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUserTwo);

            IActionResult addResult = await controller.AddUser(this.testDb.LondonChatRoom.Id);
            IActionResult removeResult = await controller.RemoveUser(this.testDb.LondonChatRoom.Id);

            Assert.Multiple(() =>
            {
                Assert.That(addResult, Is.InstanceOf<UnauthorizedResult>());
                Assert.That(removeResult, Is.InstanceOf<UnauthorizedResult>());
            });
        }

        [Test]
        public async Task Test_AddUserAndRemoveUserGet_ForMissingRoom_ReturnNotFound()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUser);

            IActionResult addResult = await controller.AddUser(999);
            IActionResult removeResult = await controller.RemoveUser(999);

            Assert.Multiple(() =>
            {
                Assert.That(addResult, Is.InstanceOf<NotFoundResult>());
                Assert.That(removeResult, Is.InstanceOf<NotFoundResult>());
            });
        }

        [Test]
        public async Task Test_AddUserPost_ByOwner_AddsMemberAndRedirectsToDetails()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUser);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await controller.AddUser(this.testDb.UserMaria.Id, model);

            bool mariaAdded = await this.MembershipExistsAsync(this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id);
            RedirectToActionResult redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(mariaAdded, Is.True);
                Assert.That(redirect.ActionName, Is.EqualTo(nameof(ChatRoomController.Details)));
                Assert.That(redirect.RouteValues["id"], Is.EqualTo(this.testDb.LondonChatRoom.Id));
            });
        }

        [Test]
        public async Task Test_AddUserPost_Duplicate_RedirectsBackWithError()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUser);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await controller.AddUser(this.testDb.GuestUserTwo.Id, model);

            int membershipCount = await this.CountMembershipsAsync(this.testDb.LondonChatRoom.Id);
            RedirectToActionResult redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(redirect.ActionName, Is.EqualTo(nameof(ChatRoomController.AddUser)));
                Assert.That(controller.TempData[ChatRoomController.MembershipErrorKey], Is.EqualTo("The selected user is already a member of this room."));
                Assert.That(controller.TempData.ContainsKey("Error"), Is.False);
                Assert.That(membershipCount, Is.EqualTo(2));
            });
        }

        [Test]
        public async Task Test_RemoveUserGet_ByOwner_ReturnsMembersExceptOwner()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUser);

            IActionResult result = await controller.RemoveUser(this.testDb.LondonChatRoom.Id);

            ViewResult view = result as ViewResult;
            UserFormModel model = view?.Model as UserFormModel;
            Assert.That(model, Is.Not.Null);
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
        }

        [Test]
        public async Task Test_RemoveUserPost_ByOwner_RemovesMemberAndRedirectsToDetails()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUser);
            UserFormModel model = new UserFormModel { Id = this.testDb.LondonChatRoom.Id };

            IActionResult result = await controller.RemoveUser(this.testDb.GuestUserTwo.Id, model);

            bool guestTwoStillMember = await this.MembershipExistsAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id);
            RedirectToActionResult redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(guestTwoStillMember, Is.False);
                Assert.That(redirect.ActionName, Is.EqualTo(nameof(ChatRoomController.Details)));
            });
        }

        [Test]
        public async Task Test_MessageCreate_ByNonMember_ReturnsUnauthorizedAndSavesNothing()
        {
            using MessagesController controller = new MessagesController(
                new ChatService(this.dbContext),
                new MessageService(this.dbContext));
            this.ConfigureController(controller, this.testDb.UserMaria);

            IActionResult result = await controller.Create(
                this.testDb.LondonChatRoom.Id,
                new MessageFormModel { NewMessage = "Let me in" });

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            int messageCount = await verifyContext.Messages.CountAsync();
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
                Assert.That(messageCount, Is.Zero);
            });
        }

        [Test]
        public async Task Test_PagesReturnNotFound_WhenRoomDisappearsAfterAccessCheck()
        {
            Mock<IChatService> chatService = new Mock<IChatService>();
            chatService.Setup(s => s.ExistsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            chatService.Setup(s => s.IsMemberAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            chatService.Setup(s => s.IsOwnerAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            Mock<IUserService> userService = new Mock<IUserService>();

            using ChatRoomController controller = new ChatRoomController(chatService.Object, userService.Object);
            this.ConfigureController(controller, this.testDb.GuestUser);

            IActionResult details = await controller.Details(5);
            IActionResult edit = await controller.Edit(5);
            IActionResult delete = await controller.Delete(5);
            IActionResult addUser = await controller.AddUser(5);
            IActionResult removeUser = await controller.RemoveUser(5);

            Assert.Multiple(() =>
            {
                Assert.That(details, Is.InstanceOf<NotFoundResult>());
                Assert.That(edit, Is.InstanceOf<NotFoundResult>());
                Assert.That(delete, Is.InstanceOf<NotFoundResult>());
                Assert.That(addUser, Is.InstanceOf<NotFoundResult>());
                Assert.That(removeUser, Is.InstanceOf<NotFoundResult>());
            });
        }

        [Test]
        public async Task Test_DeletePost_ByNonOwner_ReturnsUnauthorizedAndKeepsRoom()
        {
            using ChatRoomController controller = this.CreateChatRoomController(this.testDb.GuestUserTwo);

            IActionResult result = await controller.Delete(new ChatRoomModel { Id = this.testDb.LondonChatRoom.Id });

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            bool londonExists = await verifyContext.ChatRooms.AnyAsync(c => c.Id == this.testDb.LondonChatRoom.Id);
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
                Assert.That(londonExists, Is.True);
            });
        }

        private ChatRoomController CreateChatRoomController(ChatUser user)
        {
            ChatRoomController controller = new ChatRoomController(
                new ChatService(this.dbContext),
                new UserService(this.dbContext));
            this.ConfigureController(controller, user);

            return controller;
        }

        private void ConfigureController(Controller controller, ChatUser user)
        {
            ClaimsPrincipal principal = new ClaimsPrincipal(new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id),
                    new Claim(ClaimTypes.Name, user.UserName),
                },
                "TestAuthentication"));

            DefaultHttpContext httpContext = new DefaultHttpContext { User = principal };
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        }

        private async Task<bool> MembershipExistsAsync(int chatRoomId, string userId)
        {
            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();

            return await verifyContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);
        }

        private async Task<int> CountMembershipsAsync(int chatRoomId)
        {
            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();

            return await verifyContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == chatRoomId);
        }
    }
}

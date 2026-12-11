using System.Collections.Generic;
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
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            UserFormModel model = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
                Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
                Assert.That(model.Users.Select(u => u.UserName), Is.EqualTo(new[] { this.testDb.UserMaria.UserName }));
            });
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsNullForMissingRoom()
        {
            UserFormModel model = await this.userService.GetUsersToAddAsync(999);

            Assert.That(model, Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(londonId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var memberIds = await this.GetMemberIdsAsync(verifyContext, londonId);
            UserFormModel candidates = await new UserService(verifyContext).GetUsersToAddAsync(londonId);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(MembershipResult.Success));
                Assert.That(memberIds, Is.EquivalentTo(new[]
                {
                    this.testDb.GuestUser.Id,
                    this.testDb.GuestUserTwo.Id,
                    this.testDb.UserMaria.Id,
                }));
                Assert.That(candidates.Users, Is.Empty);
            });
        }

        [Test]
        public async Task Test_AddUserToRoom_RejectsDuplicateMembership()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(londonId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var memberIds = await this.GetMemberIdsAsync(verifyContext, londonId);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
                Assert.That(memberIds, Is.EquivalentTo(new[] { this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id }));
            });
        }

        [Test]
        public async Task Test_AddUserToRoom_RejectsNonOwner()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(londonId, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var memberIds = await this.GetMemberIdsAsync(verifyContext, londonId);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
                Assert.That(memberIds, Does.Not.Contain(this.testDb.UserMaria.Id));
                Assert.That(memberIds, Has.Count.EqualTo(2));
            });
        }

        [TestCase(false, "maria", MembershipResult.RoomNotFound)]
        [TestCase(true, "missing-user-id", MembershipResult.UserNotFound)]
        [TestCase(true, null, MembershipResult.UserNotFound)]
        [TestCase(true, "", MembershipResult.UserNotFound)]
        public async Task Test_AddUserToRoom_RejectsInvalidRoomOrUser(bool roomExists, string userId, MembershipResult expected)
        {
            int chatRoomId = roomExists ? this.testDb.LondonChatRoom.Id : 999;
            string requestedUserId = userId == "maria" ? this.testDb.UserMaria.Id : userId;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(chatRoomId, requestedUserId, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            int membershipCount = await verifyContext.ChatRoomsUsers.CountAsync();

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(expected));
                Assert.That(membershipCount, Is.EqualTo(4));
            });
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            UserFormModel londonModel = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);
            UserFormModel uniModel = await this.userService.GetUsersToRemoveAsync(this.testDb.UniChatRoom.Id);

            Assert.That(londonModel, Is.Not.Null);
            Assert.That(uniModel, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(londonModel.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
                Assert.That(londonModel.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(londonModel.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
                Assert.That(londonModel.Users.Select(u => u.UserName), Is.EqualTo(new[] { this.testDb.GuestUserTwo.UserName }));
                Assert.That(uniModel.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUser.Id }));
            });
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsNullForMissingRoom()
        {
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(999);

            Assert.That(model, Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(londonId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var londonMemberIds = await this.GetMemberIdsAsync(verifyContext, londonId);
            var uniMemberIds = await this.GetMemberIdsAsync(verifyContext, this.testDb.UniChatRoom.Id);
            UserFormModel candidates = await new UserService(verifyContext).GetUsersToRemoveAsync(londonId);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(MembershipResult.Success));
                Assert.That(londonMemberIds, Is.EqualTo(new[] { this.testDb.GuestUser.Id }));
                Assert.That(uniMemberIds, Is.EquivalentTo(new[] { this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id }));
                Assert.That(candidates.Users, Is.Empty);
            });
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RejectsNonOwner()
        {
            int uniId = this.testDb.UniChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(uniId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var memberIds = await this.GetMemberIdsAsync(verifyContext, uniId);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
                Assert.That(memberIds, Is.EquivalentTo(new[] { this.testDb.GuestUser.Id, this.testDb.GuestUserTwo.Id }));
            });
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RejectsRemovingOwner()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(londonId, this.testDb.GuestUser.Id, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var memberIds = await this.GetMemberIdsAsync(verifyContext, londonId);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(MembershipResult.CannotRemoveOwner));
                Assert.That(memberIds, Does.Contain(this.testDb.GuestUser.Id));
                Assert.That(memberIds, Has.Count.EqualTo(2));
            });
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RejectsUserWhoIsNotMember()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(londonId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            int membershipCount = await verifyContext.ChatRoomsUsers.CountAsync();

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
                Assert.That(membershipCount, Is.EqualTo(4));
            });
        }

        [TestCase(false, "guestTwo", MembershipResult.RoomNotFound)]
        [TestCase(true, "missing-user-id", MembershipResult.UserNotFound)]
        [TestCase(true, null, MembershipResult.UserNotFound)]
        public async Task Test_RemoveUserFromRoom_RejectsInvalidRoomOrUser(bool roomExists, string userId, MembershipResult expected)
        {
            int chatRoomId = roomExists ? this.testDb.LondonChatRoom.Id : 999;
            string requestedUserId = userId == "guestTwo" ? this.testDb.GuestUserTwo.Id : userId;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(chatRoomId, requestedUserId, this.testDb.GuestUser.Id);

            await using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            int membershipCount = await verifyContext.ChatRoomsUsers.CountAsync();

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(expected));
                Assert.That(membershipCount, Is.EqualTo(4));
            });
        }

        private Task<List<string>> GetMemberIdsAsync(ApplicationDbContext context, int chatRoomId)
            => context.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == chatRoomId)
                .Select(cu => cu.ChatUserId)
                .ToListAsync();
    }
}

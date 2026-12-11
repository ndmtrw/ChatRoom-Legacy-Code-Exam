using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<UserFormModel> GetUsersToAddAsync(int chatRoomId, CancellationToken cancellationToken = default)
        {
            string roomName = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);

            if (roomName == null)
            {
                return null;
            }

            var users = await this.dbContext.Users
                .AsNoTracking()
                .Where(u => !u.IsMemberOf.Any(m => m.ChatRoomId == chatRoomId))
                .OrderBy(u => u.UserName)
                .Select(u => new UserModel
                {
                    Id = u.Id,
                    UserName = u.UserName,
                })
                .ToListAsync(cancellationToken);

            return new UserFormModel
            {
                Id = chatRoomId,
                RoomName = roomName,
                Users = users,
            };
        }

        public async Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId, CancellationToken cancellationToken = default)
        {
            var room = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => new { c.Name, c.OwnerId })
                .FirstOrDefaultAsync(cancellationToken);

            if (room == null)
            {
                return null;
            }

            var users = await this.dbContext.ChatRoomsUsers
                .AsNoTracking()
                .Where(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId != room.OwnerId)
                .OrderBy(cu => cu.ChatUser.UserName)
                .Select(cu => new UserModel
                {
                    Id = cu.ChatUserId,
                    UserName = cu.ChatUser.UserName,
                })
                .ToListAsync(cancellationToken);

            return new UserFormModel
            {
                Id = chatRoomId,
                RoomName = room.Name,
                Users = users,
            };
        }

        public async Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId, CancellationToken cancellationToken = default)
        {
            MembershipResult validation = await this.ValidateMembershipRequestAsync(chatRoomId, userId, currentUserId, cancellationToken);
            if (validation != MembershipResult.Success)
            {
                return validation;
            }

            bool isMember = await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId, cancellationToken);

            if (isMember)
            {
                return MembershipResult.AlreadyMember;
            }

            ChatRoomUser membership = new ChatRoomUser
            {
                ChatRoomId = chatRoomId,
                ChatUserId = userId,
            };

            await this.dbContext.ChatRoomsUsers.AddAsync(membership, cancellationToken);

            try
            {
                await this.dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                this.dbContext.Entry(membership).State = EntityState.Detached;

                bool addedConcurrently = await this.dbContext.ChatRoomsUsers
                    .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId, cancellationToken);

                if (addedConcurrently)
                {
                    return MembershipResult.AlreadyMember;
                }

                throw;
            }

            return MembershipResult.Success;
        }

        public async Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId, CancellationToken cancellationToken = default)
        {
            MembershipResult validation = await this.ValidateMembershipRequestAsync(chatRoomId, userId, currentUserId, cancellationToken);
            if (validation != MembershipResult.Success)
            {
                return validation;
            }

            if (userId == currentUserId)
            {
                return MembershipResult.CannotRemoveOwner;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers
                .FirstOrDefaultAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId, cancellationToken);

            if (membership == null)
            {
                return MembershipResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);
            await this.dbContext.SaveChangesAsync(cancellationToken);

            return MembershipResult.Success;
        }

        private async Task<MembershipResult> ValidateMembershipRequestAsync(int chatRoomId, string userId, string currentUserId, CancellationToken cancellationToken)
        {
            string ownerId = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.OwnerId)
                .FirstOrDefaultAsync(cancellationToken);

            if (ownerId == null)
            {
                return MembershipResult.RoomNotFound;
            }

            if (string.IsNullOrEmpty(currentUserId) || ownerId != currentUserId)
            {
                return MembershipResult.NotOwner;
            }

            if (string.IsNullOrEmpty(userId))
            {
                return MembershipResult.UserNotFound;
            }

            bool userExists = await this.dbContext.Users
                .AnyAsync(u => u.Id == userId, cancellationToken);

            return userExists ? MembershipResult.Success : MembershipResult.UserNotFound;
        }
    }
}

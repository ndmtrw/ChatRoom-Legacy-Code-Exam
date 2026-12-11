using System.Threading;
using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IUserService
    {
        Task<UserFormModel> GetUsersToAddAsync(int chatRoomId, CancellationToken cancellationToken = default);

        Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId, CancellationToken cancellationToken = default);

        Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId, CancellationToken cancellationToken = default);

        Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId, CancellationToken cancellationToken = default);
    }
}

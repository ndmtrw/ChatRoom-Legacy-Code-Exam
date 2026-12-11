using System.Threading;
using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<bool> ExistsAsync(int chatRoomId, CancellationToken cancellationToken = default);

        Task<bool> IsMemberAsync(int chatRoomId, string userId, CancellationToken cancellationToken = default);

        Task<bool> IsOwnerAsync(int chatRoomId, string userId, CancellationToken cancellationToken = default);

        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId, CancellationToken cancellationToken = default);

        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId, CancellationToken cancellationToken = default);

        Task<ChatRoomFormModel> GetChatRoomFormAsync(int chatRoomId, CancellationToken cancellationToken = default);

        Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId, CancellationToken cancellationToken = default);

        Task<ChatRoomOperationResult> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model, string currentUserId, CancellationToken cancellationToken = default);

        Task<ChatRoomOperationResult> DeleteChatRoomAsync(int chatRoomId, string currentUserId, CancellationToken cancellationToken = default);
    }
}

using System.Threading;
using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

namespace ChatRoom.Services.Contracts
{
    public interface IMessageService
    {
        Task<ChatRoomOperationResult> SaveMessageAsync(int chatRoomId, string ownerId, MessageFormModel model, CancellationToken cancellationToken = default);
    }
}

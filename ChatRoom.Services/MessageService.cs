using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext dbContext;

        public MessageService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<ChatRoomOperationResult> SaveMessageAsync(int chatRoomId, string ownerId, MessageFormModel model, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            var room = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => new
                {
                    IsMember = c.Members.Any(m => m.ChatUserId == ownerId),
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (room == null)
            {
                return ChatRoomOperationResult.RoomNotFound;
            }

            if (string.IsNullOrEmpty(ownerId) || !room.IsMember)
            {
                return ChatRoomOperationResult.Forbidden;
            }

            await this.dbContext.Messages.AddAsync(new Message
            {
                Content = model.NewMessage,
                ChatRoomId = chatRoomId,
                OwnerId = ownerId,
            }, cancellationToken);

            await this.dbContext.SaveChangesAsync(cancellationToken);

            return ChatRoomOperationResult.Success;
        }
    }
}

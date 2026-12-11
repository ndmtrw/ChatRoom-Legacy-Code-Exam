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
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public Task<bool> ExistsAsync(int chatRoomId, CancellationToken cancellationToken = default)
            => this.dbContext.ChatRooms
                .AnyAsync(c => c.Id == chatRoomId, cancellationToken);

        public Task<bool> IsMemberAsync(int chatRoomId, string userId, CancellationToken cancellationToken = default)
            => this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId, cancellationToken);

        public Task<bool> IsOwnerAsync(int chatRoomId, string userId, CancellationToken cancellationToken = default)
            => this.dbContext.ChatRooms
                .AnyAsync(c => c.Id == chatRoomId && c.OwnerId == userId, cancellationToken);

        public async Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId, CancellationToken cancellationToken = default)
        {
            string currentUserName = await this.dbContext.Users
                .Where(u => u.Id == currentUserId)
                .Select(u => u.UserName)
                .FirstOrDefaultAsync(cancellationToken);

            return await this.dbContext.ChatRooms
                .AsNoTracking()
                .AsSplitQuery()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomViewModel
                {
                    Id = c.Id,
                    CurrentUser = currentUserName,
                    OwnerId = c.OwnerId,
                    Messages = c.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageViewModel
                        {
                            Content = m.Content,
                            Owner = m.Owner.UserName,
                        })
                        .ToList(),
                    Members = c.Members
                        .OrderBy(m => m.ChatUser.UserName)
                        .Select(m => m.ChatUser.UserName)
                        .ToList(),
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId, CancellationToken cancellationToken = default)
            => this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Owner = c.Owner.UserName,
                })
                .FirstOrDefaultAsync(cancellationToken);

        public Task<ChatRoomFormModel> GetChatRoomFormAsync(int chatRoomId, CancellationToken cancellationToken = default)
            => this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomFormModel
                {
                    Name = c.Name,
                })
                .FirstOrDefaultAsync(cancellationToken);

        public async Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentException.ThrowIfNullOrEmpty(ownerId);

            Data.ChatRoom room = new Data.ChatRoom
            {
                Name = model.Name,
                OwnerId = ownerId,
            };

            room.Members.Add(new ChatRoomUser
            {
                ChatUserId = ownerId,
            });

            await this.dbContext.ChatRooms.AddAsync(room, cancellationToken);
            await this.dbContext.SaveChangesAsync(cancellationToken);

            return room.Id;
        }

        public async Task<ChatRoomOperationResult> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model, string currentUserId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            Data.ChatRoom room = await this.dbContext.ChatRooms
                .FirstOrDefaultAsync(c => c.Id == chatRoomId, cancellationToken);

            ChatRoomOperationResult access = CheckOwnership(room, currentUserId);
            if (access != ChatRoomOperationResult.Success)
            {
                return access;
            }

            room.Name = model.Name;
            await this.dbContext.SaveChangesAsync(cancellationToken);

            return ChatRoomOperationResult.Success;
        }

        public async Task<ChatRoomOperationResult> DeleteChatRoomAsync(int chatRoomId, string currentUserId, CancellationToken cancellationToken = default)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms
                .Include(c => c.Members)
                .Include(c => c.Messages)
                .AsSplitQuery()
                .FirstOrDefaultAsync(c => c.Id == chatRoomId, cancellationToken);

            ChatRoomOperationResult access = CheckOwnership(room, currentUserId);
            if (access != ChatRoomOperationResult.Success)
            {
                return access;
            }

            this.dbContext.ChatRooms.Remove(room);
            await this.dbContext.SaveChangesAsync(cancellationToken);

            return ChatRoomOperationResult.Success;
        }

        private static ChatRoomOperationResult CheckOwnership(Data.ChatRoom room, string currentUserId)
        {
            if (room == null)
            {
                return ChatRoomOperationResult.RoomNotFound;
            }

            if (string.IsNullOrEmpty(currentUserId) || room.OwnerId != currentUserId)
            {
                return ChatRoomOperationResult.Forbidden;
            }

            return ChatRoomOperationResult.Success;
        }
    }
}

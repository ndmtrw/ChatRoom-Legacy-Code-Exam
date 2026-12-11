using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;
using ChatRoom.WebApp.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly IChatService chatService;
        private readonly IMessageService messageService;

        public MessagesController(IChatService chatService, IMessageService messageService)
        {
            this.chatService = chatService;
            this.messageService = messageService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(int chatRoomId, MessageFormModel model)
        {
            if (!await this.chatService.ExistsAsync(chatRoomId, this.HttpContext.RequestAborted))
            {
                return this.NotFound();
            }

            string currentUserId = this.User.Id();
            if (!await this.chatService.IsMemberAsync(chatRoomId, currentUserId, this.HttpContext.RequestAborted))
            {
                return this.Unauthorized();
            }

            if (!this.ModelState.IsValid)
            {
                this.TempData["Error"] = string.Join(" ", this.ModelState.Values
                    .SelectMany(entry => entry.Errors)
                    .Select(error => error.ErrorMessage));

                return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
            }

            ChatRoomOperationResult result = await this.messageService
                .SaveMessageAsync(chatRoomId, currentUserId, model, this.HttpContext.RequestAborted);

            switch (result)
            {
                case ChatRoomOperationResult.Success:
                    return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
                case ChatRoomOperationResult.RoomNotFound:
                    return this.NotFound();
                case ChatRoomOperationResult.Forbidden:
                    return this.Unauthorized();
                default:
                    return this.BadRequest();
            }
        }
    }
}

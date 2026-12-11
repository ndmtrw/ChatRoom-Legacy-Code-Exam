using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Message;
using ChatRoom.WebApp.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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
                foreach (ModelError error in this.ModelState.Values.SelectMany(entry => entry.Errors))
                {
                    this.TempData["Error"] = error.ErrorMessage;
                }

                return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
            }

            await this.messageService.SaveMessageAsync(chatRoomId, currentUserId, model, this.HttpContext.RequestAborted);

            return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
        }
    }
}

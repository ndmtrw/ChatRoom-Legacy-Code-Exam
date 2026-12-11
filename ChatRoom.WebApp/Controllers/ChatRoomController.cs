using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.WebApp.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class ChatRoomController : Controller
    {
        public const string MembershipErrorKey = "MembershipError";

        private readonly IChatService chatService;
        private readonly IUserService userService;

        public ChatRoomController(IChatService chatService, IUserService userService)
        {
            this.chatService = chatService;
            this.userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (!await this.chatService.ExistsAsync(id, this.HttpContext.RequestAborted))
            {
                return this.NotFound();
            }

            string currentUserId = this.User.Id();
            if (!await this.chatService.IsMemberAsync(id, currentUserId, this.HttpContext.RequestAborted))
            {
                return this.Unauthorized();
            }

            ChatRoomViewModel model = await this.chatService
                .GetChatDetailsAsync(id, currentUserId, this.HttpContext.RequestAborted);

            if (model == null)
            {
                return this.NotFound();
            }

            return this.View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ChatRoomFormModel model = new ChatRoomFormModel();

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ChatRoomFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            await this.chatService.SaveChatRoomAsync(model, this.User.Id(), this.HttpContext.RequestAborted);

            return this.RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            IActionResult ownerCheck = await this.CheckOwnerAsync(id);
            if (ownerCheck != null)
            {
                return ownerCheck;
            }

            ChatRoomModel model = await this.chatService.GetChatRoomAsync(id, this.HttpContext.RequestAborted);

            if (model == null)
            {
                return this.NotFound();
            }

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(ChatRoomModel model)
        {
            ChatRoomOperationResult result = await this.chatService
                .DeleteChatRoomAsync(model.Id, this.User.Id(), this.HttpContext.RequestAborted);

            return this.OperationResultToAction(result);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            IActionResult ownerCheck = await this.CheckOwnerAsync(id);
            if (ownerCheck != null)
            {
                return ownerCheck;
            }

            ChatRoomFormModel model = await this.chatService.GetChatRoomFormAsync(id, this.HttpContext.RequestAborted);

            if (model == null)
            {
                return this.NotFound();
            }

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, ChatRoomFormModel model)
        {
            IActionResult ownerCheck = await this.CheckOwnerAsync(id);
            if (ownerCheck != null)
            {
                return ownerCheck;
            }

            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            ChatRoomOperationResult result = await this.chatService
                .EditChatRoomAsync(id, model, this.User.Id(), this.HttpContext.RequestAborted);

            return this.OperationResultToAction(result);
        }

        [HttpGet]
        public async Task<IActionResult> AddUser(int chatRoomId)
        {
            IActionResult ownerCheck = await this.CheckOwnerAsync(chatRoomId);
            if (ownerCheck != null)
            {
                return ownerCheck;
            }

            UserFormModel model = await this.userService.GetUsersToAddAsync(chatRoomId, this.HttpContext.RequestAborted);

            if (model == null)
            {
                return this.NotFound();
            }

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AddUser(string userId, UserFormModel model)
        {
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(model.Id, userId, this.User.Id(), this.HttpContext.RequestAborted);

            return this.MembershipResultToAction(result, model.Id, nameof(this.AddUser));
        }

        [HttpGet]
        public async Task<IActionResult> RemoveUser(int chatRoomId)
        {
            IActionResult ownerCheck = await this.CheckOwnerAsync(chatRoomId);
            if (ownerCheck != null)
            {
                return ownerCheck;
            }

            UserFormModel model = await this.userService.GetUsersToRemoveAsync(chatRoomId, this.HttpContext.RequestAborted);

            if (model == null)
            {
                return this.NotFound();
            }

            return this.View(model);
        }

        [HttpPost]
        public async Task<IActionResult> RemoveUser(string userId, UserFormModel model)
        {
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(model.Id, userId, this.User.Id(), this.HttpContext.RequestAborted);

            return this.MembershipResultToAction(result, model.Id, nameof(this.RemoveUser));
        }

        private async Task<IActionResult> CheckOwnerAsync(int chatRoomId)
        {
            if (!await this.chatService.ExistsAsync(chatRoomId, this.HttpContext.RequestAborted))
            {
                return this.NotFound();
            }

            if (!await this.chatService.IsOwnerAsync(chatRoomId, this.User.Id(), this.HttpContext.RequestAborted))
            {
                return this.Unauthorized();
            }

            return null;
        }

        private IActionResult OperationResultToAction(ChatRoomOperationResult result)
        {
            switch (result)
            {
                case ChatRoomOperationResult.Success:
                    return this.RedirectToAction("Index", "Home");
                case ChatRoomOperationResult.RoomNotFound:
                    return this.NotFound();
                case ChatRoomOperationResult.Forbidden:
                    return this.Unauthorized();
                default:
                    return this.BadRequest();
            }
        }

        private IActionResult MembershipResultToAction(MembershipResult result, int chatRoomId, string formAction)
        {
            switch (result)
            {
                case MembershipResult.Success:
                    return this.RedirectToAction(nameof(this.Details), new { id = chatRoomId });
                case MembershipResult.RoomNotFound:
                case MembershipResult.UserNotFound:
                    return this.NotFound();
                case MembershipResult.NotOwner:
                    return this.Unauthorized();
                case MembershipResult.AlreadyMember:
                    this.TempData[MembershipErrorKey] = "The selected user is already a member of this room.";
                    break;
                case MembershipResult.NotMember:
                    this.TempData[MembershipErrorKey] = "The selected user is not a member of this room.";
                    break;
                case MembershipResult.CannotRemoveOwner:
                    this.TempData[MembershipErrorKey] = "The room owner cannot be removed from the room.";
                    break;
                default:
                    return this.BadRequest();
            }

            return this.RedirectToAction(formAction, new { chatRoomId });
        }
    }
}

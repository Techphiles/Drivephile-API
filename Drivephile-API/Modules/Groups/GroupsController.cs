using Drivephile_API.Common.Auth;
using Drivephile_API.Modules.Groups.Drivephile_API.Modules.Groups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Drivephile_API.Modules.Groups
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class GroupsController : ControllerBase
    {
        private readonly IGroupService groupService;

        public GroupsController(IGroupService groupService)
        {
            this.groupService = groupService;
        }

        private ActionResult ToResult(GroupException ex) => ex.Kind switch
        {
            GroupError.NotFound => NotFound(),
            GroupError.Forbidden => Forbid(),
            GroupError.Conflict => Conflict(ex.Message),
            _ => BadRequest(ex.Message)
        };

        [HttpPost]
        public async Task<ActionResult<GroupSummaryDto>> Create(CreateGroupRequest req)
        {
            try { return Ok(await groupService.CreateAsync(User.GetUserId(), req)); }
            catch (GroupException ex) { return ToResult(ex); }
        }

        [HttpGet]
        public async Task<ActionResult<List<GroupSummaryDto>>> MyGroups()
            => Ok(await groupService.GetMyGroupsAsync(User.GetUserId()));

        [HttpGet("{id:guid}/members")]
        public async Task<IActionResult> Members(Guid id)
        {
            try { return Ok(await groupService.GetMembersAsync(id, User.GetUserId())); }
            catch (GroupException ex) { return ToResult(ex); }
        }

        [HttpGet("{id:guid}/keys/me")]
        public async Task<IActionResult> MyKeys(Guid id)
        {
            try { return Ok(await groupService.GetMyKeysAsync(id, User.GetUserId())); }
            catch (GroupException ex) { return ToResult(ex); }
        }

        [HttpPost("{id:guid}/members")]
        public async Task<IActionResult> AddMember(Guid id, AddMemberRequest req)
        {
            try { await groupService.AddMemberAsync(id, User.GetUserId(), req); return NoContent(); }
            catch (GroupException ex) { return ToResult(ex); }
        }

        [HttpPost("{id:guid}/members/{userId:guid}/remove")]
        public async Task<IActionResult> RemoveMember(Guid id, Guid userId, RotateRequest rotation)
        {
            try { await groupService.RemoveMemberAsync(id, User.GetUserId(), userId, rotation); return NoContent(); }
            catch (GroupException ex) { return ToResult(ex); }
        }

        [HttpPost("{id:guid}/rotate")]
        public async Task<IActionResult> Rotate(Guid id, RotateRequest rotation)
        {
            try { await groupService.RotateAsync(id, User.GetUserId(), rotation); return NoContent(); }
            catch (GroupException ex) { return ToResult(ex); }
        }

        [HttpPost("{id:guid}/leave")]
        public async Task<IActionResult> Leave(Guid id)
        {
            try { await groupService.LeaveAsync(id, User.GetUserId()); return NoContent(); }
            catch (GroupException ex) { return ToResult(ex); }
        }
    }
}
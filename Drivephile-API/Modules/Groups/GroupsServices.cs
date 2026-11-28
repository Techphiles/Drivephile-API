using Drivephile_API.Common.Data;
using Drivephile_API.Modules.Groups.Drivephile_API.Modules.Groups;
using Microsoft.EntityFrameworkCore;

namespace Drivephile_API.Modules.Groups
{
    public enum GroupError { BadRequest, NotFound, Forbidden, Conflict }

    public class GroupException : Exception
    {
        public GroupError Kind { get; }
        public GroupException(GroupError kind, string message = "") : base(message) => Kind = kind;
    }

    public interface IGroupService
    {
        Task<GroupSummaryDto> CreateAsync(Guid me, CreateGroupRequest req);
        Task<List<GroupSummaryDto>> GetMyGroupsAsync(Guid me);
        Task<List<GroupMemberDto>> GetMembersAsync(Guid groupId, Guid me);
        Task<List<MyGroupKeyDto>> GetMyKeysAsync(Guid groupId, Guid me);
        Task AddMemberAsync(Guid groupId, Guid me, AddMemberRequest req);
        Task RemoveMemberAsync(Guid groupId, Guid me, Guid userId, RotateRequest rotation);
        Task RotateAsync(Guid groupId, Guid me, RotateRequest rotation);
        Task LeaveAsync(Guid groupId, Guid me);
    }

    public class GroupService : IGroupService
    {
        private const int MaxMembers = 100;
        private readonly AppDbContext dbContext;

        public GroupService(AppDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        // ---------- helpers ----------
        private static GroupKey NewKey(Guid groupId, int epoch, Guid wrappedBy, MemberKeyDto k) => new()
        {
            GroupId = groupId,
            UserId = k.UserId,
            Epoch = epoch,
            WrappedKey = k.WrappedKey,
            WrappedBy = wrappedBy,
            Signature = k.Signature
        };

        private static bool ValidKey(MemberKeyDto k) =>
            k.WrappedKey.Length > 0 && k.WrappedKey.Length <= 256 && k.Signature.Length == 64;

        private Task<GroupMember?> MembershipAsync(Guid groupId, Guid userId) =>
            dbContext.groupMembers.FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId);

        private static bool IsAdmin(GroupMember m) => m.Role >= GroupRole.Admin;

        private async Task<GroupMember> RequireMemberAsync(Guid groupId, Guid userId) =>
            await MembershipAsync(groupId, userId) ?? throw new GroupException(GroupError.NotFound);

        private async Task<GroupMember> RequireAdminAsync(Guid groupId, Guid userId)
        {
            var m = await RequireMemberAsync(groupId, userId);
            if (!IsAdmin(m)) throw new GroupException(GroupError.Forbidden);
            return m;
        }

        // ---------- create ----------
        public async Task<GroupSummaryDto> CreateAsync(Guid me, CreateGroupRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Name) || req.Name.Length > 100)
                throw new GroupException(GroupError.BadRequest, "Invalid group name.");

            var ids = req.Members.Select(m => m.UserId).ToList();
            if (ids.Count > MaxMembers || ids.Distinct().Count() != ids.Count || !ids.Contains(me))
                throw new GroupException(GroupError.BadRequest, "Member list must be unique, include the creator, and be within the size limit.");
            if (req.Members.Any(m => !ValidKey(m)))
                throw new GroupException(GroupError.BadRequest, "Malformed wrapped key.");
            if (await dbContext.users.CountAsync(u => ids.Contains(u.Id)) != ids.Count)
                throw new GroupException(GroupError.BadRequest, "Unknown user in member list.");

            var group = new Groups { Name = req.Name.Trim(), CreatedBy = me };
            dbContext.groups.Add(group);
            dbContext.groupMembers.AddRange(req.Members.Select(m => new GroupMember
            {
                GroupId = group.Id,
                UserId = m.UserId,
                Role = m.UserId == me ? GroupRole.Owner : GroupRole.Member
            }));
            dbContext.groupKeys.AddRange(req.Members.Select(m => NewKey(group.Id, 1, me, m)));
            await dbContext.SaveChangesAsync(); // single transaction

            return new GroupSummaryDto(group.Id, group.Name, 1, false, GroupRole.Owner);
        }

        // ---------- read ----------
        public async Task<List<GroupSummaryDto>> GetMyGroupsAsync(Guid me)
        {
            return await (from m in dbContext.groupMembers
                          where m.UserId == me
                          join g in dbContext.groups on m.GroupId equals g.Id
                          select new GroupSummaryDto(g.Id, g.Name, g.CurrentEpoch, g.NeedsRotation, m.Role))
                         .ToListAsync();
        }

        public async Task<List<GroupMemberDto>> GetMembersAsync(Guid groupId, Guid me)
        {
            await RequireMemberAsync(groupId, me);
            return await (from m in dbContext.groupMembers
                          where m.GroupId == groupId
                          join u in dbContext.users on m.UserId equals u.Id
                          join kb in dbContext.keyBundle on m.UserId equals kb.UserId
                          select new GroupMemberDto(m.UserId, u.Username, m.Role, kb.IkPublicKey))
                         .ToListAsync();
        }

        // all epochs this member has been given, each with the wrapper's IK so the client can verify the signature
        public async Task<List<MyGroupKeyDto>> GetMyKeysAsync(Guid groupId, Guid me)
        {
            await RequireMemberAsync(groupId, me);
            return await (from k in dbContext.groupKeys
                          where k.GroupId == groupId && k.UserId == me
                          join kb in dbContext.keyBundle on k.WrappedBy equals kb.UserId
                          orderby k.Epoch
                          select new MyGroupKeyDto(k.Epoch, k.WrappedKey, k.Signature, k.WrappedBy, kb.IkPublicKey))
                         .ToListAsync();
        }

        // ---------- add member (current epoch, no history) ----------
        public async Task AddMemberAsync(Guid groupId, Guid me, AddMemberRequest req)
        {
            var mine = await RequireAdminAsync(groupId, me);

            if (req.Role == GroupRole.Owner)
                throw new GroupException(GroupError.BadRequest, "Cannot add another owner.");
            if (req.Role > mine.Role)
                throw new GroupException(GroupError.Forbidden);
            if (!ValidKey(req.Key))
                throw new GroupException(GroupError.BadRequest, "Malformed wrapped key.");

            var group = await dbContext.groups.FindAsync(groupId)
                ?? throw new GroupException(GroupError.NotFound);
            if (group.NeedsRotation)
                throw new GroupException(GroupError.Conflict, "Rotate the group key before adding members.");
            if (await dbContext.groupMembers.CountAsync(m => m.GroupId == groupId) >= MaxMembers)
                throw new GroupException(GroupError.BadRequest, "Group is full.");
            if (!await dbContext.users.AnyAsync(u => u.Id == req.Key.UserId))
                throw new GroupException(GroupError.BadRequest, "Unknown user.");
            if (await MembershipAsync(groupId, req.Key.UserId) is not null)
                throw new GroupException(GroupError.Conflict, "Already a member.");

            dbContext.groupMembers.Add(new GroupMember { GroupId = groupId, UserId = req.Key.UserId, Role = req.Role });
            dbContext.groupKeys.Add(NewKey(groupId, group.CurrentEpoch, me, req.Key));
            await dbContext.SaveChangesAsync();
        }

        // ---------- remove member + rotate, atomically ----------
        public async Task RemoveMemberAsync(Guid groupId, Guid me, Guid userId, RotateRequest rotation)
        {
            var mine = await RequireAdminAsync(groupId, me);

            var target = await MembershipAsync(groupId, userId)
                ?? throw new GroupException(GroupError.NotFound);
            if (target.Role == GroupRole.Owner || target.Role >= mine.Role && mine.Role != GroupRole.Owner)
                throw new GroupException(GroupError.Forbidden);

            var remaining = await dbContext.groupMembers
                .Where(m => m.GroupId == groupId && m.UserId != userId)
                .Select(m => m.UserId).ToListAsync();

            await RotateCoreAsync(groupId, me, rotation, remaining, removeUserId: userId);
        }

        // ---------- rotate only (e.g. after someone left) ----------
        public async Task RotateAsync(Guid groupId, Guid me, RotateRequest rotation)
        {
            await RequireAdminAsync(groupId, me);

            var current = await dbContext.groupMembers
                .Where(m => m.GroupId == groupId).Select(m => m.UserId).ToListAsync();
            await RotateCoreAsync(groupId, me, rotation, current, removeUserId: null);
        }

        // ---------- leave (sets NeedsRotation; an admin completes it) ----------
        public async Task LeaveAsync(Guid groupId, Guid me)
        {
            var mine = await RequireMemberAsync(groupId, me);
            if (mine.Role == GroupRole.Owner)
                throw new GroupException(GroupError.BadRequest, "Owners cannot leave the group.");

            await using var tx = await dbContext.Database.BeginTransactionAsync();
            await dbContext.groupMembers.Where(m => m.GroupId == groupId && m.UserId == me).ExecuteDeleteAsync();
            await dbContext.groupKeys.Where(k => k.GroupId == groupId && k.UserId == me).ExecuteDeleteAsync();
            await dbContext.groups.Where(g => g.Id == groupId)
                .ExecuteUpdateAsync(s => s.SetProperty(g => g.NeedsRotation, true));
            await tx.CommitAsync();
        }

        // ---------- shared rotation logic ----------
        private async Task RotateCoreAsync(
            Guid groupId, Guid actor, RotateRequest rot, List<Guid> memberIds, Guid? removeUserId)
        {
            var keyIds = rot.Keys.Select(k => k.UserId).ToList();
            if (keyIds.Count != memberIds.Count || !new HashSet<Guid>(memberIds).SetEquals(keyIds))
                throw new GroupException(GroupError.BadRequest, "Keys must cover exactly the remaining members.");
            if (rot.Keys.Any(k => !ValidKey(k)))
                throw new GroupException(GroupError.BadRequest, "Malformed wrapped key.");

            await using var tx = await dbContext.Database.BeginTransactionAsync();

            // optimistic concurrency: only succeeds if nobody rotated since the client last looked
            var bumped = await dbContext.groups
                .Where(g => g.Id == groupId && g.CurrentEpoch == rot.NewEpoch - 1)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(g => g.CurrentEpoch, rot.NewEpoch)
                    .SetProperty(g => g.NeedsRotation, false));
            if (bumped != 1)
                throw new GroupException(GroupError.Conflict, "Group key changed concurrently. Refetch and retry.");
            // (throwing here disposes tx without committing, so it rolls back, same as the old early return)

            if (removeUserId is Guid removed)
            {
                await dbContext.groupMembers.Where(m => m.GroupId == groupId && m.UserId == removed).ExecuteDeleteAsync();
                await dbContext.groupKeys.Where(k => k.GroupId == groupId && k.UserId == removed).ExecuteDeleteAsync();
            }

            dbContext.groupKeys.AddRange(rot.Keys.Select(k => NewKey(groupId, rot.NewEpoch, actor, k)));
            await dbContext.SaveChangesAsync();
            await tx.CommitAsync();
        }
    }
}
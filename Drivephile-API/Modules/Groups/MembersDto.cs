namespace Drivephile_API.Modules.Groups
{
    namespace Drivephile_API.Modules.Groups
    {
        public record MemberKeyDto(Guid UserId, byte[] WrappedKey, byte[] Signature);
        public record CreateGroupRequest(string Name, List<MemberKeyDto> Members); // must include the creator
        public record AddMemberRequest(GroupRole Role, MemberKeyDto Key);          // key is for the CURRENT epoch
        public record RotateRequest(int NewEpoch, List<MemberKeyDto> Keys);        // one key per remaining member

        public record GroupSummaryDto(Guid Id, string Name, int CurrentEpoch, bool NeedsRotation, GroupRole MyRole);
        public record GroupMemberDto(Guid UserId, string Username, GroupRole Role, byte[] IkPublicKey);
        public record MyGroupKeyDto(int Epoch, byte[] WrappedKey, byte[] Signature, Guid WrappedBy, byte[] WrappedByIkPublicKey);

        public record SendMessageRequest(int Epoch, byte[] Nonce, byte[] Ciphertext, byte[] Signature);
        public record MessageDto(Guid Id, Guid SenderId, int Epoch, byte[] Nonce, byte[] Ciphertext, byte[] Signature, DateTime SentAt);
    }
}

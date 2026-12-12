using System.Collections.Immutable;

namespace Dfo.Server.Data.Characters;

/// <summary>S2C NOTI 0x00B4 (ONE_DAY_LETHE_INIT) popup selector confirmed from A21 RVA 0x00D67A10.</summary>
public enum OneDayLetheInitKind : byte
{
    /// <summary>Displays DSTR 0x11606: contract expired and skill tree restored/finalized.</summary>
    Expired = 1,

    /// <summary>Displays DSTR 0x0B41B formatted with the 1-based skill page number.</summary>
    SnapshotSaved = 2,
}

public sealed record LetheContractNotice(OneDayLetheInitKind Kind, byte Param);

public enum LetheContractResetRejection
{
    None,
    NoSession,
    InvalidRequest,
    TownPveOnly,
    NotContractUser,
    PageUnavailable,
}

public sealed record LetheContractResetResult(
    LetheContractResetRejection Rejection,
    CharacterSkillsEntryState? Skills = null,
    ImmutableArray<byte> CapturedPages = default,
    bool ExpiredRestored = false,
    DateTimeOffset PreparedAt = default);

public sealed record LetheContractOnlineExpiryResult(
    bool Restored,
    CharacterSkillsEntryState? PveSkills = null);

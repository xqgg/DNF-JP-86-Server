using System.Collections.Immutable;
using Dfo.Server.Abstractions.Accounts;
using Dfo.Server.Abstractions.PremiumContracts;

namespace Dfo.Server.Application.PremiumContracts;

// An opening activation can capture skill pages in the caller's transaction.
// The opening result carries zero-based indices until protocol projection.
internal interface IContractActivationParticipant
{
    PremiumServiceType Service { get; }
    ValueTask<ImmutableArray<byte>> CapturePagesAsync(ContractSubject subject, CancellationToken ct);
}

using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccountMovements;

public sealed record GetAccountMovementsQuery(string Agency, string AccountNumber)
    : IQuery<GetAccountMovementsResponse>;
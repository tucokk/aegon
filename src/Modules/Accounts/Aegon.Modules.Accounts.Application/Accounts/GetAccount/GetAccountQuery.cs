using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccount;

public sealed record GetAccountQuery(Guid AccountId) : IQuery<AccountResponse>;

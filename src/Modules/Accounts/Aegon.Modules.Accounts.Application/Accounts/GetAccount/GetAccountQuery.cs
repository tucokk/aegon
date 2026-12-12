using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccount;

public sealed record GetAccountQuery(string Agency, string AccountNumber) 
    : IQuery<GetAccountResponse>;
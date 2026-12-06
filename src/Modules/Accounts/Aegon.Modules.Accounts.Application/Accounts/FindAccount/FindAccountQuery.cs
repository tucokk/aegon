using Aegon.Common.Application.Messaging;
using Aegon.Modules.Accounts.Application.Accounts.GetAccount;

namespace Aegon.Modules.Accounts.Application.Accounts.FindAccount;

public sealed record FindAccountQuery(string Agency, string AccountNumber, int Digit) : IQuery<AccountResponse>;

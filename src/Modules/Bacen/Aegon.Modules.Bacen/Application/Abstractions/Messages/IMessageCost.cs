namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

// Tokens of a message in the primary channel (Manual das Interfaces de Comunicação 1.12, section 2.2.1.5, p. 17):
// 1 per operation of a pacs.008, 0.2 per operation of a pacs.002 and 1 per message of any other kind
internal interface IMessageCost
{
    public decimal Of(byte[] content);
}

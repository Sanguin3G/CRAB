using Microsoft.Extensions.AI;

namespace Crab.Api.AI;

public interface IGeminiChatClientFactory
{
    IChatClient Create();
}

using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Chats.Exceptions;

public class ChatException(string message) : EntityException(message);
